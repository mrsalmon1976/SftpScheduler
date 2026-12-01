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
    public class JobLogRepositoryTests
    {

        #region GetAllByJobAsync Tests

        [Test]
        public void GetAllByJobAsync_OnExecute_PerformsQuery()
        {
            IDbContext dbContext = Substitute.For<IDbContext>();
            dbContext.QueryAsync<JobLogEntity>(Arg.Any<string>(), Arg.Any<object>()).Returns(new[] { new JobLogEntity(), new JobLogEntity() });

            JobLogRepository jobLogRepo = new JobLogRepository();
            IEnumerable<JobLogEntity> result = jobLogRepo.GetAllByJobAsync(dbContext, 1, 2, 3).Result;

            dbContext.Received(1).QueryAsync<JobLogEntity>(Arg.Any<string>(), Arg.Any<object>());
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

                    List<JobLogEntity> jobLogs = CreateJobLogs(dbIntegrationTestHelper, dbContext, jobEntity.Id, 3);

                    JobLogRepository jobLogRepo = new JobLogRepository();
                    JobLogEntity[] result = jobLogRepo.GetAllByJobAsync(dbContext, jobEntity.Id, Int32.MaxValue, 100).Result.ToArray();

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

                    List<JobLogEntity> jobLogs = CreateJobLogs(dbIntegrationTestHelper, dbContext, jobEntity.Id, 4);

                    JobLogRepository jobLogRepo = new JobLogRepository();
                    JobLogEntity[] result = jobLogRepo.GetAllByJobAsync(dbContext, jobEntity.Id, Int32.MaxValue, 2).Result.ToArray();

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

                    List<JobLogEntity> jobLogs = CreateJobLogs(dbIntegrationTestHelper, dbContext, jobEntity.Id, 4);

                    JobLogRepository jobLogRepo = new JobLogRepository();
                    JobLogEntity[] result = jobLogRepo.GetAllByJobAsync(dbContext, jobEntity.Id, jobLogs[2].Id, 100).Result.ToArray();

                    Assert.That(result.Length, Is.EqualTo(3));
                    Assert.That(result.SingleOrDefault(x => x.Id == jobLogs[3].Id), Is.Null);
                    Assert.That(result.SingleOrDefault(x => x.Id == jobLogs[2].Id), Is.Not.Null);
                    Assert.That(result.SingleOrDefault(x => x.Id == jobLogs[1].Id), Is.Not.Null);
                }
            }
        }

        #endregion

        #region GetCountsSinceAsync Tests

        [Test]
        public void GetCountsSinceAsync_Integration_CountsLogsSinceDate()
        {
            using (DbIntegrationTestHelper dbIntegrationTestHelper = new DbIntegrationTestHelper())
            {
                dbIntegrationTestHelper.CreateDatabase();

                using (IDbContext dbContext = dbIntegrationTestHelper.DbContextFactory.GetDefaultDbContext())
                {
                    HostEntity hostEntity = dbIntegrationTestHelper.CreateHostEntity(dbContext);
                    JobEntity job1 = dbIntegrationTestHelper.CreateJobEntity(dbContext, hostEntity.Id);
                    JobEntity job2 = dbIntegrationTestHelper.CreateJobEntity(dbContext, hostEntity.Id);

                    DateTime since = new DateTime(2026, 6, 15, 10, 0, 0);

                    // in range
                    CreateJobLogWithStartDate(dbIntegrationTestHelper, dbContext, job1.Id, JobStatus.Success, since);
                    CreateJobLogWithStartDate(dbIntegrationTestHelper, dbContext, job1.Id, JobStatus.Failed, since.AddHours(1));
                    CreateJobLogWithStartDate(dbIntegrationTestHelper, dbContext, job2.Id, JobStatus.Failed, since.AddHours(5));
                    CreateJobLogWithStartDate(dbIntegrationTestHelper, dbContext, job2.Id, JobStatus.InProgress, since.AddHours(6));
                    // out of range
                    CreateJobLogWithStartDate(dbIntegrationTestHelper, dbContext, job1.Id, JobStatus.Failed, since.AddSeconds(-1));
                    CreateJobLogWithStartDate(dbIntegrationTestHelper, dbContext, job2.Id, JobStatus.Success, since.AddDays(-2));

                    JobLogRepository jobLogRepo = new JobLogRepository();
                    JobLogCountsEntity result = jobLogRepo.GetCountsSinceAsync(dbContext, since).Result;

                    Assert.That(result.TotalCount, Is.EqualTo(4));
                    Assert.That(result.FailedCount, Is.EqualTo(2));
                }
            }
        }

        [Test]
        public void GetCountsSinceAsync_Integration_NoLogs_ReturnsZeroes()
        {
            using (DbIntegrationTestHelper dbIntegrationTestHelper = new DbIntegrationTestHelper())
            {
                dbIntegrationTestHelper.CreateDatabase();

                using (IDbContext dbContext = dbIntegrationTestHelper.DbContextFactory.GetDefaultDbContext())
                {
                    JobLogRepository jobLogRepo = new JobLogRepository();
                    JobLogCountsEntity result = jobLogRepo.GetCountsSinceAsync(dbContext, DateTime.UtcNow.AddHours(-24)).Result;

                    Assert.That(result.TotalCount, Is.EqualTo(0));
                    Assert.That(result.FailedCount, Is.EqualTo(0));
                }
            }
        }

        #endregion

        #region GetLatestCompletedByJobIdsAsync Tests

        [Test]
        public void GetLatestCompletedByJobIdsAsync_NoJobIds_DoesNotQuery()
        {
            IDbContext dbContext = Substitute.For<IDbContext>();

            JobLogRepository jobLogRepo = new JobLogRepository();
            IEnumerable<JobLogEntity> result = jobLogRepo.GetLatestCompletedByJobIdsAsync(dbContext, Enumerable.Empty<int>()).Result;

            Assert.That(result, Is.Empty);
            dbContext.DidNotReceive().QueryAsync<JobLogEntity>(Arg.Any<string>(), Arg.Any<object>());
        }

        [Test]
        public void GetLatestCompletedByJobIdsAsync_Integration_ReturnsLatestCompletedPerJob()
        {
            using (DbIntegrationTestHelper dbIntegrationTestHelper = new DbIntegrationTestHelper())
            {
                dbIntegrationTestHelper.CreateDatabase();

                using (IDbContext dbContext = dbIntegrationTestHelper.DbContextFactory.GetDefaultDbContext())
                {
                    HostEntity hostEntity = dbIntegrationTestHelper.CreateHostEntity(dbContext);

                    JobEntity job1 = dbIntegrationTestHelper.CreateJobEntity(dbContext, hostEntity.Id);
                    JobEntity job2 = dbIntegrationTestHelper.CreateJobEntity(dbContext, hostEntity.Id);
                    JobEntity jobOnlyInProgress = dbIntegrationTestHelper.CreateJobEntity(dbContext, hostEntity.Id);
                    JobEntity jobNotRequested = dbIntegrationTestHelper.CreateJobEntity(dbContext, hostEntity.Id);

                    // logs for the jobs are interleaved, as they would be when jobs run alongside each other
                    dbIntegrationTestHelper.CreateJobLogEntity(dbContext, job1.Id, JobStatus.Success);
                    dbIntegrationTestHelper.CreateJobLogEntity(dbContext, job2.Id, JobStatus.Failed);
                    JobLogEntity job1Latest = dbIntegrationTestHelper.CreateJobLogEntity(dbContext, job1.Id, JobStatus.Failed);
                    JobLogEntity job2Latest = dbIntegrationTestHelper.CreateJobLogEntity(dbContext, job2.Id, JobStatus.Success);
                    // a currently running execution is not the job's last status
                    dbIntegrationTestHelper.CreateJobLogEntity(dbContext, job1.Id, JobStatus.InProgress);
                    dbIntegrationTestHelper.CreateJobLogEntity(dbContext, jobOnlyInProgress.Id, JobStatus.InProgress);
                    dbIntegrationTestHelper.CreateJobLogEntity(dbContext, jobNotRequested.Id, JobStatus.Failed);

                    JobLogRepository jobLogRepo = new JobLogRepository();
                    JobLogEntity[] result = jobLogRepo.GetLatestCompletedByJobIdsAsync(dbContext, new[] { job1.Id, job2.Id, jobOnlyInProgress.Id, job1.Id }).Result.ToArray();

                    Assert.That(result.Length, Is.EqualTo(2));
                    Assert.That(result.Single(x => x.JobId == job1.Id).Id, Is.EqualTo(job1Latest.Id));
                    Assert.That(result.Single(x => x.JobId == job1.Id).Status, Is.EqualTo(JobStatus.Failed));
                    Assert.That(result.Single(x => x.JobId == job2.Id).Id, Is.EqualTo(job2Latest.Id));
                }
            }
        }

        #endregion

        /// <summary>
        /// Creates a job log with a start date in the same format SQLite's DATETIME() writes.
        /// </summary>
        private void CreateJobLogWithStartDate(DbIntegrationTestHelper dbIntegrationTestHelper, IDbContext dbContext, int jobId, string status, DateTime startDate)
        {
            JobLogEntity jobLog = dbIntegrationTestHelper.CreateJobLogEntity(dbContext, jobId, status);
            const string sql = @"UPDATE JobLog SET StartDate = @StartDate WHERE Id = @Id";
            dbContext.ExecuteNonQueryAsync(sql, new { StartDate = startDate.ToString("yyyy-MM-dd HH:mm:ss"), jobLog.Id }).GetAwaiter().GetResult();
        }

        private List<JobLogEntity> CreateJobLogs(DbIntegrationTestHelper dbIntegrationTestHelper, IDbContext dbContext, int jobId, int count)
        {
            List<JobLogEntity> jobLogs = new List<JobLogEntity>();
            for (int i=0; i< count; i++)
            {
                JobLogEntity jobLogEntity = dbIntegrationTestHelper.CreateJobLogEntity(dbContext, jobId);
                jobLogs.Add(jobLogEntity);
            }
            return jobLogs;
        }

        

    }
}
