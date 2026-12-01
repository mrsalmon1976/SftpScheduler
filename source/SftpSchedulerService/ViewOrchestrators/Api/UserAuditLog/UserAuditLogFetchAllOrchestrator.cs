using Microsoft.AspNetCore.Mvc;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Repositories;
using SftpSchedulerService.Mapping;

namespace SftpSchedulerService.ViewOrchestrators.Api.UserAuditLog
{
    public interface IUserAuditLogFetchAllOrchestrator : IViewOrchestrator
    {
        Task<IActionResult> Execute(string userId);
    }

    public class UserAuditLogFetchAllOrchestrator : IUserAuditLogFetchAllOrchestrator
    {
        private readonly IDbContextFactory _dbContextFactory;
        private readonly IUserAuditLogRepository _userAuditLogRepo;

        public UserAuditLogFetchAllOrchestrator(IDbContextFactory dbContextFactory, IUserAuditLogRepository userAuditLogRepo)
        {
            _dbContextFactory = dbContextFactory;
            _userAuditLogRepo = userAuditLogRepo;
        }

        public async Task<IActionResult> Execute(string userId)
        {
            using (IDbContext dbContext = _dbContextFactory.GetDefaultDbContext())
            {
                var auditLogs = await _userAuditLogRepo.GetByAllUserAsync(dbContext, userId);
                var result = auditLogs.Select(x => x.ToViewModel()).ToArray();
                return new OkObjectResult(result);
            }
        }
    }
}
