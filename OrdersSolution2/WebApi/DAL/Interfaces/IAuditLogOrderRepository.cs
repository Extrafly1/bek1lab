using Npgsql;
using WebApi.DAL.Models;

namespace WebApi.DAL.Interfaces
{
    public interface IAuditLogOrderRepository
    {
        Task AddBatchAsync(IEnumerable<V1AuditLogOrderDal> auditLogs, NpgsqlTransaction transaction = null);
        Task<IEnumerable<V1AuditLogOrderDal>> GetByOrderIdAsync(long orderId);
        Task<IEnumerable<V1AuditLogOrderDal>> GetByCustomerIdAsync(long customerId);
    }
}