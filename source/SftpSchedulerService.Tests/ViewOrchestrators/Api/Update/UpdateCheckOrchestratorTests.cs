using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.Core;
using System.Linq;
using SftpSchedulerService.Caching;
using SftpScheduler.Common.Models;
using SftpScheduler.Common.Services;
using SftpSchedulerService.Config;
using SftpSchedulerService.Models.Update;
using SftpSchedulerService.ViewOrchestrators.Api.Update;

#pragma warning disable CS8600 // Converting null literal or possible null value to non-nullable type.
#pragma warning disable CS8602 // Dereference of a possibly null reference.

namespace SftpSchedulerService.Tests.ViewOrchestrators.Api.Update
{
    [TestFixture]
    public class UpdateCheckOrchestratorTests
    {
        [Test]
        public void Execute_VersionCheckCached_ReturnsFromCache()
        {
            // setup
            string version = Faker.RandomNumber.Next(10, 20).ToString();
            VersionCheckViewModel versionCheckViewModel = new VersionCheckViewModel();

            versionCheckViewModel.LatestReleaseVersionNumber = version;
            ICacheProvider cacheProvider = Substitute.For<ICacheProvider>();
            cacheProvider.Get<VersionCheckViewModel>(Arg.Any<string>()).Returns(versionCheckViewModel);
            
            // execute
            IUpdateCheckOrchestrator orchestrator = CreateOrchestrator(cacheProvider: cacheProvider);
            var result = orchestrator.Execute().Result as OkObjectResult;

            // assert
            Assert.That(result, Is.Not.Null);

            VersionCheckViewModel resultViewModel = result.Value as VersionCheckViewModel;
            Assert.That(resultViewModel, Is.Not.Null);
            Assert.That(resultViewModel.LatestReleaseVersionNumber, Is.EqualTo(version));

            cacheProvider.DidNotReceive().Set(Arg.Any<string>(), Arg.Any<object>(), Arg.Any<TimeSpan>());
        }

        [Test]
        public void Execute_VersionCheckNotCached_PerformsComparison()
        {
            // setup
            string version = Faker.RandomNumber.Next(10, 20).ToString();

            IVersionComparisonService versionComparisonService = Substitute.For<IVersionComparisonService>();
            AppSettings appSettings = Substitute.For<AppSettings>();
            appSettings.LatestVersionUrl.Returns("https://test.sftpscheduler/latestversion");
            appSettings.BaseDirectory.Returns(AppDomain.CurrentDomain.BaseDirectory);

            VersionComparisonResult versionComparisonResult = new VersionComparisonResult();
            versionComparisonResult.LatestReleaseVersionInfo = new ApplicationVersionInfo() { VersionNumber = version };
            versionComparisonService.CheckIfNewVersionAvailable(appSettings.LatestVersionUrl, appSettings.BaseDirectory).Returns(versionComparisonResult);

            // execute
            IUpdateCheckOrchestrator orchestrator = CreateOrchestrator(versionComparisonService, null, appSettings);
            var result = orchestrator.Execute().Result as OkObjectResult;

            // assert
            Assert.That(result, Is.Not.Null);

            VersionCheckViewModel resultViewModel = result.Value as VersionCheckViewModel;
            Assert.That(resultViewModel, Is.Not.Null);
            Assert.That(resultViewModel.LatestReleaseVersionNumber, Is.EqualTo(version));

            versionComparisonService.Received(1).CheckIfNewVersionAvailable(appSettings.LatestVersionUrl, appSettings.BaseDirectory);
        }

        [Test]
        public void Execute_VersionCheckNotCached_AddsToCache()
        {
            // setup
            string version = Faker.RandomNumber.Next(10, 20).ToString();
            VersionCheckViewModel? versionCheckViewModel = null;

            ICacheProvider cacheProvider = Substitute.For<ICacheProvider>();
            cacheProvider.Get<VersionCheckViewModel>(CacheKeys.VersionUpdateCheck).Returns(versionCheckViewModel);

            IVersionComparisonService versionComparisonService = Substitute.For<IVersionComparisonService>();
            VersionComparisonResult versionComparisonResult = new VersionComparisonResult();
            versionComparisonResult.LatestReleaseVersionInfo = new ApplicationVersionInfo() { VersionNumber = version };
            versionComparisonService.CheckIfNewVersionAvailable(Arg.Any<string>(), Arg.Any<string>()).Returns(versionComparisonResult);


            // execute
            IUpdateCheckOrchestrator orchestrator = CreateOrchestrator(versionComparisonService, cacheProvider);
            var result = orchestrator.Execute().Result as OkObjectResult;

            // assert
            Assert.That(result, Is.Not.Null);
            cacheProvider.Received(1).Set(CacheKeys.VersionUpdateCheck, Arg.Any<object>(), Arg.Any<TimeSpan>());

        }


        [Test]
        public void Execute_VersionCheckThrowsException_LogsWarningAndReturnsNoNewVersion()
        {
            // setup
            ICacheProvider cacheProvider = Substitute.For<ICacheProvider>();
            cacheProvider.Get<VersionCheckViewModel>(CacheKeys.VersionUpdateCheck).Returns((VersionCheckViewModel)null);

            IVersionComparisonService versionComparisonService = Substitute.For<IVersionComparisonService>();
            versionComparisonService.CheckIfNewVersionAvailable(Arg.Any<string>(), Arg.Any<string>())
                .Returns(Task.FromException<VersionComparisonResult>(new InvalidOperationException("boom")));

            ILogger<UpdateCheckOrchestrator> logger = Substitute.For<ILogger<UpdateCheckOrchestrator>>();

            // execute
            IUpdateCheckOrchestrator orchestrator = CreateOrchestrator(versionComparisonService, cacheProvider, logger: logger);
            var result = orchestrator.Execute().Result as OkObjectResult;

            // assert
            Assert.That(result, Is.Not.Null);
            VersionCheckViewModel viewModel = (result.Value as VersionCheckViewModel)!;
            Assert.That(viewModel, Is.Not.Null);
            Assert.That(viewModel.IsNewVersionAvailable, Is.False);
            Assert.That(viewModel.LatestReleaseVersionNumber, Is.Null);

            bool warningWasLogged = logger.ReceivedCalls().Any(call =>
                call.GetMethodInfo().Name == nameof(ILogger.Log)
                && (LogLevel)call.GetArguments()[0]! == LogLevel.Warning
                && call.GetArguments()[3] is InvalidOperationException);
            Assert.That(warningWasLogged, Is.True);
        }

        [Test]
        public void Execute_VersionCheckThrowsException_CachesFallbackViewModel()
        {
            // setup
            ICacheProvider cacheProvider = Substitute.For<ICacheProvider>();
            cacheProvider.Get<VersionCheckViewModel>(CacheKeys.VersionUpdateCheck).Returns((VersionCheckViewModel)null);

            IVersionComparisonService versionComparisonService = Substitute.For<IVersionComparisonService>();
            versionComparisonService.CheckIfNewVersionAvailable(Arg.Any<string>(), Arg.Any<string>())
                .Returns(Task.FromException<VersionComparisonResult>(new InvalidOperationException("boom")));

            // execute
            IUpdateCheckOrchestrator orchestrator = CreateOrchestrator(versionComparisonService, cacheProvider);
            _ = orchestrator.Execute().Result;

            // assert
            cacheProvider.Received(1).Set(CacheKeys.VersionUpdateCheck, Arg.Is<VersionCheckViewModel>(
                vm => vm.IsNewVersionAvailable == false && vm.LatestReleaseVersionNumber == null),
                Arg.Any<TimeSpan>());
        }

        [Test]
        public void Execute_VersionCheckNotCached_NoLatestReleaseVersionInfo_LatestReleaseVersionNumberIsNull()
        {
            // setup
            ICacheProvider cacheProvider = Substitute.For<ICacheProvider>();
            cacheProvider.Get<VersionCheckViewModel>(CacheKeys.VersionUpdateCheck).Returns((VersionCheckViewModel)null);

            IVersionComparisonService versionComparisonService = Substitute.For<IVersionComparisonService>();
            VersionComparisonResult versionComparisonResult = new VersionComparisonResult();
            versionComparisonResult.LatestReleaseVersionInfo = null;
            versionComparisonService.CheckIfNewVersionAvailable(Arg.Any<string>(), Arg.Any<string>()).Returns(versionComparisonResult);

            // execute
            IUpdateCheckOrchestrator orchestrator = CreateOrchestrator(versionComparisonService, cacheProvider);
            var result = orchestrator.Execute().Result as OkObjectResult;

            // assert
            Assert.That(result, Is.Not.Null);

            VersionCheckViewModel resultViewModel = result.Value as VersionCheckViewModel;
            Assert.That(resultViewModel, Is.Not.Null);
            Assert.That(resultViewModel.LatestReleaseVersionNumber, Is.Null);
        }

        [Test]
        public void Execute_VersionCheckNotCached_CachesForConfiguredInterval()
        {
            // setup
            ICacheProvider cacheProvider = Substitute.For<ICacheProvider>();
            cacheProvider.Get<VersionCheckViewModel>(CacheKeys.VersionUpdateCheck).Returns((VersionCheckViewModel)null);

            IVersionComparisonService versionComparisonService = Substitute.For<IVersionComparisonService>();
            versionComparisonService.CheckIfNewVersionAvailable(Arg.Any<string>(), Arg.Any<string>()).Returns(new VersionComparisonResult());

            AppSettings appSettings = Substitute.For<AppSettings>();
            appSettings.UpdateCheckIntervalInMinutes.Returns(60);

            // execute
            IUpdateCheckOrchestrator orchestrator = CreateOrchestrator(versionComparisonService, cacheProvider, appSettings);
            _ = orchestrator.Execute().Result;

            // assert
            cacheProvider.Received(1).Set(CacheKeys.VersionUpdateCheck, Arg.Any<object>(), TimeSpan.FromMinutes(60));
        }

        [Test]
        public void Execute_ConcurrentRequestsNotCached_ChecksGitHubOnce()
        {
            // setup - a real memory cache, so requests waiting on the in-flight check see its cached result
            ICacheProvider cacheProvider = new CacheProvider(new MemoryCache(new MemoryCacheOptions()));

            TaskCompletionSource<VersionComparisonResult> gitHubResponse = new TaskCompletionSource<VersionComparisonResult>();
            IVersionComparisonService versionComparisonService = Substitute.For<IVersionComparisonService>();
            versionComparisonService.CheckIfNewVersionAvailable(Arg.Any<string>(), Arg.Any<string>()).Returns(gitHubResponse.Task);

            AppSettings appSettings = Substitute.For<AppSettings>();
            appSettings.UpdateCheckIntervalInMinutes.Returns(60);

            // execute - start several requests while the GitHub call is still in flight, then let it complete
            Task<IActionResult>[] requests = Enumerable.Range(0, 5)
                .Select(_ => Task.Run(() => CreateOrchestrator(versionComparisonService, cacheProvider, appSettings).Execute()))
                .ToArray();
            Thread.Sleep(200);
            gitHubResponse.SetResult(new VersionComparisonResult() { IsNewVersionAvailable = true });
            IActionResult[] results = Task.WhenAll(requests).Result;

            // assert
            versionComparisonService.Received(1).CheckIfNewVersionAvailable(Arg.Any<string>(), Arg.Any<string>());
            foreach (IActionResult result in results)
            {
                VersionCheckViewModel viewModel = ((result as OkObjectResult)!.Value as VersionCheckViewModel)!;
                Assert.That(viewModel.IsNewVersionAvailable, Is.True);
            }
        }

        [Test]
        public void Execute_VersionCheckFailed_SubsequentRequestsUseCacheAndDoNotCheckGitHubAgain()
        {
            // setup
            ICacheProvider cacheProvider = new CacheProvider(new MemoryCache(new MemoryCacheOptions()));

            IVersionComparisonService versionComparisonService = Substitute.For<IVersionComparisonService>();
            versionComparisonService.CheckIfNewVersionAvailable(Arg.Any<string>(), Arg.Any<string>())
                .Returns(Task.FromException<VersionComparisonResult>(new HttpRequestException("rate limit exceeded")));

            AppSettings appSettings = Substitute.For<AppSettings>();
            appSettings.UpdateCheckIntervalInMinutes.Returns(60);

            // execute
            for (int i = 0; i < 3; i++)
            {
                var result = CreateOrchestrator(versionComparisonService, cacheProvider, appSettings).Execute().Result;
                Assert.That(result, Is.InstanceOf<OkObjectResult>());
            }

            // assert
            versionComparisonService.Received(1).CheckIfNewVersionAvailable(Arg.Any<string>(), Arg.Any<string>());
        }

        private UpdateCheckOrchestrator CreateOrchestrator(IVersionComparisonService? versionComparisonService = null, ICacheProvider? cacheProvider = null, AppSettings? appSettings = null, ILogger<UpdateCheckOrchestrator>? logger = null)
        {
            versionComparisonService = (versionComparisonService ?? Substitute.For<IVersionComparisonService>());
            cacheProvider = (cacheProvider ?? Substitute.For<ICacheProvider>());
            appSettings = (appSettings ?? Substitute.For<AppSettings>());
            logger = (logger ?? Substitute.For<ILogger<UpdateCheckOrchestrator>>());

            return new UpdateCheckOrchestrator(logger, versionComparisonService, cacheProvider, appSettings);
        }

    }
}
