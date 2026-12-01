using Quartz;
using SftpScheduler.BLL.Jobs;

namespace SftpScheduler.BLL.Commands.Job
{
    public interface IScheduleFileLogCleanupJobCommand
    {
        Task Execute();
    }

    /// <summary>
    /// Ensures the hourly file log cleanup job is scheduled.  The job always runs - it reads the retention setting each time it
    /// executes, so changes to the setting do not require the job to be rescheduled.
    /// </summary>
    public class ScheduleFileLogCleanupJobCommand : IScheduleFileLogCleanupJobCommand
    {
        private readonly ISchedulerFactory _schedulerFactory;

        public ScheduleFileLogCleanupJobCommand(ISchedulerFactory schedulerFactory)
        {
            _schedulerFactory = schedulerFactory;
        }

        public virtual async Task Execute()
        {
            IScheduler scheduler = await _schedulerFactory.GetScheduler();

            IJobDetail job = JobBuilder.Create<FileLogCleanupJob>()
                .WithIdentity(FileLogCleanupJob.JobKeyName(), FileLogCleanupJob.GroupName)
                .Build();

            ITrigger trigger = TriggerBuilder.Create()
                .WithIdentity(FileLogCleanupJob.TriggerKeyName(), FileLogCleanupJob.GroupName)
                .WithCronSchedule(FileLogCleanupJob.CronSchedule, x => x.WithMisfireHandlingInstructionDoNothing())
                .Build();

            // replace any existing job/trigger so schedule changes in new versions are always applied
            await scheduler.ScheduleJob(job, new[] { trigger }, replace: true);
        }
    }
}
