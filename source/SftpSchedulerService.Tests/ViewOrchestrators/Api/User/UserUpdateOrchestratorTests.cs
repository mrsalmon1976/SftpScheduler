using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using SftpScheduler.BLL.Commands.User;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Exceptions;
using SftpScheduler.BLL.Models;
using SftpScheduler.BLL.Tests.Builders.Identity;
using SftpScheduler.BLL.Validators;
using SftpScheduler.Test.Common;
using SftpSchedulerService.Models.User;
using SftpSchedulerService.ViewOrchestrators.Api.User;

#pragma warning disable CS8600 // Converting null literal or possible null value to non-nullable type.
#pragma warning disable CS8602 // Dereference of a possibly null reference.

namespace SftpSchedulerService.Tests.ViewOrchestrators.Api.User
{
    [TestFixture]
    public class UserUpdateOrchestratorTests
    {
        [Test]
        public void Execute_OnDataValidationException_ReturnsBadRequest()
        {
            IUpdateUserCommand updateUserCommand = Substitute.For<IUpdateUserCommand>();
            UserViewModel userViewModel = new SubstituteBuilder<UserViewModel>().WithRandomProperties().Build();

            updateUserCommand.ExecuteAsync(Arg.Any<IDbContext>(), Arg.Any<UserManager<UserEntity>>(), Arg.Any<UserEntity>(), Arg.Any<string>(), Arg.Any<IEnumerable<string>>(), Arg.Any<string>()).Throws(new DataValidationException("exception", new ValidationResult(new string[] { "error" })));

            IUserUpdateOrchestrator userCreateOrchestrator = CreateOrchestrator(updateUserCommand: updateUserCommand);
            var result = userCreateOrchestrator.Execute(userViewModel, "tester").Result as BadRequestObjectResult;

            Assert.That(result, Is.Not.Null);
            Assert.That(result.Value, Is.InstanceOf<ValidationResult>());

        }

        [Test]
        public void Execute_OnSave_ReturnsOk()
        {
            UserViewModel userViewModel = new SubstituteBuilder<UserViewModel>().WithRandomProperties().Build();

            IUserUpdateOrchestrator orchestrator = CreateOrchestrator();
            var result = orchestrator.Execute(userViewModel, "tester").Result as OkObjectResult;

            Assert.That(result, Is.Not.Null);
            Assert.That(result.Value, Is.InstanceOf<UserViewModel>());
        }

        [Test]
        public void Execute_OnSave_ReturnsResultWithId()
        {
            UserViewModel userViewModel = new SubstituteBuilder<UserViewModel>().WithRandomProperties().Build();
            string userId = Guid.NewGuid().ToString();
            UserEntity userEntity = new SubstituteBuilder<UserEntity>().WithRandomProperties().WithProperty(x => x.Id, userId).Build();

            IUpdateUserCommand updateUserCmd = Substitute.For<IUpdateUserCommand>();
            updateUserCmd.ExecuteAsync(Arg.Any<IDbContext>(), Arg.Any<UserManager<UserEntity>>(), Arg.Any<UserEntity>(), Arg.Any<string>(), Arg.Any<IEnumerable<string>>(), Arg.Any<string>()).Returns(userEntity);

            IUserUpdateOrchestrator orchestrator = CreateOrchestrator(updateUserCommand: updateUserCmd);
            var result = orchestrator.Execute(userViewModel, "tester").Result as OkObjectResult;

            UserViewModel resultModel = result.Value as UserViewModel;
            Assert.That(resultModel, Is.Not.Null);
            Assert.That(resultModel.Id, Is.Not.EqualTo(userViewModel.Id));
            Assert.That(resultModel.Id, Is.EqualTo(userId));
        }

        [Test]
        public void Execute_OnSave_PassesUserNameToCommand()
        {
            UserViewModel userViewModel = new SubstituteBuilder<UserViewModel>().WithRandomProperties().Build();
            string userName = Guid.NewGuid().ToString();
            IUpdateUserCommand updateUserCmd = Substitute.For<IUpdateUserCommand>();

            IUserUpdateOrchestrator orchestrator = CreateOrchestrator(updateUserCommand: updateUserCmd);
            orchestrator.Execute(userViewModel, userName).GetAwaiter().GetResult();

            updateUserCmd.Received(1).ExecuteAsync(Arg.Any<IDbContext>(), Arg.Any<UserManager<UserEntity>>(), Arg.Any<UserEntity>(), Arg.Any<string>(), Arg.Any<IEnumerable<string>>(), userName);
        }

        private IUserUpdateOrchestrator CreateOrchestrator(UserManager<UserEntity>? userManager = null, IUpdateUserCommand? updateUserCommand = null)
        {
            userManager ??= new UserManagerBuilder().Build();
            updateUserCommand ??= Substitute.For<IUpdateUserCommand>();

            return new UserUpdateOrchestrator(Substitute.For<IDbContextFactory>(), userManager, updateUserCommand);

        }

    }
}
