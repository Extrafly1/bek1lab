using Dapper;
using Npgsql;
using WebApi.DAL.Interfaces;
using WebApi.DAL.Models;

namespace WebApi.DAL.Repositories
{
    public class AuditLogOrderRepository : IAuditLogOrderRepository
    {
        private readonly UnitOfWork _unitOfWork;

        public AuditLogOrderRepository(UnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task AddBatchAsync(IEnumerable<V1AuditLogOrderDal> auditLogs, NpgsqlTransaction transaction = null)
        {
            var connection = await _unitOfWork.GetConnection(CancellationToken.None);

            var sql = @"
                INSERT INTO audit_log_order 
                (order_id, order_item_id, customer_id, order_status, created_at, updated_at)
                VALUES (@OrderId, @OrderItemId, @CustomerId, @OrderStatus, @CreatedAt, @UpdatedAt)";

            await connection.ExecuteAsync(sql, auditLogs.Select(log => new
            {
                log.OrderId,
                log.OrderItemId,
                log.CustomerId,
                log.OrderStatus,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }), transaction);
        }

        public async Task<IEnumerable<V1AuditLogOrderDal>> GetByOrderIdAsync(long orderId)
        {
            var connection = await _unitOfWork.GetConnection(CancellationToken.None);

            var sql = "SELECT * FROM audit_log_order WHERE order_id = @OrderId ORDER BY created_at DESC";
            return await connection.QueryAsync<V1AuditLogOrderDal>(sql, new { OrderId = orderId });
        }

        public async Task<IEnumerable<V1AuditLogOrderDal>> GetByCustomerIdAsync(long customerId)
        {
            var connection = await _unitOfWork.GetConnection(CancellationToken.None);

            var sql = "SELECT * FROM audit_log_order WHERE customer_id = @CustomerId ORDER BY created_at DESC";
            return await connection.QueryAsync<V1AuditLogOrderDal>(sql, new { CustomerId = customerId });
        }
    }
}