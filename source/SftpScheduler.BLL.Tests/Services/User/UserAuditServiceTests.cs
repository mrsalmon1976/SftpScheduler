using NSubstitute;
using NUnit.Framework;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Identity;
using SftpScheduler.BLL.Models;
using SftpScheduler.BLL.Services.User;

namespace SftpScheduler.BLL.Tests.Services.User
{
    [TestFixture]
    public class UserAuditServiceTests
    {
        #region CompareUsers Tests

        [Test]
        public void CompareUsers_NoPropertiesChanged_NoAuditRecordCreated()
        {
            UserEntity oldUser = CreateUser();
            UserEntity newUser = CreateUser(oldUser.Id);
            string[] roles = { UserRoles.User };

            var result = new UserAuditService().CompareUsers(oldUser, roles, newUser, roles, false, "tester");

            Assert.That(result.Count(), Is.EqualTo(0));
        }

        [Test]
        public void CompareUsers_EmailChanged_AuditRecordCreated()
        {
            UserEntity oldUser = CreateUser();
            UserEntity newUser = CreateUser(oldUser.Id);
            newUser.Email = "changed@test.com";
            string[] roles = { UserRoles.User };
            string userName = Guid.NewGuid().ToString();

            var result = new UserAuditService().CompareUsers(oldUser, roles, newUser, roles, false, userName);

            Assert.That(result.Count(), Is.EqualTo(1));
            AssertAuditLog(result.Single(), oldUser.Id, UserAuditService.PropertyEmail, oldUser.Email!, newUser.Email, userName);
        }

        [Test]
        public void CompareUsers_EmailNullToEmpty_NoAuditRecordCreated()
        {
            UserEntity oldUser = CreateUser();
            oldUser.Email = null;
            UserEntity newUser = CreateUser(oldUser.Id);
            newUser.Email = String.Empty;
            string[] roles = { UserRoles.User };

            var result = new UserAuditService().CompareUsers(oldUser, roles, newUser, roles, false, "tester");

            Assert.That(result.Count(), Is.EqualTo(0));
        }

        [Test]
        public void CompareUsers_UserDisabled_AuditRecordCreated()
        {
            UserEntity oldUser = CreateUser();
            UserEntity newUser = CreateUser(oldUser.Id);
            newUser.LockoutEnd = DateTimeOffset.MaxValue;
            string[] roles = { UserRoles.User };
            string userName = Guid.NewGuid().ToString();

            var result = new UserAuditService().CompareUsers(oldUser, roles, newUser, roles, false, userName);

            Assert.That(result.Count(), Is.EqualTo(1));
            AssertAuditLog(result.Single(), oldUser.Id, UserAuditService.PropertyEnabled, "True", "False", userName);
        }

        [Test]
        public void CompareUsers_UserEnabled_AuditRecordCreated()
        {
            UserEntity oldUser = CreateUser();
            oldUser.LockoutEnd = DateTimeOffset.MaxValue;
            UserEntity newUser = CreateUser(oldUser.Id);
            string[] roles = { UserRoles.User };
            string userName = Guid.NewGuid().ToString();

            var result = new UserAuditService().CompareUsers(oldUser, roles, newUser, roles, false, userName);

            Assert.That(result.Count(), Is.EqualTo(1));
            AssertAuditLog(result.Single(), oldUser.Id, UserAuditService.PropertyEnabled, "False", "True", userName);
        }

        [Test]
        public void CompareUsers_RoleChanged_AuditRecordCreated()
        {
            UserEntity oldUser = CreateUser();
            UserEntity newUser = CreateUser(oldUser.Id);
            string userName = Guid.NewGuid().ToString();

            var result = new UserAuditService().CompareUsers(oldUser, new[] { UserRoles.User }, newUser, new[] { UserRoles.Admin }, false, userName);

            Assert.That(result.Count(), Is.EqualTo(1));
            AssertAuditLog(result.Single(), oldUser.Id, UserAuditService.PropertyRole, UserRoles.User, UserRoles.Admin, userName);
        }

        [Test]
        public void CompareUsers_RolesInDifferentOrder_NoAuditRecordCreated()
        {
            UserEntity oldUser = CreateUser();
            UserEntity newUser = CreateUser(oldUser.Id);

            var result = new UserAuditService().CompareUsers(oldUser, new[] { UserRoles.User, UserRoles.Admin }, newUser, new[] { UserRoles.Admin, UserRoles.User }, false, "tester");

            Assert.That(result.Count(), Is.EqualTo(0));
        }

        [Test]
        public void CompareUsers_PasswordUpdated_MaskedAuditRecordCreated()
        {
            UserEntity oldUser = CreateUser();
            UserEntity newUser = CreateUser(oldUser.Id);
            string[] roles = { UserRoles.User };
            string userName = Guid.NewGuid().ToString();

            var result = new UserAuditService().CompareUsers(oldUser, roles, newUser, roles, true, userName);

            Assert.That(result.Count(), Is.EqualTo(1));
            AssertAuditLog(result.Single(), oldUser.Id, UserAuditService.PropertyPassword, UserAuditService.PasswordMask, UserAuditService.PasswordMask, userName);
        }

        [Test]
        public void CompareUsers_AllPropertiesChanged_AllAuditRecordsCreated()
        {
            UserEntity oldUser = CreateUser();
            UserEntity newUser = CreateUser(oldUser.Id);
            newUser.Email = "changed@test.com";
            newUser.LockoutEnd = DateTimeOffset.MaxValue;

            var result = new UserAuditService().CompareUsers(oldUser, new[] { UserRoles.User }, newUser, new[] { UserRoles.Admin }, true, "tester").ToList();

            Assert.That(result.Count, Is.EqualTo(4));
            Assert.That(result.Select(x => x.PropertyName), Is.EquivalentTo(new[] { UserAuditService.PropertyEmail, UserAuditService.PropertyEnabled, UserAuditService.PropertyRole, UserAuditService.PropertyPassword }));
        }

        #endregion

        #region WriteAuditLogsAsync Tests

        [Test]
        public void WriteAuditLogsAsync_MultipleLogs_InsertsEachLog()
        {
            IDbContext dbContext = Substitute.For<IDbContext>();
            UserAuditLogEntity[] logs =
            {
                new UserAuditLogEntity(Guid.NewGuid().ToString(), "A", "1", "2", "tester"),
                new UserAuditLogEntity(Guid.NewGuid().ToString(), "B", "1", "2", "tester"),
            };

            new UserAuditService().WriteAuditLogsAsync(dbContext, logs).GetAwaiter().GetResult();

            dbContext.Received(1).ExecuteNonQueryAsync(Arg.Is<string>(x => x.Contains("INSERT INTO UserAuditLog")), logs[0]);
            dbContext.Received(1).ExecuteNonQueryAsync(Arg.Is<string>(x => x.Contains("INSERT INTO UserAuditLog")), logs[1]);
        }

        [Test]
        public void WriteAuditLogsAsync_Integration_RecordsPersisted()
        {
            using (DbIntegrationTestHelper dbIntegrationTestHelper = new DbIntegrationTestHelper())
            {
                dbIntegrationTestHelper.CreateDatabase();

                using (IDbContext dbContext = dbIntegrationTestHelper.DbContextFactory.GetDefaultDbContext())
                {
                    string userId = Guid.NewGuid().ToString();
                    UserAuditLogEntity log = new UserAuditLogEntity(userId, UserAuditService.PropertyEmail, "a@test.com", "b@test.com", "tester");

                    new UserAuditService().WriteAuditLogsAsync(dbContext, new[] { log }).GetAwaiter().GetResult();

                    var result = dbContext.QueryAsync<UserAuditLogEntity>("SELECT * FROM UserAuditLog WHERE UserId = @UserId", new { UserId = userId }).GetAwaiter().GetResult().ToList();
                    Assert.That(result.Count, Is.EqualTo(1));
                    Assert.That(result[0].FromValue, Is.EqualTo("a@test.com"));
                    Assert.That(result[0].ToValue, Is.EqualTo("b@test.com"));
                    Assert.That(result[0].UserName, Is.EqualTo("tester"));
                }
            }
        }

        #endregion

        private static UserEntity CreateUser(string? id = null)
        {
            return new UserEntity()
            {
                Id = id ?? Guid.NewGuid().ToString(),
                Email = "user@test.com",
                LockoutEnabled = true,
                LockoutEnd = null
            };
        }

        private static void AssertAuditLog(UserAuditLogEntity log, string userId, string propertyName, string fromValue, string toValue, string userName)
        {
            Assert.That(log.UserId, Is.EqualTo(userId));
            Assert.That(log.PropertyName, Is.EqualTo(propertyName));
            Assert.That(log.FromValue, Is.EqualTo(fromValue));
            Assert.That(log.ToValue, Is.EqualTo(toValue));
            Assert.That(log.UserName, Is.EqualTo(userName));
        }
    }
}
