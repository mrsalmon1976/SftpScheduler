using Microsoft.AspNetCore.Identity;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Exceptions;
using SftpScheduler.BLL.Identity;
using SftpScheduler.BLL.Models;
using SftpScheduler.BLL.Services.User;
using SftpScheduler.BLL.Validators;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SftpScheduler.BLL.Commands.User
{
    public interface ICreateUserCommand
    {
        Task<UserEntity> ExecuteAsync(IDbContext dbContext, UserManager<UserEntity> userManager, UserEntity user, string password, IEnumerable<string> roles, string currentUserName);

    }

    public class CreateUserCommand : ICreateUserCommand
    {
        private readonly IUserValidator _userValidator;
        private readonly IUserAuditService _userAuditService;

        public CreateUserCommand(IUserValidator userValidator, IUserAuditService userAuditService)
        {
            _userValidator = userValidator;
            _userAuditService = userAuditService;
        }

        public virtual async Task<UserEntity> ExecuteAsync(IDbContext dbContext, UserManager<UserEntity> userManager, UserEntity user, string password, IEnumerable<string> roles, string currentUserName)
        {
            // we don't validate the creation of the admin user
            if (user.UserName != IdentityInitialiser.DefaultAdminUserName)
            {
                ValidationResult validationResult = await _userValidator.Validate(userManager, user);
                if (!validationResult.IsValid)
                {
                    throw new DataValidationException("User details supplied are invalid", validationResult);
                }
            }

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                throw new DataValidationException("Unable to create user", new ValidationResult(result.Errors.Select(x => x.Description)));
            }
            await userManager.AddToRolesAsync(user, roles);

            // write audit log
            await _userAuditService.WriteAuditLogsAsync(dbContext, new[] { UserAuditService.CreateUserCreatedLog(user.Id, currentUserName) });

            return user;
        }
    }
}
