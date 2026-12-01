using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Models;

namespace SftpScheduler.BLL.Services.User
{
    public interface IUserAuditService
    {
        IEnumerable<UserAuditLogEntity> CompareUsers(UserEntity currentUser, IEnumerable<string> currentRoles, UserEntity updatedUser, IEnumerable<string> updatedRoles, bool isPasswordUpdated, string userName);

        Task WriteAuditLogsAsync(IDbContext dbContext, IEnumerable<UserAuditLogEntity> auditLogs);
    }

    public class UserAuditService : IUserAuditService
    {
        public const string PasswordMask = "**********";

        public const string PropertyUserCreated = "User Created";
        public const string PropertyEmail = "Email";
        public const string PropertyPassword = "Password";
        public const string PropertyRole = "Role";
        public const string PropertyEnabled = "Enabled";

        public IEnumerable<UserAuditLogEntity> CompareUsers(UserEntity currentUser, IEnumerable<string> currentRoles, UserEntity updatedUser, IEnumerable<string> updatedRoles, bool isPasswordUpdated, string userName)
        {
            List<UserAuditLogEntity> changes = new List<UserAuditLogEntity>();
            string userId = currentUser.Id;

            if ((currentUser.Email ?? String.Empty) != (updatedUser.Email ?? String.Empty))
            {
                changes.Add(new UserAuditLogEntity(userId, PropertyEmail, currentUser.Email, updatedUser.Email, userName));
            }

            bool currentIsEnabled = IsEnabled(currentUser);
            bool updatedIsEnabled = IsEnabled(updatedUser);
            if (currentIsEnabled != updatedIsEnabled)
            {
                changes.Add(new UserAuditLogEntity(userId, PropertyEnabled, currentIsEnabled.ToString(), updatedIsEnabled.ToString(), userName));
            }

            string currentRoleText = FormatRoles(currentRoles);
            string updatedRoleText = FormatRoles(updatedRoles);
            if (currentRoleText != updatedRoleText)
            {
                changes.Add(new UserAuditLogEntity(userId, PropertyRole, currentRoleText, updatedRoleText, userName));
            }

            if (isPasswordUpdated)
            {
                changes.Add(CreatePasswordChangedLog(userId, userName));
            }

            return changes;
        }

        public static UserAuditLogEntity CreateUserCreatedLog(string userId, string userName)
        {
            return new UserAuditLogEntity(userId, PropertyUserCreated, "-", "-", userName);
        }

        public static UserAuditLogEntity CreatePasswordChangedLog(string userId, string userName)
        {
            return new UserAuditLogEntity(userId, PropertyPassword, PasswordMask, PasswordMask, userName);
        }

        public virtual async Task WriteAuditLogsAsync(IDbContext dbContext, IEnumerable<UserAuditLogEntity> auditLogs)
        {
            const string sql = @"INSERT INTO UserAuditLog (UserId, PropertyName, FromValue, ToValue, UserName, Created) VALUES (@UserId, @PropertyName, @FromValue, @ToValue, @UserName, @Created)";
            foreach (UserAuditLogEntity auditLog in auditLogs)
            {
                await dbContext.ExecuteNonQueryAsync(sql, auditLog);
            }
        }

        /// <summary>
        /// Matches the enabled logic used by the UI - a user is disabled when lockout is enabled and a lockout end is set.
        /// </summary>
        private static bool IsEnabled(UserEntity user)
        {
            return !(user.LockoutEnabled && user.LockoutEnd.HasValue);
        }

        private static string FormatRoles(IEnumerable<string> roles)
        {
            return String.Join(", ", roles.OrderBy(x => x, StringComparer.OrdinalIgnoreCase));
        }
    }
}
