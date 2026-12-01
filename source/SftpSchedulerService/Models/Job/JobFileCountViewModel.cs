using SftpScheduler.BLL.Models;
using SftpSchedulerService.Mapping;

namespace SftpSchedulerService.Models.Job
{
    /// <summary>
    /// Job details for the "Files per job" report, including the number of files transferred by the job in the report period.
    /// </summary>
    public class JobFileCountViewModel : JobViewModel
    {
        public int FileCount { get; set; }

        public static JobFileCountViewModel FromJobEntity(JobEntity jobEntity, int fileCount)
        {
            ArgumentNullException.ThrowIfNull(jobEntity);

            JobViewModel jobViewModel = jobEntity.ToViewModel();
            return new JobFileCountViewModel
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
                FileCount = fileCount,
            };
        }
    }
}
