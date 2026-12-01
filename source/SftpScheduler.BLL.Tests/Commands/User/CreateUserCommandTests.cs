using Microsoft.AspNetCore.Identity;
using NSubstitute;
using NUnit.Framework;
using SftpScheduler.BLL.Commands.User;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Services.User;
using SftpScheduler.BLL.Exceptions;
using SftpScheduler.BLL.Identity;
using SftpScheduler.BLL.Models;
using SftpScheduler.BLL.Tests.Builders.Identity;
using SftpScheduler.BLL.Validators;

namespace SftpScheduler.BLL.Tests.Commands.User
{
    [TestFixture]
    public class CreateUserCommandTests
    {
		[Test]
		public void ExecuteAsync_CreateDefaultAdminAccount_NoDataValidation()
		{
            // setup
			string userName = Guid.NewGuid().ToString();
			string password = Guid.NewGuid().ToString();

			UserEntity userEntity = new UserEntity();
			userEntity.UserName = IdentityInitialiser.DefaultAdminUserName;

			IUserValidator userValidator = Substitute.For<IUserValidator>();

            UserManager<UserEntity> userManager = new UserManagerBuilder().Build();
            userManager.CreateAsync(Arg.Any<UserEntity>(), password).Returns(Task.FromResult(IdentityResult.Success));

			// execute
			ICreateUserCommand createUserCommand = CreateCommand(userValidator);
			createUserCommand.ExecuteAsync(Substitute.For<IDbContext>(), userManager, userEntity, password, Enumerable.Empty<string>(), "tester").GetAwaiter().GetResult();

            // assert
			userValidator.DidNotReceive().Validate(Arg.Any<UserManager<UserEntity>>(), Arg.Any<UserEntity>());

		}

		[Test]
        public void ExecuteAsync_ValidationFails_ThrowsDataValidationException()
        {
            UserManager<UserEntity> userManager = new UserManagerBuilder().Build();
            string userName = Guid.NewGuid().ToString();
            string password = Guid.NewGuid().ToString();

            UserEntity userEntity = new UserEntity();
            userEntity.UserName = userName;

            IUserValidator userValidator = Substitute.For<IUserValidator>();
            userValidator.Validate(userManager, userEntity).Returns(new ValidationResult("failed"));

            ICreateUserCommand createUserCommand = CreateCommand(userValidator);

            try
            {
                createUserCommand.ExecuteAsync(Substitute.For<IDbContext>(), userManager, userEntity, password, Enumerable.Empty<string>(), "tester").GetAwaiter().GetResult();
                Assert.Fail("DataValidationException not thrown as expected");
            }
            catch (DataValidationException)
            {
                // this is expected, yay
            }

            userManager.DidNotReceive().CreateAsync(Arg.Any<UserEntity>(), Arg.Any<string>());
            userValidator.Received(1).Validate(userManager, userEntity);

        }

        [Test]
        public void ExecuteAsync_ResultFails_ThrowsDataValidationException()
        {
            UserManager<UserEntity> userManager = new UserManagerBuilder().Build();
            string userName = Guid.NewGuid().ToString();
            string password = Guid.NewGuid().ToString();

            userManager.CreateAsync(Arg.Any<UserEntity>(), password).Returns(Task.FromResult(IdentityResult.Failed()));

            ICreateUserCommand createUserCommand = CreateCommand();

            UserEntity userEntity = new UserEntity();
            userEntity.UserName = userName;

            try
            {
                createUserCommand.ExecuteAsync(Substitute.For<IDbContext>(), userManager, userEntity, password, Enumerable.Empty<string>(), "tester").GetAwaiter().GetResult();
                Assert.Fail("DataValidationException not thrown as expected");
            }
            catch (DataValidationException)
            {
                // this is expected, yay
            }

            userManager.Received(1).CreateAsync(Arg.Any<UserEntity>(), password);

        }
        [Test]
        public void ExecuteAsync_ResultSucceeds_RolesAdded()
        {
            UserManager<UserEntity> userManager = new UserManagerBuilder().Build();
            string userName = Guid.NewGuid().ToString();
            string password = Guid.NewGuid().ToString();
            string[] roles = new string[] { "Admin", "Test" };

            userManager.CreateAsync(Arg.Any<UserEntity>(), password).Returns(Task.FromResult(IdentityResult.Success));

            UserEntity userEntity = new UserEntity();
            userEntity.UserName = userName;

            ICreateUserCommand createUserCommand = CreateCommand();

            createUserCommand.ExecuteAsync(Substitute.For<IDbContext>(), userManager, userEntity, password, roles, "tester").GetAwaiter().GetResult();
            userManager.Received(1).AddToRolesAsync(Arg.Any<UserEntity>(), roles);
        }

        [Test]
        public void ExecuteAsync_ResultSucceeds_ReturnsCreatedUser()
        {
            UserManager<UserEntity> userManager = new UserManagerBuilder().Build();
            string userName = Guid.NewGuid().ToString();
            string password = Guid.NewGuid().ToString();
            string[] roles = new string[] { "Admin", "Test" };

            userManager.CreateAsync(Arg.Any<UserEntity>(), password).Returns(Task.FromResult(IdentityResult.Success));

            UserEntity userEntity = new UserEntity();
            userEntity.UserName = userName;

            ICreateUserCommand createUserCommand = CreateCommand();

            UserEntity result = createUserCommand.ExecuteAsync(Substitute.For<IDbContext>(), userManager, userEntity, password, roles, "tester").GetAwaiter().GetResult();
            Assert.That(userName, Is.EqualTo(result.UserName));
        }

        [Test]
        public void ExecuteAsync_ResultSucceeds_WritesUserCreatedAuditLog()
        {
            UserManager<UserEntity> userManager = new UserManagerBuilder().Build();
            IDbContext dbContext = Substitute.For<IDbContext>();
            string password = Guid.NewGuid().ToString();
            string currentUserName = Guid.NewGuid().ToString();
            UserEntity userEntity = new UserEntity() { UserName = Guid.NewGuid().ToString() };

            userManager.CreateAsync(Arg.Any<UserEntity>(), password).Returns(Task.FromResult(IdentityResult.Success));

            ICreateUserCommand createUserCommand = CreateCommand();
            createUserCommand.ExecuteAsync(dbContext, userManager, userEntity, password, Enumerable.Empty<string>(), currentUserName).GetAwaiter().GetResult();

            dbContext.Received(1).ExecuteNonQueryAsync(Arg.Is<string>(x => x.Contains("INSERT INTO UserAuditLog"))
                , Arg.Is<UserAuditLogEntity>(x => x.UserId == userEntity.Id && x.PropertyName == UserAuditService.PropertyUserCreated && x.UserName == currentUserName));
        }

        [Test]
        public void ExecuteAsync_ResultFails_NoAuditLogWritten()
        {
            UserManager<UserEntity> userManager = new UserManagerBuilder().Build();
            IDbContext dbContext = Substitute.For<IDbContext>();
            string password = Guid.NewGuid().ToString();
            UserEntity userEntity = new UserEntity() { UserName = Guid.NewGuid().ToString() };

            userManager.CreateAsync(Arg.Any<UserEntity>(), password).Returns(Task.FromResult(IdentityResult.Failed()));

            ICreateUserCommand createUserCommand = CreateCommand();
            Assert.Throws<DataValidationException>(() => createUserCommand.ExecuteAsync(dbContext, userManager, userEntity, password, Enumerable.Empty<string>(), "tester").GetAwaiter().GetResult());

            dbContext.DidNotReceive().ExecuteNonQueryAsync(Arg.Any<string>(), Arg.Any<object>());
        }

        private ICreateUserCommand CreateCommand(IUserValidator? userValidator = null)
        {
            if (userValidator == null)
            {
                userValidator = Substitute.For<IUserValidator>();
                userValidator.Validate(Arg.Any<UserManager<UserEntity>>(), Arg.Any<UserEntity>()).Returns(new ValidationResult());
            }
            return new CreateUserCommand(userValidator, new UserAuditService());
        }

    }
}
