using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using SftpScheduler.BLL.Commands.Notification;
using SftpScheduler.BLL.Commands.Setting;
using SftpScheduler.BLL.Config;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Jobs;
using SftpScheduler.BLL.Models;
using SftpScheduler.BLL.Utility;
using SftpSchedulerService.Config;
using SftpSchedulerService.Mapping;
using SftpSchedulerService.Models;
using SftpSchedulerService.Models.Settings;
using SftpSchedulerService.Validators;

namespace SftpSchedulerService.ViewOrchestrators.Api.Settings
{
    public interface ISettingsUpdateOrchestrator : IViewOrchestrator
    {
        Task<IActionResult> Execute(GlobalSettingsViewModel globalSettingsViewModel);
    }

    public class SettingsUpdateOrchestrator : ISettingsUpdateOrchestrator
    {
        private readonly IDbContextFactory _dbContextFactory;
        private readonly IGlobalUserSettingProvider _globalUserSettingProvider;
        private readonly IStartupSettingProvider _startupSettingProvider;
        private readonly IUpsertDigestCommand _upsertDigestCommand;
        private readonly IUpsertGlobalUserSettingCommand _upsertGlobalUserSettingCommand;
        private readonly IGlobalSettingsValidator _globalSettingsValidator;

        public SettingsUpdateOrchestrator(IDbContextFactory dbContextFactory, IGlobalUserSettingProvider globalUserSettingProvider, IStartupSettingProvider startupSettingProvider, IUpsertDigestCommand upsertDigestCommand, IUpsertGlobalUserSettingCommand upsertGlobalUserSettingCommand, IGlobalSettingsValidator globalSettingsValidator)
        {
            _dbContextFactory = dbContextFactory;
            _globalUserSettingProvider = globalUserSettingProvider;
            _startupSettingProvider = startupSettingProvider;
            _upsertDigestCommand = upsertDigestCommand;
            _upsertGlobalUserSettingCommand = upsertGlobalUserSettingCommand;
            _globalSettingsValidator = globalSettingsValidator;
        }

        public async Task<IActionResult> Execute(GlobalSettingsViewModel globalSettingsViewModel)
        {
            // validate everything before anything is saved
            var validationResult = _globalSettingsValidator.Validate(globalSettingsViewModel);
            if (!validationResult.IsValid)
            {
                return new BadRequestObjectResult(validationResult);
            }

            // startup settings first - only save if they have changed
            var currentStartupSettings = _startupSettingProvider.Load();
            StartupSettings newStartupSettings = new StartupSettings();
            newStartupSettings.PopulateFrom(globalSettingsViewModel);

            if (!currentStartupSettings.Equals(newStartupSettings))
            {
                await _startupSettingProvider.Save(newStartupSettings);
            }

            using IDbContext dbContext = _dbContextFactory.GetDefaultDbContext();

            GlobalSettingsViewModel currentStoredSettings = new GlobalSettingsViewModel();
            currentStoredSettings.PopulateFrom(_globalUserSettingProvider);

            // check digest values - if either of these change we need to update the digest job
            bool digestTimeChanged = await _globalUserSettingProvider.UpdateChangedValue(dbContext, GlobalUserSettingKey.DigestTime, currentStoredSettings.DigestTime, globalSettingsViewModel.DigestTime);
            bool digestDaysChanged = await _globalUserSettingProvider.UpdateChangedValue(dbContext, GlobalUserSettingKey.DigestDays, currentStoredSettings.DigestDays, globalSettingsViewModel.DigestDays);

            if (digestDaysChanged || digestTimeChanged)
            {
                IEnumerable<DayOfWeek> digestDays = globalSettingsViewModel.DigestDays.Select(x => Enum.Parse<DayOfWeek>(x));
                await _upsertDigestCommand.Execute(digestDays, globalSettingsViewModel.DigestTime);
            }

            // run in all the simple settings - these will only update if their value has changed
            // (the file log cleanup job reads the retention value each time it runs, so it does not need rescheduling)
            await _globalUserSettingProvider.UpdateChangedValue(dbContext, GlobalUserSettingKey.FileLogRetentionDays, currentStoredSettings.FileLogRetentionDays, globalSettingsViewModel.FileLogRetentionDays);
            await _globalUserSettingProvider.UpdateChangedValue(dbContext, GlobalUserSettingKey.SmtpHost, currentStoredSettings.SmtpHost, globalSettingsViewModel.SmtpHost);
            await _globalUserSettingProvider.UpdateChangedValue(dbContext, GlobalUserSettingKey.SmtpPort, currentStoredSettings.SmtpPort, globalSettingsViewModel.SmtpPort);
            await _globalUserSettingProvider.UpdateChangedValue(dbContext, GlobalUserSettingKey.SmtpUserName, currentStoredSettings.SmtpUserName, globalSettingsViewModel.SmtpUserName);
            // the password is only updated if the user has chosen to change it - otherwise the (blank) value supplied by the
            // client would overwrite the stored password
            if (!globalSettingsViewModel.SmtpPasswordIgnored)
            {
                await _globalUserSettingProvider.UpdateChangedValue(dbContext, GlobalUserSettingKey.SmtpPassword, currentStoredSettings.SmtpPassword, globalSettingsViewModel.SmtpPassword);
            }
            await _globalUserSettingProvider.UpdateChangedValue(dbContext, GlobalUserSettingKey.SmtpEnableSsl, currentStoredSettings.SmtpEnableSsl, globalSettingsViewModel.SmtpEnableSsl);
            await _globalUserSettingProvider.UpdateChangedValue(dbContext, GlobalUserSettingKey.SmtpFromName, currentStoredSettings.SmtpFromName, globalSettingsViewModel.SmtpFromName);
            await _globalUserSettingProvider.UpdateChangedValue(dbContext, GlobalUserSettingKey.SmtpFromEmail, currentStoredSettings.SmtpFromEmail, globalSettingsViewModel.SmtpFromEmail);

            return new OkResult();
        }
    }
}
