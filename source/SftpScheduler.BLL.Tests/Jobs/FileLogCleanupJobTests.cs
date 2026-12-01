using Microsoft.Extensions.Logging;
using NSubstitute;
using NUnit.Framework;
using Quartz;
using SftpScheduler.BLL.Commands.Job;
using SftpScheduler.BLL.Config;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Jobs;
using SftpScheduler.Common;

namespace SftpScheduler.BLL.Tests.Jobs
{
    [TestFixture]
    public class FileLogCleanupJobTests
    {
        [TestCase(0)]
        [TestCase(-1)]
        public void Execute_RetentionDaysNotPositive_NoLogsDeleted(int retentionDays)
        {
            IDeleteJobFileLogsCommand deleteCommand = Substitute.For<IDeleteJobFileLogsCommand>();

            FileLogCleanupJob job = CreateJob(retentionDays, deleteCommand: deleteCommand);
            job.Execute(Substitute.For<IJobExecutionContext>()).GetAwaiter().GetResult();

            deleteCommand.DidNotReceive().ExecuteAsync(Arg.Any<IDbContext>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
        }

        [TestCase(1)]
        [TestCase(30)]
        [TestCase(365)]
        public void Execute_RetentionDaysPositive_LogsOlderThanRetentionDeleted(int retentionDays)
        {
            DateTime now = new DateTime(2026, 12, 1, 23, 0, 0);
            IDbContext dbContext = Substitute.For<IDbContext>();
            IDeleteJobFileLogsCommand deleteCommand = Substitute.For<IDeleteJobFileLogsCommand>();
            using CancellationTokenSource cts = new CancellationTokenSource();
            IJobExecutionContext context = Substitute.For<IJobExecutionContext>();
            context.CancellationToken.Returns(cts.Token);

            FileLogCleanupJob job = CreateJob(retentionDays, now, dbContext, deleteCommand);
            job.Execute(context).GetAwaiter().GetResult();

            deleteCommand.Received(1).ExecuteAsync(dbContext, now.AddDays(-retentionDays), cts.Token);
            dbContext.Received(1).Dispose();
        }

        [Test]
        public void Execute_RetentionDaysExceedsDateRange_NoLogsDeleted()
        {
            IDeleteJobFileLogsCommand deleteCommand = Substitute.For<IDeleteJobFileLogsCommand>();

            FileLogCleanupJob job = CreateJob(Int32.MaxValue, deleteCommand: deleteCommand);
            Assert.DoesNotThrowAsync(() => job.Execute(Substitute.For<IJobExecutionContext>()));

            deleteCommand.DidNotReceive().ExecuteAsync(Arg.Any<IDbContext>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
        }

        private static FileLogCleanupJob CreateJob(int retentionDays, DateTime? now = null, IDbContext? dbContext = null, IDeleteJobFileLogsCommand? deleteCommand = null)
        {
            dbContext ??= Substitute.For<IDbContext>();
            IDbContextFactory dbContextFactory = Substitute.For<IDbContextFactory>();
            dbContextFactory.GetDefaultDbContext().Returns(dbContext);

            IGlobalUserSettingProvider settingProvider = Substitute.For<IGlobalUserSettingProvider>();
            settingProvider.FileLogRetentionDays.Returns(retentionDays);

            IDateTimeProvider dateTimeProvider = Substitute.For<IDateTimeProvider>();
            dateTimeProvider.Now.Returns(now ?? DateTime.Now);

            return new FileLogCleanupJob(Substitute.For<ILogger<FileLogCleanupJob>>(), dbContextFactory, settingProvider
                , deleteCommand ?? Substitute.For<IDeleteJobFileLogsCommand>(), dateTimeProvider);
        }
    }
}
