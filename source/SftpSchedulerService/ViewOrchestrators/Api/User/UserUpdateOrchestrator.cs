using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SftpScheduler.BLL.Commands.User;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Exceptions;
using SftpScheduler.BLL.Models;
using SftpSchedulerService.Mapping;
using SftpSchedulerService.Models.User;

namespace SftpSchedulerService.ViewOrchestrators.Api.User
{
    public interface IUserUpdateOrchestrator : IViewOrchestrator
    {
        Task<IActionResult> Execute(UserViewModel userViewModel, string userName);
    }

    public class UserUpdateOrchestrator : IUserUpdateOrchestrator
    {
        private readonly IDbContextFactory _dbContextFactory;
        private readonly UserManager<UserEntity> _userManager;
        private readonly IUpdateUserCommand _updateUserCommand;

        public UserUpdateOrchestrator(IDbContextFactory dbContextFactory, UserManager<UserEntity> userManager, IUpdateUserCommand updateUserCommand)
        {
            _dbContextFactory = dbContextFactory;
            _userManager = userManager;
            _updateUserCommand = updateUserCommand;
        }

        public async Task<IActionResult> Execute(UserViewModel userViewModel, string userName)
        {
            UserEntity userEntity = userViewModel.ToEntity();
            try
            {
                // no transaction here: Identity writes through its own EF connection, and an open SQLite
                // write transaction on this connection would lock it out
                using (IDbContext dbContext = _dbContextFactory.GetDefaultDbContext())
                {
                    userEntity = await _updateUserCommand.ExecuteAsync(dbContext, _userManager, userEntity, userViewModel.Password, new string[] { userViewModel.Role }, userName);
                }
            }
            catch (DataValidationException dve)
            {
                return new BadRequestObjectResult(dve.ValidationResult);
            }
            var result = userEntity.ToViewModel();
            return new OkObjectResult(result);
        }
    }
}
