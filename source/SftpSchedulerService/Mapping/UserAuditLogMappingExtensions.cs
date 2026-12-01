using SftpScheduler.BLL.Models;
using SftpSchedulerService.Models.UserAuditLog;

namespace SftpSchedulerService.Mapping
{
    public static class UserAuditLogMappingExtensions
    {
        public static UserAuditLogViewModel ToViewModel(this UserAuditLogEntity userAuditLogEntity)
        {
            return new UserAuditLogViewModel
            {
                Id = userAuditLogEntity.Id,
                UserId = userAuditLogEntity.UserId,
                PropertyName = userAuditLogEntity.PropertyName,
                FromValue = userAuditLogEntity.FromValue,
                ToValue = userAuditLogEntity.ToValue,
                UserName = userAuditLogEntity.UserName,
                Created = userAuditLogEntity.Created,
            };
        }
    }
}
