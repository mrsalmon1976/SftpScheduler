using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Models;
using SftpScheduler.BLL.Repositories;
using SftpScheduler.Test.Common;
using SftpSchedulerService.Models.UserAuditLog;
using SftpSchedulerService.ViewOrchestrators.Api.UserAuditLog;

#pragma warning disable CS8600 // Converting null literal or possible null value to non-nullable type.
#pragma warning disable CS8602 // Dereference of a possibly null reference.

namespace SftpSchedulerService.Tests.ViewOrchestrators.Api.UserAuditLog
{
    [TestFixture]
    public class UserAuditLogFetchAllOrchestratorTests
    {
        [Test]
        public void Execute_OnFetch_ReturnsOk()
        {
            IDbContext dbContext = new SubstituteBuilder<IDbContext>().Build();
            IDbContextFactory dbContextFactory = new SubstituteBuilder<IDbContextFactory>().Build();
            dbContextFactory.GetDefaultDbContext().Returns(dbContext);
            IUserAuditLogRepository userAuditLogRepo = Substitute.For<IUserAuditLogRepository>();
            string userId = Guid.NewGuid().ToString();

            UserAuditLogEntity[] userAuditLogEntities = { new SubstituteBuilder<UserAuditLogEntity>().WithRandomProperties().WithProperty(x => x.UserId, userId).Build() };
            userAuditLogRepo.GetByAllUserAsync(dbContext, userId).Returns(userAuditLogEntities);

            // execute
            UserAuditLogFetchAllOrchestrator orchestrator = new UserAuditLogFetchAllOrchestrator(dbContextFactory, userAuditLogRepo);
            var result = orchestrator.Execute(userId).Result as OkObjectResult;

            // assert
            Assert.That(result, Is.Not.Null);
            IEnumerable<UserAuditLogViewModel> viewModels = (IEnumerable<UserAuditLogViewModel>)result.Value;
            Assert.That(viewModels, Is.Not.Null);
            Assert.That(viewModels.Count(), Is.EqualTo(1));
            Assert.That(viewModels.Single().UserId, Is.EqualTo(userId));
            userAuditLogRepo.Received(1).GetByAllUserAsync(dbContext, userId);
        }
    }
}
