using SftpScheduler.BLL.Models;
using SftpSchedulerService.Mapping;

namespace SftpSchedulerService.Models.Job
{
    /// <summary>
    /// Job details for the "Failing jobs" report, including details of the job's most recent (failed) execution.
    /// </summary>
    public class FailingJobViewModel : JobViewModel
    {
        public DateTime? LastRunDate { get; set; }

        public string? LastErrorMessage { get; set; }

        public static FailingJobViewModel FromJobEntity(JobEntity jobEntity, JobLogEntity? lastJobLog)
        {
            ArgumentNullException.ThrowIfNull(jobEntity);

            JobViewModel jobViewModel = jobEntity.ToViewModel();
            return new FailingJobViewModel
            {
                Id = jobViewModel.Id,
                Name = jobViewModel.Name,
                HostId = jobViewModel.HostId,
                Type = jobViewModel.Type,
                Schedule = jobViewModel.Schedule,
                ScheduleInWords = jobViewModel.ScheduleInWords,
                LocalPath = jobViewModel.LocalPath,
                RemotePath = jobViewModel.RemotePath,
                DeleteAfterDownload = jobViewModel.DeleteAfterDownload,
                RemoteArchivePath = jobViewModel.RemoteArchivePath,
                LocalArchivePath = jobViewModel.LocalArchivePath,
                LocalPrefix = jobViewModel.LocalPrefix,
                LocalCopyPaths = jobViewModel.LocalCopyPaths,
                IsEnabled = jobViewModel.IsEnabled,
                RestartOnFailure = jobViewModel.RestartOnFailure,
                CompressionMode = jobViewModel.CompressionMode,
                FileMask = jobViewModel.FileMask,
                PreserveTimestamp = jobViewModel.PreserveTimestamp,
                TransferMode = jobViewModel.TransferMode,
                IgnoreFileMasks = jobViewModel.IgnoreFileMasks,
                Recursive = jobViewModel.Recursive,
                IsFailing = true,
                // StartDate is recorded in server local time; EndDate is written by SQLite in UTC, so StartDate is used
                LastRunDate = lastJobLog?.StartDate,
                LastErrorMessage = lastJobLog?.ErrorMessage,
            };
        }
    }
}
