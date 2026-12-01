using Microsoft.EntityFrameworkCore;
using NSubstitute;
using NUnit.Framework;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Models;
using SftpScheduler.BLL.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SftpScheduler.BLL.Tests.Repositories
{
    [TestFixture]
    public class JobFileLogRepositoryTests
    {

        #region GetAllByJobAsync Tests

        [Test]
        public void GetAllByJobAsync_OnExecute_PerformsQuery()
        {
            IDbContext dbContext = Substitute.For<IDbContext>();
            dbContext.QueryAsync<JobFileLogEntity>(Arg.Any<string>(), Arg.Any<object>()).Returns(new[] { new JobFileLogEntity(), new JobFileLogEntity() });

            JobFileLogRepository jobLogRepo = new JobFileLogRepository();
            IEnumerable<JobFileLogEntity> result = jobLogRepo.GetAllByJobAsync(dbContext, 1, 2, 3).Result;

            dbContext.Received(1).QueryAsync<JobFileLogEntity>(Arg.Any<string>(), Arg.Any<object>());
            Assert.That(result.Count(), Is.EqualTo(2));

        }

        [Test]
        public void GetAllByJobAsync_Integration_ReturnsDbRecords()
        {
            using (DbIntegrationTestHelper dbIntegrationTestHelper = new DbIntegrationTestHelper())
            {
                dbIntegrationTestHelper.CreateDatabase();

                using (IDbContext dbContext = dbIntegrationTestHelper.DbContextFactory.GetDefaultDbContext())
                {
                    HostEntity hostEntity = dbIntegrationTestHelper.CreateHostEntity(dbContext);

                    JobEntity jobEntity = dbIntegrationTestHelper.CreateJobEntity(dbContext, hostEntity.Id);

                    List<JobFileLogEntity> jobLogs = CreateJobFileLogs(dbIntegrationTestHelper, dbContext, jobEntity.Id, 3);

                    JobFileLogRepository jobLogRepo = new JobFileLogRepository();
                    JobFileLogEntity[] result = jobLogRepo.GetAllByJobAsync(dbContext, jobEntity.Id, Int32.MaxValue, 100).Result.ToArray();

                    Assert.That(result.Length, Is.EqualTo(3));
                    Assert.That(result.SingleOrDefault(x => x.Id == jobLogs[0].Id), Is.Not.Null);
                    Assert.That(result.SingleOrDefault(x => x.Id == jobLogs[1].Id), Is.Not.Null);
                    Assert.That(result.SingleOrDefault(x => x.Id == jobLogs[2].Id), Is.Not.Null);
                }
            }
        }

        [Test]
        public void GetAllByJobAsync_Integration_ReturnsLimit()
        {
            using (DbIntegrationTestHelper dbIntegrationTestHelper = new DbIntegrationTestHelper())
            {
                dbIntegrationTestHelper.CreateDatabase();

                using (IDbContext dbContext = dbIntegrationTestHelper.DbContextFactory.GetDefaultDbContext())
                {
                    HostEntity hostEntity = dbIntegrationTestHelper.CreateHostEntity(dbContext);

                    JobEntity jobEntity = dbIntegrationTestHelper.CreateJobEntity(dbContext, hostEntity.Id);

                    List<JobFileLogEntity> jobLogs = CreateJobFileLogs(dbIntegrationTestHelper, dbContext, jobEntity.Id, 4);

                    JobFileLogRepository jobLogRepo = new JobFileLogRepository();
                    JobFileLogEntity[] result = jobLogRepo.GetAllByJobAsync(dbContext, jobEntity.Id, Int32.MaxValue, 2).Result.ToArray();

                    Assert.That(result.Length, Is.EqualTo(2));
                    Assert.That(result.SingleOrDefault(x => x.Id == jobLogs[3].Id), Is.Not.Null);
                    Assert.That(result.SingleOrDefault(x => x.Id == jobLogs[2].Id), Is.Not.Null);
                    Assert.That(result.SingleOrDefault(x => x.Id == jobLogs[1].Id), Is.Null);
                }
            }
        }

        [Test]
        public void GetAllByJobAsync_Integration_ExcludesByMaxId()
        {
            using (DbIntegrationTestHelper dbIntegrationTestHelper = new DbIntegrationTestHelper())
            {
                dbIntegrationTestHelper.CreateDatabase();

                using (IDbContext dbContext = dbIntegrationTestHelper.DbContextFactory.GetDefaultDbContext())
                {
                    HostEntity hostEntity = dbIntegrationTestHelper.CreateHostEntity(dbContext);

                    JobEntity jobEntity = dbIntegrationTestHelper.CreateJobEntity(dbContext, hostEntity.Id);

                    List<JobFileLogEntity> jobLogs = CreateJobFileLogs(dbIntegrationTestHelper, dbContext, jobEntity.Id, 4);

                    JobFileLogRepository jobLogRepo = new JobFileLogRepository();
                    JobFileLogEntity[] result = jobLogRepo.GetAllByJobAsync(dbContext, jobEntity.Id, jobLogs[2].Id, 100).Result.ToArray();

                    Assert.That(result.Length, Is.EqualTo(3));
                    Assert.That(result.SingleOrDefault(x => x.Id == jobLogs[3].Id), Is.Null);
                    Assert.That(result.SingleOrDefault(x => x.Id == jobLogs[2].Id), Is.Not.Null);
                    Assert.That(result.SingleOrDefault(x => x.Id == jobLogs[1].Id), Is.Not.Null);
                }
            }
        }

        #endregion

        #region GetLatestByJobIdsAsync Tests

        [Test]
        public void GetLatestByJobIdsAsync_NoJobIds_DoesNotQuery()
        {
            IDbContext dbContext = Substitute.For<IDbContext>();

            JobFileLogRepository jobLogRepo = new JobFileLogRepository();
            IEnumerable<JobFileLogEntity> result = jobLogRepo.GetLatestByJobIdsAsync(dbContext, Enumerable.Empty<int>()).Result;

            Assert.That(result, Is.Empty);
            dbContext.DidNotReceive().QueryAsync<JobFileLogEntity>(Arg.Any<string>(), Arg.Any<object>());
        }

        [Test]
        public void GetLatestByJobIdsAsync_Integration_ReturnsLatestPerJob()
        {
            using (DbIntegrationTestHelper dbIntegrationTestHelper = new DbIntegrationTestHelper())
            {
                dbIntegrationTestHelper.CreateDatabase();

                using (IDbContext dbContext = dbIntegrationTestHelper.DbContextFactory.GetDefaultDbContext())
                {
                    HostEntity hostEntity = dbIntegrationTestHelper.CreateHostEntity(dbContext);

                    JobEntity job1 = dbIntegrationTestHelper.CreateJobEntity(dbContext, hostEntity.Id);
                    JobEntity job2 = dbIntegrationTestHelper.CreateJobEntity(dbContext, hostEntity.Id);
                    JobEntity jobNoLogs = dbIntegrationTestHelper.CreateJobEntity(dbContext, hostEntity.Id);
                    JobEntity jobNotRequested = dbIntegrationTestHelper.CreateJobEntity(dbContext, hostEntity.Id);

                    DateTime now = DateTime.Now;
                    // logs for the jobs are interleaved, as they would be when jobs run alongside each other
                    InsertJobFileLog(dbContext, job2.Id, "job2-older.txt", now.AddDays(-10));
                    InsertJobFileLog(dbContext, job1.Id, "job1-older.txt", now.AddDays(-5));
                    JobFileLogEntity job2Latest = InsertJobFileLog(dbContext, job2.Id, "job2-latest.txt", now.AddDays(-2));
                    JobFileLogEntity job1Latest = InsertJobFileLog(dbContext, job1.Id, "job1-latest.txt", now.AddDays(-1));
                    InsertJobFileLog(dbContext, jobNotRequested.Id, "not-requested.txt", now);

                    JobFileLogRepository jobLogRepo = new JobFileLogRepository();
                    JobFileLogEntity[] result = jobLogRepo.GetLatestByJobIdsAsync(dbContext, new[] { job1.Id, job2.Id, jobNoLogs.Id }).Result.ToArray();

                    Assert.That(result.Length, Is.EqualTo(2));
                    Assert.That(result.Single(x => x.JobId == job1.Id).Id, Is.EqualTo(job1Latest.Id));
                    Assert.That(result.Single(x => x.JobId == job1.Id).FileName, Is.EqualTo(job1Latest.FileName));
                    Assert.That(result.Single(x => x.JobId == job2.Id).Id, Is.EqualTo(job2Latest.Id));
                }
            }
        }

        [Test]
        public void GetLatestByJobIdsAsync_Integration_MostRecentlyLoggedWinsWhenStartDateGoesBackwards()
        {
            // StartDate is server local time, so it can go backwards (e.g. clocks going back at the end of daylight
            // saving) - the most recently logged row must still be treated as the latest transfer
            using (DbIntegrationTestHelper dbIntegrationTestHelper = new DbIntegrationTestHelper())
            {
                dbIntegrationTestHelper.CreateDatabase();

                using (IDbContext dbContext = dbIntegrationTestHelper.DbContextFactory.GetDefaultDbContext())
                {
                    HostEntity hostEntity = dbIntegrationTestHelper.CreateHostEntity(dbContext);
                    JobEntity job = dbIntegrationTestHelper.CreateJobEntity(dbContext, hostEntity.Id);

                    DateTime beforeClockChange = new DateTime(2025, 10, 26, 2, 50, 0);
                    InsertJobFileLog(dbContext, job.Id, "before-clock-change.txt", beforeClockChange);
                    JobFileLogEntity afterClockChange = InsertJobFileLog(dbContext, job.Id, "after-clock-change.txt", beforeClockChange.AddMinutes(-50));

                    JobFileLogRepository jobLogRepo = new JobFileLogRepository();
                    JobFileLogEntity[] result = jobLogRepo.GetLatestByJobIdsAsync(dbContext, new[] { job.Id }).Result.ToArray();

                    Assert.That(result.Length, Is.EqualTo(1));
                    Assert.That(result[0].Id, Is.EqualTo(afterClockChange.Id));
                    Assert.That(result[0].FileName, Is.EqualTo("after-clock-change.txt"));
                }
            }
        }

        [Test]
        public void GetLatestByJobIdsAsync_Integration_DuplicateJobIds_ReturnsOneRowPerJob()
        {
            using (DbIntegrationTestHelper dbIntegrationTestHelper = new DbIntegrationTestHelper())
            {
                dbIntegrationTestHelper.CreateDatabase();

                using (IDbContext dbContext = dbIntegrationTestHelper.DbContextFactory.GetDefaultDbContext())
                {
                    HostEntity hostEntity = dbIntegrationTestHelper.CreateHostEntity(dbContext);
                    JobEntity job = dbIntegrationTestHelper.CreateJobEntity(dbContext, hostEntity.Id);
                    InsertJobFileLog(dbContext, job.Id, "a.txt", DateTime.Now.AddHours(-1));
                    JobFileLogEntity latest = InsertJobFileLog(dbContext, job.Id, "b.txt", DateTime.Now);

                    JobFileLogRepository jobLogRepo = new JobFileLogRepository();
                    JobFileLogEntity[] result = jobLogRepo.GetLatestByJobIdsAsync(dbContext, new[] { job.Id, job.Id }).Result.ToArray();

                    Assert.That(result.Length, Is.EqualTo(1));
                    Assert.That(result[0].Id, Is.EqualTo(latest.Id));
                }
            }
        }

        #endregion

        #region GetFileCountsByJobBetweenAsync Tests

        [Test]
        public void GetFileCountsByJobBetweenAsync_Integration_CountsFilesPerJobWithinRange()
        {
            using (DbIntegrationTestHelper dbIntegrationTestHelper = new DbIntegrationTestHelper())
            {
                dbIntegrationTestHelper.CreateDatabase();

                using (IDbContext dbContext = dbIntegrationTestHelper.DbContextFactory.GetDefaultDbContext())
                {
                    HostEntity hostEntity = dbIntegrationTestHelper.CreateHostEntity(dbContext);

                    JobEntity job1 = dbIntegrationTestHelper.CreateJobEntity(dbContext, hostEntity.Id);
                    JobEntity job2 = dbIntegrationTestHelper.CreateJobEntity(dbContext, hostEntity.Id);
                    JobEntity jobOutsideRange = dbIntegrationTestHelper.CreateJobEntity(dbContext, hostEntity.Id);
                    dbIntegrationTestHelper.CreateJobEntity(dbContext, hostEntity.Id);

                    DateTime rangeStart = new DateTime(2025, 3, 1);
                    DateTime rangeEnd = new DateTime(2025, 3, 31).AddDays(1).AddTicks(-1);

                    // boundaries are inclusive
                    InsertJobFileLog(dbContext, job1.Id, "job1-start.txt", rangeStart);
                    InsertJobFileLog(dbContext, job1.Id, "job1-middle.txt", new DateTime(2025, 3, 15, 10, 0, 0));
                    InsertJobFileLog(dbContext, job1.Id, "job1-end.txt", new DateTime(2025, 3, 31, 23, 59, 59));
                    InsertJobFileLog(dbContext, job2.Id, "job2.txt", new DateTime(2025, 3, 10));
                    // just outside the range on either side
                    InsertJobFileLog(dbContext, job1.Id, "job1-before.txt", rangeStart.AddSeconds(-1));
                    InsertJobFileLog(dbContext, job2.Id, "job2-after.txt", new DateTime(2025, 4, 1));
                    InsertJobFileLog(dbContext, jobOutsideRange.Id, "outside.txt", new DateTime(2025, 1, 1));

                    JobFileLogRepository jobLogRepo = new JobFileLogRepository();
                    JobFileCountEntity[] result = jobLogRepo.GetFileCountsByJobBetweenAsync(dbContext, rangeStart, rangeEnd).Result.ToArray();

                    Assert.That(result.Length, Is.EqualTo(2));
                    Assert.That(result.Single(x => x.JobId == job1.Id).FileCount, Is.EqualTo(3));
                    Assert.That(result.Single(x => x.JobId == job2.Id).FileCount, Is.EqualTo(1));
                }
            }
        }

        #endregion

        private static JobFileLogEntity InsertJobFileLog(IDbContext dbContext, int jobId, string fileName, DateTime startDate)
        {
            JobFileLogEntity jobFileLog = new JobFileLogEntity { JobId = jobId, FileName = fileName, FileLength = 100, StartDate = startDate, EndDate = startDate.AddSeconds(1) };
            dbContext.ExecuteNonQueryAsync(@"INSERT INTO JobFileLog (JobId, FileName, FileLength, StartDate, EndDate) VALUES (@JobId, @FileName, @FileLength, @StartDate, @EndDate)", jobFileLog).GetAwaiter().GetResult();
            jobFileLog.Id = dbContext.ExecuteScalarAsync<int>("select last_insert_rowid()").GetAwaiter().GetResult();
            return jobFileLog;
        }

        private List<JobFileLogEntity> CreateJobFileLogs(DbIntegrationTestHelper dbIntegrationTestHelper, IDbContext dbContext, int jobId, int count)
        {
            List<JobFileLogEntity> jobLogs = new List<JobFileLogEntity>();
            for (int i=0; i< count; i++)
            {
                JobFileLogEntity jobLogEntity = dbIntegrationTestHelper.CreateJobFileLogEntity(dbContext, jobId);
                jobLogs.Add(jobLogEntity);
            }
            return jobLogs;
        }

        

    }
}
