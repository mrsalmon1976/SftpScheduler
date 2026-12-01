using Microsoft.Extensions.Logging;
using Quartz;
using SftpScheduler.BLL.Commands.Job;
using SftpScheduler.BLL.Config;
using SftpScheduler.BLL.Data;
using SftpScheduler.Common;

namespace SftpScheduler.BLL.Jobs
{
    /// <summary>
    /// Runs hourly, deleting file transfer logs (JobFileLog) that are older than the configured retention period.
    /// </summary>
    [DisallowConcurrentExecution]
    public class FileLogCleanupJob : IJob
    {
        public const string GroupName = "FileLogCleanupJob";

        /// <summary>
        /// Runs every hour, on the hour (server time).  Running frequently keeps each run small, rather than deleting a full
        /// day's worth of logs at once.
        /// </summary>
        public const string CronSchedule = "0 0 * ? * * *";

        private readonly ILogger<FileLogCleanupJob> _logger;
        private readonly IDbContextFactory _dbContextFactory;
        private readonly IGlobalUserSettingProvider _globalUserSettingProvider;
        private readonly IDeleteJobFileLogsCommand _deleteJobFileLogsCommand;
        private readonly IDateTimeProvider _dateTimeProvider;

        public FileLogCleanupJob(ILogger<FileLogCleanupJob> logger
            , IDbContextFactory dbContextFactory
            , IGlobalUserSettingProvider globalUserSettingProvider
            , IDeleteJobFileLogsCommand deleteJobFileLogsCommand
            , IDateTimeProvider dateTimeProvider
            )
        {
            _logger = logger;
            _dbContextFactory = dbContextFactory;
            _globalUserSettingProvider = globalUserSettingProvider;
            _deleteJobFileLogsCommand = deleteJobFileLogsCommand;
            _dateTimeProvider = dateTimeProvider;
        }

        public async Task Execute(IJobExecutionContext context)
        {
            int retentionDays = _globalUserSettingProvider.FileLogRetentionDays;
            if (retentionDays <= 0)
            {
                _logger.LogInformation("File log retention is set to keep logs forever - exiting file log cleanup job");
                return;
            }

            DateTime now = _dateTimeProvider.Now;

            // a retention period reaching back past the start of the calendar means there is nothing that can be deleted
            if (retentionDays >= (now - DateTime.MinValue).TotalDays)
            {
                _logger.LogInformation("File log retention of {RetentionDays} days exceeds the supported date range - exiting file log cleanup job", retentionDays);
                return;
            }

            DateTime olderThan = now.AddDays(-retentionDays);
            _logger.LogInformation("File log cleanup started - deleting file logs started before {OlderThan:yyyy-MM-dd HH:mm:ss}", olderThan);

            using (IDbContext dbContext = _dbContextFactory.GetDefaultDbContext())
            {
                int deletedCount = await _deleteJobFileLogsCommand.ExecuteAsync(dbContext, olderThan, context.CancellationToken);
                _logger.LogInformation("File log cleanup complete - {DeletedCount} file log(s) deleted", deletedCount);
            }
        }

        public static string JobKeyName()
        {
            return "FileLogCleanupJob";
        }

        public static string TriggerKeyName()
        {
            return "FileLogCleanupTrigger";
        }
    }
}
