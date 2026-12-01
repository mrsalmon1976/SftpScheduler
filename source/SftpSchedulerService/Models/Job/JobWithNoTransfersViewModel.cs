using SftpScheduler.BLL.Models;
using SftpSchedulerService.Mapping;

namespace SftpSchedulerService.Models.Job
{
    /// <summary>
    /// Job details for the "Jobs without transfers" report, including the most recent transfer (if any) for the job.
    /// </summary>
    public class JobWithNoTransfersViewModel : JobViewModel
    {
        public string? LastFileName { get; set; }

        public DateTime? LastTransferDate { get; set; }

        public static JobWithNoTransfersViewModel FromJobEntity(JobEntity jobEntity, JobFileLogEntity? lastFileLog)
        {
            ArgumentNullException.ThrowIfNull(jobEntity);

            JobViewModel jobViewModel = jobEntity.ToViewModel();
            return new JobWithNoTransfersViewModel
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
                LastFileName = lastFileLog?.FileName,
                LastTransferDate = lastFileLog?.StartDate,
            };
        }
    }
}
