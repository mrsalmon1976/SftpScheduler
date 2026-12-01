using NSubstitute;
using SftpScheduler.BLL.Identity;
using SftpSchedulerService.ViewOrchestrators.Api.UserAuditLog;

namespace SftpSchedulerService.Tests.Controllers.Api
{
    [TestFixture]
    public class UsersControllerTests
    {
        const string UrlAuditLogs = "/api/users/{0}/auditlogs";

        #region GetAuditLogs Tests

        [Test]
        public void GetAuditLogs_ExecuteSuccess()
        {
            // setup
            string userId = Guid.NewGuid().ToString();
            string url = String.Format(UrlAuditLogs, userId);
            string[] roles = { UserRoles.User };
            IUserAuditLogFetchAllOrchestrator orchestrator = Substitute.For<IUserAuditLogFetchAllOrchestrator>();
            var configureServices = ControllerTestHelper.CreateConfiguration<IUserAuditLogFetchAllOrchestrator>(orchestrator);

            // execute
            ControllerTestHelper.ExecuteSuccess(url, HttpMethod.Get, null, roles, configureServices);

            // assert
            orchestrator.Received(1).Execute(userId);
        }

        [Test]
        public void GetAuditLogs_ExecuteUnauthorised()
        {
            // setup
            string url = String.Format(UrlAuditLogs, Guid.NewGuid().ToString());
            IUserAuditLogFetchAllOrchestrator orchestrator = Substitute.For<IUserAuditLogFetchAllOrchestrator>();
            var configureServices = ControllerTestHelper.CreateConfiguration<IUserAuditLogFetchAllOrchestrator>(orchestrator);

            // execute
            ControllerTestHelper.ExecuteUnauthorised(url, HttpMethod.Get, null, configureServices);

            // assert
            orchestrator.DidNotReceive().Execute(Arg.Any<string>());
        }

        [TestCase(UserRoles.Admin, UserRoles.User)]
        public void GetAuditLogs_CheckAllRoles(params string[] authorisedRoles)
        {
            string url = String.Format(UrlAuditLogs, Guid.NewGuid().ToString());
            IUserAuditLogFetchAllOrchestrator orchestrator = Substitute.For<IUserAuditLogFetchAllOrchestrator>();
            ControllerTestHelper.CheckAllRoles<IUserAuditLogFetchAllOrchestrator>(orchestrator, url, HttpMethod.Get, null, authorisedRoles);
        }

        #endregion
    }
}
