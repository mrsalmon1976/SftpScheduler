using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Models;
using SftpScheduler.BLL.Repositories;
using SftpSchedulerService.Models.Job;
using SftpSchedulerService.ViewOrchestrators.Api.Report;

#pragma warning disable CS8600 // Converting null literal or possible null value to non-nullable type.
#pragma warning disable CS8602 // Dereference of a possibly null reference.
#pragma warning disable CS8604 // Possible null reference argument.

namespace SftpSchedulerService.Tests.ViewOrchestrators.Api.Report
{
    [TestFixture]
    public class ReportFailingJobsOrchestratorTests
    {
        [Test]
        public void Execute_NoFailingJobs_ReturnsEmptyResult()
        {
            IDbContextFactory dbContextFactory = Substitute.For<IDbContextFactory>();
            JobRepository jobRepo = Substitute.For<JobRepository>();
            JobLogRepository jobLogRepo = Substitute.For<JobLogRepository>();
            jobRepo.GetAllFailingAsync(Arg.Any<IDbContext>()).Returns(Enumerable.Empty<JobEntity>());
            jobLogRepo.GetLatestCompletedByJobIdsAsync(Arg.Any<IDbContext>(), Arg.Any<IEnumerable<int>>()).Returns(Enumerable.Empty<JobLogEntity>());

            IReportFailingJobsOrchestrator orchestrator = new ReportFailingJobsOrchestrator(dbContextFactory, jobRepo, jobLogRepo);
            var result = orchestrator.Execute().Result as OkObjectResult;

            Assert.That(result, Is.Not.Null);
            Assert.That((IEnumerable<FailingJobViewModel>)result.Value, Is.Empty);
        }

        [Test]
        public void Execute_FailingJobs_PopulatesLastRunDetails()
        {
            IDbContextFactory dbContextFactory = Substitute.For<IDbContextFactory>();
            JobRepository jobRepo = Substitute.For<JobRepository>();
            JobLogRepository jobLogRepo = Substitute.For<JobLogRepository>();

            JobEntity jobWithLog = new JobEntity { Id = 10, Name = "With log" };
            JobEntity jobWithoutLog = new JobEntity { Id = 20, Name = "Without log" };
            jobRepo.GetAllFailingAsync(Arg.Any<IDbContext>()).Returns(new[] { jobWithLog, jobWithoutLog });

            DateTime lastRunDate = new DateTime(2025, 6, 15, 8, 30, 0);
            JobLogEntity jobLog = new JobLogEntity { Id = 99, JobId = jobWithLog.Id, StartDate = lastRunDate, Status = JobStatus.Failed, ErrorMessage = "Host unreachable" };
            jobLogRepo.GetLatestCompletedByJobIdsAsync(Arg.Any<IDbContext>(), Arg.Any<IEnumerable<int>>()).Returns(new[] { jobLog });

            IReportFailingJobsOrchestrator orchestrator = new ReportFailingJobsOrchestrator(dbContextFactory, jobRepo, jobLogRepo);
            var result = orchestrator.Execute().Result as OkObjectResult;

            FailingJobViewModel[] viewModels = ((IEnumerable<FailingJobViewModel>)result.Value).ToArray();
            Assert.That(viewModels.Length, Is.EqualTo(2));

            FailingJobViewModel withLog = viewModels.Single(x => x.Id == jobWithLog.Id);
            Assert.That(withLog.Name, Is.EqualTo(jobWithLog.Name));
            Assert.That(withLog.IsFailing, Is.True);
            Assert.That(withLog.LastRunDate, Is.EqualTo(lastRunDate));
            Assert.That(withLog.LastErrorMessage, Is.EqualTo("Host unreachable"));

            FailingJobViewModel withoutLog = viewModels.Single(x => x.Id == jobWithoutLog.Id);
            Assert.That(withoutLog.LastRunDate, Is.Null);
            Assert.That(withoutLog.LastErrorMessage, Is.Null);

            jobLogRepo.Received(1).GetLatestCompletedByJobIdsAsync(Arg.Any<IDbContext>(), Arg.Is<IEnumerable<int>>(ids => ids.OrderBy(x => x).SequenceEqual(new[] { 10, 20 })));
        }
    }
}
