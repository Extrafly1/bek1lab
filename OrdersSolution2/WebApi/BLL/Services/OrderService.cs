//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Threading;
//using System.Threading.Tasks;
//using WebApi.BLL.Models;
//using WebApi.DAL;
//using WebApi.DAL.Interfaces;
//using WebApi.DAL.Models;

//namespace WebApi.BLL.Services
//{
//    public class OrderService
//    {
//        private readonly UnitOfWork _unitOfWork;
//        private readonly IOrderRepository _orderRepository;
//        private readonly IOrderItemRepository _orderItemRepository;

//        public OrderService(UnitOfWork unitOfWork, IOrderRepository orderRepository, IOrderItemRepository orderItemRepository)
//        {
//            _unitOfWork = unitOfWork;
//            _orderRepository = orderRepository;
//            _orderItemRepository = orderItemRepository;
//        }

//        /// <summary>
//        /// Метод создания заказов
//        /// </summary>
//        public async Task<OrderUnit[]> BatchInsert(OrderUnit[] orderUnits, CancellationToken token)
//        {
//            var now = DateTimeOffset.UtcNow;
//            await using var transaction = await _unitOfWork.BeginTransactionAsync(token);

//            try
//            {
//                // Мапим OrderUnit -> V1OrderDal
//                var orderModels = orderUnits.Select(x => new V1OrderDal
//                {
//                    CustomerId = x.CustomerId,
//                    DeliveryAddress = x.DeliveryAddress,
//                    TotalPriceCents = x.TotalPriceCents,
//                    TotalPriceCurrency = x.TotalPriceCurrency,
//                    CreatedAt = now,
//                    UpdatedAt = now
//                }).ToArray();

//                // Вставляем заказы
//                var insertedOrders = await _orderRepository.BulkInsert(orderModels, token);

//                // Мапим OrderItemUnit -> V1OrderItemDal с правильным OrderId
//                var orderItemModels = orderUnits
//                    .SelectMany((ou, i) => ou.OrderItems.Select(oi => new V1OrderItemDal
//                    {
//                        OrderId = insertedOrders[i].Id,
//                        ProductId = oi.ProductId,
//                        Quantity = oi.Quantity,
//                        ProductTitle = oi.ProductTitle,
//                        ProductUrl = oi.ProductUrl,
//                        PriceCents = oi.PriceCents,
//                        PriceCurrency = oi.PriceCurrency,
//                        CreatedAt = now,
//                        UpdatedAt = now
//                    }))
//                    .ToArray();

//                // Вставляем позиции
//                var insertedItems = await _orderItemRepository.BulkInsert(orderItemModels, token);

//                await transaction.CommitAsync(token);

//                // Создаём lookup по OrderId для маппинга
//                var lookup = insertedItems.ToLookup(x => x.OrderId);
//                return Map(insertedOrders, lookup);
//            }
//            catch
//            {
//                await transaction.RollbackAsync(token);
//                throw;
//            }
//        }

//        /// <summary>
//        /// Метод получения заказов
//        /// </summary>
//        public async Task<OrderUnit[]> GetOrders(QueryOrderItemsModel model, CancellationToken token)
//        {
//            var orders = await _orderRepository.Query(new QueryOrdersDalModel
//            {
//                Ids = model.Ids,
//                CustomerIds = model.CustomerIds,
//                Limit = model.PageSize,
//                Offset = (model.Page - 1) * model.PageSize
//            }, token);

//            if (orders.Length == 0)
//            {
//                return Array.Empty<OrderUnit>();
//            }

//            ILookup<long, V1OrderItemDal> orderItemLookup = null;
//            if (model.IncludeOrderItems)
//            {
//                var orderItems = await _orderItemRepository.Query(new QueryOrderItemsDalModel
//                {
//                    OrderIds = orders.Select(x => x.Id).ToArray(),
//                }, token);

//                orderItemLookup = orderItems.ToLookup(x => x.OrderId);
//            }

//            return Map(orders, orderItemLookup);
//        }

//        private OrderUnit[] Map(V1OrderDal[] orders, ILookup<long, V1OrderItemDal> orderItemLookup = null)
//        {
//            return orders.Select(x => new OrderUnit
//            {
//                Id = x.Id,
//                CustomerId = x.CustomerId,
//                DeliveryAddress = x.DeliveryAddress,
//                TotalPriceCents = x.TotalPriceCents,
//                TotalPriceCurrency = x.TotalPriceCurrency,
//                CreatedAt = x.CreatedAt,
//                UpdatedAt = x.UpdatedAt,
//                OrderItems = orderItemLookup?[x.Id].Select(o => new OrderItemUnit
//                {
//                    Id = o.Id,
//                    OrderId = o.OrderId,
//                    ProductId = o.ProductId,
//                    Quantity = o.Quantity,
//                    ProductTitle = o.ProductTitle,
//                    ProductUrl = o.ProductUrl,
//                    PriceCents = o.PriceCents,
//                    PriceCurrency = o.PriceCurrency,
//                    CreatedAt = o.CreatedAt,
//                    UpdatedAt = o.UpdatedAt
//                }).ToArray() ?? Array.Empty<OrderItemUnit>()
//            }).ToArray();
//        }
//    }
//}


using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WebApi.BLL.Models;
using WebApi.DAL;
using WebApi.DAL.Interfaces;
using WebApi.DAL.Models;
using Microsoft.Extensions.Options;
using WebApi.Config;
using Messages;

namespace WebApi.BLL.Services
{
    public class OrderService
    {
        private readonly UnitOfWork _unitOfWork;
        private readonly IOrderRepository _orderRepository;
        private readonly IOrderItemRepository _orderItemRepository;
        private readonly RabbitMqService _rabbitMqService;
        private readonly RabbitMqSettings _rabbitMqSettings;

        public OrderService(
            UnitOfWork unitOfWork,
            IOrderRepository orderRepository,
            IOrderItemRepository orderItemRepository,
            RabbitMqService rabbitMqService,
            IOptions<RabbitMqSettings> rabbitMqSettings)
        {
            _unitOfWork = unitOfWork;
            _orderRepository = orderRepository;
            _orderItemRepository = orderItemRepository;
            _rabbitMqService = rabbitMqService;
            _rabbitMqSettings = rabbitMqSettings.Value;
        }

        /// <summary>
        /// Метод создания заказов
        /// </summary>
        public async Task<OrderUnit[]> BatchInsert(OrderUnit[] orderUnits, CancellationToken token)
        {
            var now = DateTimeOffset.UtcNow;
            await using var transaction = await _unitOfWork.BeginTransactionAsync(token);

            try
            {
                // Мапим OrderUnit -> V1OrderDal
                var orderModels = orderUnits.Select(x => new V1OrderDal
                {
                    CustomerId = x.CustomerId,
                    DeliveryAddress = x.DeliveryAddress,
                    TotalPriceCents = x.TotalPriceCents,
                    TotalPriceCurrency = x.TotalPriceCurrency,
                    CreatedAt = now,
                    UpdatedAt = now
                }).ToArray();

                // Вставляем заказы
                var insertedOrders = await _orderRepository.BulkInsert(orderModels, token);

                // Мапим OrderItemUnit -> V1OrderItemDal с правильным OrderId
                var orderItemModels = orderUnits
                    .SelectMany((ou, i) => ou.OrderItems.Select(oi => new V1OrderItemDal
                    {
                        OrderId = insertedOrders[i].Id,
                        ProductId = oi.ProductId,
                        Quantity = oi.Quantity,
                        ProductTitle = oi.ProductTitle,
                        ProductUrl = oi.ProductUrl,
                        PriceCents = oi.PriceCents,
                        PriceCurrency = oi.PriceCurrency,
                        CreatedAt = now,
                        UpdatedAt = now
                    }))
                    .ToArray();

                // Вставляем позиции
                var insertedItems = await _orderItemRepository.BulkInsert(orderItemModels, token);

                await transaction.CommitAsync(token);

                // Публикуем события о создании заказов
                await PublishOrderCreatedEvents(insertedOrders, insertedItems, token);

                // Создаём lookup по OrderId для маппинга
                var lookup = insertedItems.ToLookup(x => x.OrderId);
                return Map(insertedOrders, lookup);
            }
            catch
            {
                await transaction.RollbackAsync(token);
                throw;
            }
        }

        /// <summary>
        /// Публикация событий о создании заказов в RabbitMQ
        /// </summary>
        private async Task PublishOrderCreatedEvents(V1OrderDal[] orders, V1OrderItemDal[] orderItems, CancellationToken token)
        {
            var lookup = orderItems.ToLookup(x => x.OrderId);
            var messages = orders.Select(order => new Messages.OrderCreatedMessage
            {
                Id = order.Id,
                CustomerId = order.CustomerId,
                DeliveryAddress = order.DeliveryAddress,
                TotalPriceCents = order.TotalPriceCents,
                TotalPriceCurrency = order.TotalPriceCurrency,
                CreatedAt = order.CreatedAt,
                UpdatedAt = order.UpdatedAt,
                OrderItems = lookup[order.Id].Select(item => new Messages.OrderItemUnit
                {
                    Id = item.Id,
                    OrderId = item.OrderId,
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    PricePerUnitCents = item.PriceCents,
                    PriceCurrency = item.PriceCurrency,
                    CreatedAt = item.CreatedAt,
                    UpdatedAt = item.UpdatedAt
                }).ToArray()
            }).ToArray();

            await _rabbitMqService.Publish(messages, _rabbitMqSettings.OrderCreatedQueue, token);
        }

        /// <summary>
        /// Метод получения заказов
        /// </summary>
        public async Task<OrderUnit[]> GetOrders(QueryOrderItemsModel model, CancellationToken token)
        {
            var orders = await _orderRepository.Query(new QueryOrdersDalModel
            {
                Ids = model.Ids,
                CustomerIds = model.CustomerIds,
                Limit = model.PageSize,
                Offset = (model.Page - 1) * model.PageSize
            }, token);

            if (orders.Length == 0)
            {
                return Array.Empty<OrderUnit>();
            }

            ILookup<long, V1OrderItemDal> orderItemLookup = null;
            if (model.IncludeOrderItems)
            {
                var orderItems = await _orderItemRepository.Query(new QueryOrderItemsDalModel
                {
                    OrderIds = orders.Select(x => x.Id).ToArray(),
                }, token);

                orderItemLookup = orderItems.ToLookup(x => x.OrderId);
            }

            return Map(orders, orderItemLookup);
        }

        private OrderUnit[] Map(V1OrderDal[] orders, ILookup<long, V1OrderItemDal> orderItemLookup = null)
        {
            return orders.Select(x => new OrderUnit
            {
                Id = x.Id,
                CustomerId = x.CustomerId,
                DeliveryAddress = x.DeliveryAddress,
                TotalPriceCents = x.TotalPriceCents,
                TotalPriceCurrency = x.TotalPriceCurrency,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt,
                OrderItems = orderItemLookup?[x.Id].Select(o => new WebApi.BLL.Models.OrderItemUnit
                {
                    Id = o.Id,
                    OrderId = o.OrderId,
                    ProductId = o.ProductId,
                    Quantity = o.Quantity,
                    ProductTitle = o.ProductTitle,
                    ProductUrl = o.ProductUrl,
                    PriceCents = o.PriceCents,
                    PriceCurrency = o.PriceCurrency,
                    CreatedAt = o.CreatedAt,
                    UpdatedAt = o.UpdatedAt
                }).ToArray() ?? Array.Empty<WebApi.BLL.Models.OrderItemUnit>()
            }).ToArray();
        }
    }
}