using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Models;

namespace SftpScheduler.BLL.Repositories
{
    public interface IUserAuditLogRepository
    {
        Task<IEnumerable<UserAuditLogEntity>> GetByAllUserAsync(IDbContext dbContext, string userId);
    }

    public class UserAuditLogRepository : IUserAuditLogRepository
    {
        public virtual async Task<IEnumerable<UserAuditLogEntity>> GetByAllUserAsync(IDbContext dbContext, string userId)
        {
            const string sql = @"SELECT * FROM UserAuditLog WHERE UserId = @UserId ORDER BY Created";
            return await dbContext.QueryAsync<UserAuditLogEntity>(sql, new { UserId = userId });
        }
    }
}
