using NSubstitute;
using NUnit.Framework;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Models;
using SftpScheduler.BLL.Repositories;

namespace SftpScheduler.BLL.Tests.Repositories
{
    [TestFixture]
    public class UserAuditLogRepositoryTests
    {
        #region GetByAllUserAsync Tests

        [Test]
        public void GetByAllUserAsync_OnExecute_PerformsQuery()
        {
            IDbContext dbContext = Substitute.For<IDbContext>();
            string userId = Guid.NewGuid().ToString();

            IUserAuditLogRepository userAuditLogRepository = new UserAuditLogRepository();
            userAuditLogRepository.GetByAllUserAsync(dbContext, userId).GetAwaiter().GetResult();

            dbContext.Received(1).QueryAsync<UserAuditLogEntity>(Arg.Any<string>(), Arg.Any<object>());
        }

        [Test]
        public void GetByAllUserAsync_Integration_ReturnsOnlyRecordsForUser()
        {
            using (DbIntegrationTestHelper dbIntegrationTestHelper = new DbIntegrationTestHelper())
            {
                dbIntegrationTestHelper.CreateDatabase();

                using (IDbContext dbContext = dbIntegrationTestHelper.DbContextFactory.GetDefaultDbContext())
                {
                    string userId = Guid.NewGuid().ToString();
                    UserAuditLogEntity userAuditLogEntity1 = dbIntegrationTestHelper.CreateUserAuditLogEntity(dbContext, userId);
                    UserAuditLogEntity userAuditLogEntity2 = dbIntegrationTestHelper.CreateUserAuditLogEntity(dbContext, userId);
                    dbIntegrationTestHelper.CreateUserAuditLogEntity(dbContext, Guid.NewGuid().ToString());

                    UserAuditLogRepository userAuditLogRepo = new UserAuditLogRepository();
                    List<UserAuditLogEntity> result = userAuditLogRepo.GetByAllUserAsync(dbContext, userId).GetAwaiter().GetResult().ToList();

                    Assert.That(result.Count, Is.EqualTo(2));
                    Assert.That(result.Single(x => x.PropertyName == userAuditLogEntity1.PropertyName), Is.Not.Null);
                    Assert.That(result.Single(x => x.PropertyName == userAuditLogEntity2.PropertyName), Is.Not.Null);
                }
            }
        }

        #endregion
    }
}
