using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SftpScheduler.BLL.Commands.User;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Exceptions;
using SftpScheduler.BLL.Models;
using SftpSchedulerService.Models.User;

namespace SftpSchedulerService.ViewOrchestrators.Api.User
{
    public interface IUserCreateOrchestrator : IViewOrchestrator
    {
        Task<IActionResult> Execute(UserViewModel userViewModel, string userName);
    }

    public class UserCreateOrchestrator : IUserCreateOrchestrator
    {
        private readonly IDbContextFactory _dbContextFactory;
        private readonly UserManager<UserEntity> _userManager;
        private readonly ICreateUserCommand _createUserCommand;

        public UserCreateOrchestrator(IDbContextFactory dbContextFactory, UserManager<UserEntity> userManager, ICreateUserCommand createUserCommand)
        {
            _dbContextFactory = dbContextFactory;
            _userManager = userManager;
            _createUserCommand = createUserCommand;
        }

        public async Task<IActionResult> Execute(UserViewModel userViewModel, string userName)
        {
            UserEntity userEntity = new UserEntity()
            {
                UserName = userViewModel.UserName,
                Email = userViewModel.Email
            };
            string[] roles = { userViewModel.Role };
            try
            {
                // no transaction here: Identity writes through its own EF connection, and an open SQLite
                // write transaction on this connection would lock it out
                using (IDbContext dbContext = _dbContextFactory.GetDefaultDbContext())
                {
                    userEntity = await _createUserCommand.ExecuteAsync(dbContext, _userManager, userEntity, userViewModel.Password, roles, userName);
                }
            }
            catch (DataValidationException dve)
            {
                return new BadRequestObjectResult(dve.ValidationResult);
            }

            UserViewModel result = new UserViewModel();
            result.Id = userEntity.Id;
            result.UserName = userEntity.UserName;
            result.Email = userEntity.Email;
            result.Role = userViewModel.Role;
            return new OkObjectResult(result);
        }
    }
}
