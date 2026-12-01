using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Models;
using SftpScheduler.BLL.Repositories;
using SftpScheduler.Test.Common;
using SftpSchedulerService.Models.Job;
using SftpSchedulerService.ViewOrchestrators.Api.Report;

#pragma warning disable CS8604 // Possible null reference argument.
#pragma warning disable CS8600 // Converting null literal or possible null value to non-nullable type.
#pragma warning disable CS8602 // Dereference of a possibly null reference.

namespace SftpSchedulerService.Tests.ViewOrchestrators.Api.Report
{
    [TestFixture]
    public class ReportJobsWithNoTransfersOrchestratorTests
    {
        [Test]
        public void Execute_OnFetch_ReturnsOk()
        {
            IDbContextFactory dbContextFactory = Substitute.For<IDbContextFactory>();
            JobRepository jobRepo = Substitute.For<JobRepository>();

            JobEntity[] jobEntities = { new SubstituteBuilder<JobEntity>().WithRandomProperties().Build() };

            DateTime startDate = DateTime.Now.AddDays(-1);
            DateTime endDate = DateTime.Now;
            jobRepo.GetAllWithoutTransfersBetweenAsync(Arg.Any<IDbContext>(), startDate.Date, endDate.Date.AddDays(1).AddTicks(-1)).Returns(jobEntities);

            JobFileLogRepository jobFileLogRepo = Substitute.For<JobFileLogRepository>();
            jobFileLogRepo.GetLatestByJobIdsAsync(Arg.Any<IDbContext>(), Arg.Any<IEnumerable<int>>()).Returns(Enumerable.Empty<JobFileLogEntity>());

            IReportJobsWithNoTransfersOrchestrator orchestrator = new ReportJobsWithNoTransfersOrchestrator(dbContextFactory, jobRepo, jobFileLogRepo);
            var result = orchestrator.Execute(startDate, endDate).Result as OkObjectResult;

            Assert.That(result, Is.Not.Null);
            Assert.That(result.Value, Is.Not.Null);

            IEnumerable<JobViewModel> jobViewModelResult = (IEnumerable<JobViewModel>)result.Value;

            Assert.IsNotNull(jobViewModelResult);
            Assert.That(jobViewModelResult.Count, Is.EqualTo(1));
        }

        [Test]
        public void Execute_JobsWithPreviousTransfers_PopulatesLastTransferDetails()
        {
            IDbContextFactory dbContextFactory = Substitute.For<IDbContextFactory>();
            JobRepository jobRepo = Substitute.For<JobRepository>();
            JobFileLogRepository jobFileLogRepo = Substitute.For<JobFileLogRepository>();

            JobEntity jobWithTransfer = new JobEntity { Id = 10, Name = "With transfer" };
            JobEntity jobNeverTransferred = new JobEntity { Id = 20, Name = "Never transferred" };
            jobRepo.GetAllWithoutTransfersBetweenAsync(Arg.Any<IDbContext>(), Arg.Any<DateTime>(), Arg.Any<DateTime>()).Returns(new[] { jobWithTransfer, jobNeverTransferred });

            DateTime lastTransferDate = new DateTime(2025, 6, 15, 8, 30, 0);
            JobFileLogEntity fileLog = new JobFileLogEntity { Id = 99, JobId = jobWithTransfer.Id, FileName = "last-file.csv", StartDate = lastTransferDate };
            jobFileLogRepo.GetLatestByJobIdsAsync(Arg.Any<IDbContext>(), Arg.Any<IEnumerable<int>>()).Returns(new[] { fileLog });

            IReportJobsWithNoTransfersOrchestrator orchestrator = new ReportJobsWithNoTransfersOrchestrator(dbContextFactory, jobRepo, jobFileLogRepo);
            var result = orchestrator.Execute(DateTime.Now.AddDays(-1), DateTime.Now).Result as OkObjectResult;

            JobWithNoTransfersViewModel[] viewModels = ((IEnumerable<JobWithNoTransfersViewModel>)result.Value).ToArray();

            JobWithNoTransfersViewModel withTransfer = viewModels.Single(x => x.Id == jobWithTransfer.Id);
            Assert.That(withTransfer.Name, Is.EqualTo(jobWithTransfer.Name));
            Assert.That(withTransfer.LastFileName, Is.EqualTo("last-file.csv"));
            Assert.That(withTransfer.LastTransferDate, Is.EqualTo(lastTransferDate));

            JobWithNoTransfersViewModel neverTransferred = viewModels.Single(x => x.Id == jobNeverTransferred.Id);
            Assert.That(neverTransferred.LastFileName, Is.Null);
            Assert.That(neverTransferred.LastTransferDate, Is.Null);

            jobFileLogRepo.Received(1).GetLatestByJobIdsAsync(Arg.Any<IDbContext>(), Arg.Is<IEnumerable<int>>(ids => ids.OrderBy(x => x).SequenceEqual(new[] { 10, 20 })));
        }


    }
}
