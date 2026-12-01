using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NSubstitute;
using SftpScheduler.BLL.Config;
using SftpScheduler.BLL.Identity;
using SftpSchedulerService.Config;
using SftpSchedulerService.Models.Settings;
using SftpSchedulerService.ViewOrchestrators.Api.Settings;
using System.Net;
using System.Text;

namespace SftpSchedulerService.Tests.Controllers.Api
{
    [TestFixture]
    public class SettingsControllerTests
    {
        const string UrlPost = "/api/settings";

        #region Post Tests

        [Test]
        public void Post_ExecuteSuccess()
        {
            string[] roles = { UserRoles.Admin };
            ISettingsUpdateOrchestrator orchestrator = Substitute.For<ISettingsUpdateOrchestrator>();
            orchestrator.Execute(Arg.Any<GlobalSettingsViewModel>()).Returns(new OkResult());
            var configureServices = CreateConfiguration(orchestrator);

            ControllerTestHelper.ExecuteSuccess(UrlPost, HttpMethod.Post, CreateValidSettings(), roles, configureServices);

            orchestrator.Received(1).Execute(Arg.Any<GlobalSettingsViewModel>());
        }

        [Test]
        public void Post_ExecuteUnauthorised()
        {
            ISettingsUpdateOrchestrator orchestrator = Substitute.For<ISettingsUpdateOrchestrator>();
            orchestrator.Execute(Arg.Any<GlobalSettingsViewModel>()).Returns(new OkResult());
            var configureServices = CreateConfiguration(orchestrator);

            ControllerTestHelper.ExecuteUnauthorised(UrlPost, HttpMethod.Post, CreateValidSettings(), configureServices);

            orchestrator.DidNotReceive().Execute(Arg.Any<GlobalSettingsViewModel>());
        }

        [TestCase(UserRoles.Admin)]
        public void Post_CheckAllRoles(params string[] authorisedRoles)
        {
            ISettingsUpdateOrchestrator orchestrator = Substitute.For<ISettingsUpdateOrchestrator>();
            orchestrator.Execute(Arg.Any<GlobalSettingsViewModel>()).Returns(new OkResult());
            foreach (string role in UserRoles.AllRoles)
            {
                using var client = HttpClientTestFactory.CreateAuthenticatedHttpClient(new[] { role }, CreateConfiguration(orchestrator));
                var content = new StringContent(JsonConvert.SerializeObject(CreateValidSettings()), Encoding.UTF8, "application/json");
                HttpResponseMessage response = client.PostAsync(UrlPost, content).GetAwaiter().GetResult();

                if (authorisedRoles.Contains(role))
                {
                    response.EnsureSuccessStatusCode();
                }
                else
                {
                    Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                }
            }
        }

        [Test]
        public void Post_InvalidSettings_ReturnsBadRequestWithErrorMessagesAndNothingSaved()
        {
            // setup - the real orchestrator and validator are used, with the setting stores substituted out
            IStartupSettingProvider startupSettingProvider = Substitute.For<IStartupSettingProvider>();
            startupSettingProvider.Load().Returns(new StartupSettings());
            IGlobalUserSettingProvider globalUserSettingProvider = Substitute.For<IGlobalUserSettingProvider>();
            Action<IServiceCollection> configureServices = (services) =>
            {
                services.AddSingleton(startupSettingProvider);
                services.AddScoped(_ => globalUserSettingProvider);
            };

            GlobalSettingsViewModel settings = CreateValidSettings();
            settings.Port = 0;
            settings.SmtpPort = 70000;
            settings.SmtpFromEmail = "not-an-email";
            settings.DigestDays = new[] { "Funday" };

            // execute
            HttpResponseMessage response;
            using (var client = HttpClientTestFactory.CreateAuthenticatedHttpClient(new[] { UserRoles.Admin }, configureServices))
            {
                var content = new StringContent(JsonConvert.SerializeObject(settings), Encoding.UTF8, "application/json");
                response = client.PostAsync(UrlPost, content).GetAwaiter().GetResult();
            }

            // assert - the client reads "errorMessages" from the response body to display the errors
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            JObject body = JObject.Parse(response.Content.ReadAsStringAsync().GetAwaiter().GetResult());
            string[] errorMessages = body["errorMessages"]!.ToObject<string[]>()!;
            Assert.That(errorMessages, Has.Length.EqualTo(4));
            Assert.That(errorMessages, Has.Some.StartsWith("Port must be between"));
            Assert.That(errorMessages, Has.Some.StartsWith("SMTP port must be between"));
            Assert.That(errorMessages, Has.Some.StartsWith("SMTP from email must be a valid email address"));
            Assert.That(errorMessages, Has.Some.StartsWith("Email digest days contain invalid values"));

            startupSettingProvider.DidNotReceive().Save(Arg.Any<StartupSettings>());
            globalUserSettingProvider.ReceivedCalls().Where(c => c.GetMethodInfo().Name == nameof(IGlobalUserSettingProvider.UpdateChangedValue)).ToList()
                .ForEach(c => Assert.Fail("No settings should be updated"));
        }

        #endregion

        /// <summary>
        /// The settings controller also depends on the fetch orchestrator, which loads stored settings from the database on 
        /// construction - so the setting providers are always substituted.
        /// </summary>
        private static Action<IServiceCollection> CreateConfiguration(ISettingsUpdateOrchestrator orchestrator)
        {
            IStartupSettingProvider startupSettingProvider = Substitute.For<IStartupSettingProvider>();
            startupSettingProvider.Load().Returns(new StartupSettings());
            IGlobalUserSettingProvider globalUserSettingProvider = Substitute.For<IGlobalUserSettingProvider>();
            return (services) =>
            {
                services.AddSingleton(orchestrator);
                services.AddSingleton(startupSettingProvider);
                services.AddScoped(_ => globalUserSettingProvider);
            };
        }

        private static GlobalSettingsViewModel CreateValidSettings()
        {
            return new GlobalSettingsViewModel
            {
                MaxConcurrentJobs = 2,
                Port = 8642,
                SmtpHost = "mail.example.com",
                SmtpPort = 25,
                SmtpFromName = "SftpScheduler",
                SmtpFromEmail = "donotreply@example.com",
                DigestTime = 17,
                DigestDays = new[] { "Monday" },
            };
        }
    }
}
