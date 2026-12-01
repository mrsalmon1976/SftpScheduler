using Microsoft.AspNetCore.Identity;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Exceptions;
using SftpScheduler.BLL.Models;
using SftpScheduler.BLL.Services.User;
using SftpScheduler.BLL.Validators;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace SftpScheduler.BLL.Commands.User
{
    public interface IChangePasswordCommand
    {
        Task<UserEntity> ExecuteAsync(IDbContext dbContext, UserManager<UserEntity> userManager, ClaimsPrincipal claimsPrincipal, string currentPassword, string newPassword);
    }

    public class ChangePasswordCommand : IChangePasswordCommand
    {
        private readonly IUserAuditService _userAuditService;

        public ChangePasswordCommand(IUserAuditService userAuditService)
        {
            _userAuditService = userAuditService;
        }

        public virtual async Task<UserEntity> ExecuteAsync(IDbContext dbContext, UserManager<UserEntity> userManager, ClaimsPrincipal claimsPrincipal, string currentPassword, string newPassword)
        {
            UserEntity user = await userManager.GetUserAsync(claimsPrincipal);
            IdentityResult result = await userManager.ChangePasswordAsync(user, currentPassword, newPassword);
            if (!result.Succeeded)
            {
                throw new DataValidationException("Unable to change password", new ValidationResult(result.Errors.Select(x => x.Description)));
            }

            // write audit log - the user is changing their own password
            await _userAuditService.WriteAuditLogsAsync(dbContext, new[] { UserAuditService.CreatePasswordChangedLog(user.Id, user.UserName ?? String.Empty) });

            return user;
        }
    }
}
