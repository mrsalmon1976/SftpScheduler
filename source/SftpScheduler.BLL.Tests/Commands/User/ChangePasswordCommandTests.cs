using Microsoft.AspNetCore.Identity;
using NSubstitute;
using NUnit.Framework;
using SftpScheduler.BLL.Commands.User;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Services.User;
using SftpScheduler.BLL.Exceptions;
using SftpScheduler.BLL.Models;
using SftpScheduler.BLL.Tests.Builders.Identity;
using System.Security.Claims;

namespace SftpScheduler.BLL.Tests.Commands.User
{
    [TestFixture]
    public class ChangePasswordCommandTests
    {
        [Test]
        public void ExecuteAsync_ResultFails_ThrowsDataValidationException()
        {
            UserManager<UserEntity> userManager = new UserManagerBuilder().Build();
            ClaimsPrincipal claimsPrincipal = new ClaimsPrincipal();
            string currentPassword = Guid.NewGuid().ToString();
            string newPassword = Guid.NewGuid().ToString();

            userManager.ChangePasswordAsync(Arg.Any<UserEntity>(), Arg.Any<string>(), Arg.Any<string>()).Returns(Task.FromResult(IdentityResult.Failed()));

            ChangePasswordCommand changePasswordCmd = new ChangePasswordCommand(new UserAuditService());

            try
            {
                changePasswordCmd.ExecuteAsync(Substitute.For<IDbContext>(), userManager, claimsPrincipal, currentPassword, newPassword).GetAwaiter().GetResult();
                Assert.Fail("DataValidationException not thrown as expected");
            }
            catch (DataValidationException)
            {
                // this is expected, yay
            }

        }

        [Test]
        public void ExecuteAsync_ResultSucceeds_PasswordIsChanged()
        {
            UserManager<UserEntity> userManager = new UserManagerBuilder().Build();
            ClaimsPrincipal claimsPrincipal = new ClaimsPrincipal();
            string currentPassword = Guid.NewGuid().ToString();
            string newPassword = Guid.NewGuid().ToString();

            UserEntity userEntity = new UserEntity();
            userManager.GetUserAsync(claimsPrincipal).Returns(userEntity);

            userManager.ChangePasswordAsync(Arg.Any<UserEntity>(), Arg.Any<string>(), Arg.Any<string>()).Returns(Task.FromResult(IdentityResult.Success));

            ChangePasswordCommand changePasswordCmd = new ChangePasswordCommand(new UserAuditService());
            changePasswordCmd.ExecuteAsync(Substitute.For<IDbContext>(), userManager, claimsPrincipal, currentPassword, newPassword).GetAwaiter().GetResult();

            userManager.Received(1).GetUserAsync(claimsPrincipal);
            userManager.Received(1).ChangePasswordAsync(userEntity, currentPassword, newPassword);
        }

        [Test]
        public void ExecuteAsync_ResultSucceeds_WritesPasswordAuditLog()
        {
            UserManager<UserEntity> userManager = new UserManagerBuilder().Build();
            IDbContext dbContext = Substitute.For<IDbContext>();
            ClaimsPrincipal claimsPrincipal = new ClaimsPrincipal();

            UserEntity userEntity = new UserEntity() { UserName = Guid.NewGuid().ToString() };
            userManager.GetUserAsync(claimsPrincipal).Returns(userEntity);
            userManager.ChangePasswordAsync(Arg.Any<UserEntity>(), Arg.Any<string>(), Arg.Any<string>()).Returns(Task.FromResult(IdentityResult.Success));

            ChangePasswordCommand changePasswordCmd = new ChangePasswordCommand(new UserAuditService());
            changePasswordCmd.ExecuteAsync(dbContext, userManager, claimsPrincipal, "old", "new").GetAwaiter().GetResult();

            dbContext.Received(1).ExecuteNonQueryAsync(Arg.Is<string>(x => x.Contains("INSERT INTO UserAuditLog"))
                , Arg.Is<UserAuditLogEntity>(x => x.UserId == userEntity.Id && x.PropertyName == UserAuditService.PropertyPassword
                    && x.FromValue == UserAuditService.PasswordMask && x.ToValue == UserAuditService.PasswordMask && x.UserName == userEntity.UserName));
        }

        [Test]
        public void ExecuteAsync_ResultSucceeds_ReturnsCreatedUser()
        {
            UserManager<UserEntity> userManager = new UserManagerBuilder().Build();
            ClaimsPrincipal claimsPrincipal = new ClaimsPrincipal();
            string currentPassword = Guid.NewGuid().ToString();
            string newPassword = Guid.NewGuid().ToString();

            UserEntity userEntity = new UserEntity();
            userManager.GetUserAsync(claimsPrincipal).Returns(userEntity);

            userManager.ChangePasswordAsync(Arg.Any<UserEntity>(), Arg.Any<string>(), Arg.Any<string>()).Returns(Task.FromResult(IdentityResult.Success));

            ChangePasswordCommand changePasswordCmd = new ChangePasswordCommand(new UserAuditService());
            UserEntity result = changePasswordCmd.ExecuteAsync(Substitute.For<IDbContext>(), userManager, claimsPrincipal, currentPassword, newPassword).GetAwaiter().GetResult();
            Assert.That(result.Id, Is.EqualTo(userEntity.Id));
        }

    }
}
