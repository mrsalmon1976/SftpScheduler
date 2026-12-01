using NSubstitute;
using NUnit.Framework;
using Quartz;
using SftpScheduler.BLL.Commands.Job;
using SftpScheduler.BLL.Jobs;

namespace SftpScheduler.BLL.Tests.Commands.Job
{
    [TestFixture]
    public class ScheduleFileLogCleanupJobCommandTests
    {
        [Test]
        public void Execute_SchedulesHourlyJobReplacingAnyExisting()
        {
            // setup
            ISchedulerFactory schedulerFactory = Substitute.For<ISchedulerFactory>();
            IScheduler scheduler = Substitute.For<IScheduler>();
            schedulerFactory.GetScheduler().Returns(scheduler);

            IJobDetail? jobDetail = null;
            IReadOnlyCollection<ITrigger>? triggers = null;
            scheduler.When(x => x.ScheduleJob(Arg.Any<IJobDetail>(), Arg.Any<IReadOnlyCollection<ITrigger>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())).Do(cb =>
            {
                jobDetail = cb.ArgAt<IJobDetail>(0);
                triggers = cb.ArgAt<IReadOnlyCollection<ITrigger>>(1);
            });

            // execute
            new ScheduleFileLogCleanupJobCommand(schedulerFactory).Execute().GetAwaiter().GetResult();

            // assert
            scheduler.Received(1).ScheduleJob(Arg.Any<IJobDetail>(), Arg.Any<IReadOnlyCollection<ITrigger>>(), true, Arg.Any<CancellationToken>());
            Assert.That(jobDetail!.Key, Is.EqualTo(new JobKey(FileLogCleanupJob.JobKeyName(), FileLogCleanupJob.GroupName)));
            Assert.That(jobDetail.JobType, Is.EqualTo(typeof(FileLogCleanupJob)));

            ICronTrigger trigger = (ICronTrigger)triggers!.Single();
            Assert.That(trigger.Key, Is.EqualTo(new TriggerKey(FileLogCleanupJob.TriggerKeyName(), FileLogCleanupJob.GroupName)));
            Assert.That(trigger.CronExpressionString, Is.EqualTo(FileLogCleanupJob.CronSchedule));
        }

        [Test]
        public void CronSchedule_FiresHourlyOnTheHour()
        {
            CronExpression cron = new CronExpression(FileLogCleanupJob.CronSchedule) { TimeZone = TimeZoneInfo.Utc };
            DateTimeOffset start = new DateTimeOffset(2026, 12, 1, 23, 15, 30, TimeSpan.Zero);

            DateTimeOffset first = cron.GetNextValidTimeAfter(start)!.Value;
            DateTimeOffset second = cron.GetNextValidTimeAfter(first)!.Value;

            Assert.That(first, Is.EqualTo(new DateTimeOffset(2026, 12, 2, 0, 0, 0, TimeSpan.Zero)));
            Assert.That(second, Is.EqualTo(new DateTimeOffset(2026, 12, 2, 1, 0, 0, TimeSpan.Zero)));
        }
    }
}
