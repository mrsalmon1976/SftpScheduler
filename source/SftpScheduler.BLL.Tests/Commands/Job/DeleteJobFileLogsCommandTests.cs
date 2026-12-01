using NSubstitute;
using NUnit.Framework;
using SftpScheduler.BLL.Commands.Job;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Models;

namespace SftpScheduler.BLL.Tests.Commands.Job
{
    [TestFixture]
    public class DeleteJobFileLogsCommandTests
    {
        [Test]
        public void ExecuteAsync_BatchSizeLessThanOne_ThrowsException()
        {
            IDbContext dbContext = Substitute.For<IDbContext>();
            DeleteJobFileLogsCommand cmd = new DeleteJobFileLogsCommand { BatchSize = 0 };

            Assert.ThrowsAsync<InvalidOperationException>(() => cmd.ExecuteAsync(dbContext, DateTime.Now));
            dbContext.DidNotReceive().ExecuteNonQueryAsync(Arg.Any<string>(), Arg.Any<object>());
        }

        [Test]
        public void ExecuteAsync_DeletesInBatchesUntilNoRowsRemain()
        {
            IDbContext dbContext = Substitute.For<IDbContext>();
            dbContext.ExecuteNonQueryAsync(Arg.Any<string>(), Arg.Any<object>()).Returns(10, 10, 3, 0);
            DeleteJobFileLogsCommand cmd = new DeleteJobFileLogsCommand { BatchSize = 10 };

            int result = cmd.ExecuteAsync(dbContext, DateTime.Now).GetAwaiter().GetResult();

            Assert.That(result, Is.EqualTo(23));
            dbContext.Received(4).ExecuteNonQueryAsync(Arg.Any<string>(), Arg.Any<object>());
        }

        [Test]
        public void ExecuteAsync_Cancelled_StopsDeleting()
        {
            IDbContext dbContext = Substitute.For<IDbContext>();
            using CancellationTokenSource cts = new CancellationTokenSource();
            dbContext.ExecuteNonQueryAsync(Arg.Any<string>(), Arg.Any<object>()).Returns(x => { cts.Cancel(); return 10; });
            DeleteJobFileLogsCommand cmd = new DeleteJobFileLogsCommand { BatchSize = 10 };

            Assert.CatchAsync<OperationCanceledException>(() => cmd.ExecuteAsync(dbContext, DateTime.Now, cts.Token));
            dbContext.Received(1).ExecuteNonQueryAsync(Arg.Any<string>(), Arg.Any<object>());
        }

        [Test]
        public void ExecuteAsync_Integration_DeletesOnlyLogsOlderThanDate()
        {
            using (DbIntegrationTestHelper dbIntegrationTestHelper = new DbIntegrationTestHelper())
            {
                dbIntegrationTestHelper.CreateDatabase();

                using (IDbContext dbContext = dbIntegrationTestHelper.DbContextFactory.GetDefaultDbContext())
                {
                    HostEntity hostEntity = dbIntegrationTestHelper.CreateHostEntity(dbContext);
                    JobEntity job1 = dbIntegrationTestHelper.CreateJobEntity(dbContext, hostEntity.Id);
                    JobEntity job2 = dbIntegrationTestHelper.CreateJobEntity(dbContext, hostEntity.Id);

                    DateTime now = DateTime.Now;
                    DateTime olderThan = now.AddDays(-30);

                    // 5 old logs across two jobs - with a batch size of 2 this needs multiple batches
                    InsertJobFileLog(dbContext, job1.Id, now.AddDays(-400));
                    InsertJobFileLog(dbContext, job2.Id, now.AddDays(-100));
                    InsertJobFileLog(dbContext, job1.Id, now.AddDays(-31));
                    InsertJobFileLog(dbContext, job2.Id, olderThan.AddSeconds(-1));
                    InsertJobFileLog(dbContext, job1.Id, olderThan.AddMilliseconds(-1));

                    // logs on or after the date are kept
                    JobFileLogEntity onBoundary = InsertJobFileLog(dbContext, job1.Id, olderThan);
                    JobFileLogEntity recent1 = InsertJobFileLog(dbContext, job2.Id, now.AddDays(-29));
                    JobFileLogEntity recent2 = InsertJobFileLog(dbContext, job1.Id, now);

                    DeleteJobFileLogsCommand cmd = new DeleteJobFileLogsCommand { BatchSize = 2 };
                    int result = cmd.ExecuteAsync(dbContext, olderThan).GetAwaiter().GetResult();

                    int[] remainingIds = dbContext.QueryAsync<int>("SELECT Id FROM JobFileLog ORDER BY Id").GetAwaiter().GetResult().ToArray();

                    Assert.That(result, Is.EqualTo(5));
                    Assert.That(remainingIds, Is.EqualTo(new[] { onBoundary.Id, recent1.Id, recent2.Id }));
                }
            }
        }

        [Test]
        public void ExecuteAsync_Integration_NoLogs_ReturnsZero()
        {
            using (DbIntegrationTestHelper dbIntegrationTestHelper = new DbIntegrationTestHelper())
            {
                dbIntegrationTestHelper.CreateDatabase();

                using (IDbContext dbContext = dbIntegrationTestHelper.DbContextFactory.GetDefaultDbContext())
                {
                    DeleteJobFileLogsCommand cmd = new DeleteJobFileLogsCommand();
                    int result = cmd.ExecuteAsync(dbContext, DateTime.Now).GetAwaiter().GetResult();

                    Assert.That(result, Is.EqualTo(0));
                }
            }
        }

        private static JobFileLogEntity InsertJobFileLog(IDbContext dbContext, int jobId, DateTime startDate)
        {
            JobFileLogEntity jobFileLog = new JobFileLogEntity { JobId = jobId, FileName = Guid.NewGuid().ToString(), FileLength = 100, StartDate = startDate, EndDate = startDate.AddSeconds(1) };
            new CreateJobFileLogCommand().ExecuteAsync(dbContext, jobFileLog).GetAwaiter().GetResult();
            return jobFileLog;
        }
    }
}
