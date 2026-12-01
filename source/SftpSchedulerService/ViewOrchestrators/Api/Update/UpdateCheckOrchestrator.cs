using Microsoft.AspNetCore.Mvc;
using SftpSchedulerService.Caching;
using SftpScheduler.Common.Models;
using SftpScheduler.Common.Services;
using SftpSchedulerService.Config;
using SftpSchedulerService.Models.Update;

namespace SftpSchedulerService.ViewOrchestrators.Api.Update
{
    public interface IUpdateCheckOrchestrator : IViewOrchestrator
    {
        Task<IActionResult> Execute();
    }

    public class UpdateCheckOrchestrator : IUpdateCheckOrchestrator
    {
        // the orchestrator is scoped per request, so the lock is static to ensure that concurrent requests arriving
        // while the cache is empty (e.g. several page loads just after startup) result in a single call to GitHub
        private static readonly SemaphoreSlim _versionCheckLock = new SemaphoreSlim(1, 1);

        private readonly ILogger<UpdateCheckOrchestrator> _logger;
        private readonly IVersionComparisonService _versionComparisonService;
        private readonly ICacheProvider _cacheProvider;
        private readonly AppSettings _appSettings;

        public UpdateCheckOrchestrator(ILogger<UpdateCheckOrchestrator> logger, IVersionComparisonService versionComparisonService, ICacheProvider cacheProvider, AppSettings appSettings)
        {
            _logger = logger;
            _versionComparisonService = versionComparisonService;
            _cacheProvider = cacheProvider;
            _appSettings = appSettings;
        }

        public async Task<IActionResult> Execute()
        {
            VersionCheckViewModel viewModel = _cacheProvider.Get<VersionCheckViewModel>(CacheKeys.VersionUpdateCheck);
            if (viewModel != null)
            {
                return new OkObjectResult(viewModel);
            }

            await _versionCheckLock.WaitAsync();
            try
            {
                // another request may have populated the cache while this one was waiting for the lock
                viewModel = _cacheProvider.Get<VersionCheckViewModel>(CacheKeys.VersionUpdateCheck);
                if (viewModel == null)
                {
                    viewModel = await LoadVersionCheck();

                    // the result is cached whether or not the check succeeded, so GitHub is only called once per interval
                    _cacheProvider.Set(CacheKeys.VersionUpdateCheck, viewModel, TimeSpan.FromMinutes(_appSettings.UpdateCheckIntervalInMinutes));
                }
            }
            finally
            {
                _versionCheckLock.Release();
            }

            return new OkObjectResult(viewModel);
        }

        private async Task<VersionCheckViewModel> LoadVersionCheck()
        {
            VersionCheckViewModel viewModel = new VersionCheckViewModel();
            try
            {
                VersionComparisonResult result = await _versionComparisonService.CheckIfNewVersionAvailable(_appSettings.LatestVersionUrl, _appSettings.BaseDirectory);
                viewModel.IsNewVersionAvailable = result.IsNewVersionAvailable;
                viewModel.LatestReleaseVersionNumber = result.LatestReleaseVersionInfo?.VersionNumber;
            }
            catch (Exception ex)
            {
                // the version check is non-essential and commonly fails for transient reasons (e.g. GitHub rate
                // limiting), so log a warning and report "no new version" rather than failing the request
                _logger.LogWarning(ex, "Unable to load version information from GitHub.");
                viewModel.IsNewVersionAvailable = false;
                viewModel.LatestReleaseVersionNumber = null;
            }
            return viewModel;
        }
    }
}
