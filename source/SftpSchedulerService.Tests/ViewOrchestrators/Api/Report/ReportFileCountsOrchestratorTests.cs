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
    public class ReportFileCountsOrchestratorTests
    {
        [Test]
        public void Execute_RangeIsInclusiveOfWholeDays()
        {
            IDbContextFactory dbContextFactory = Substitute.For<IDbContextFactory>();
            JobRepository jobRepo = Substitute.For<JobRepository>();
            jobRepo.GetAllAsync(Arg.Any<IDbContext>()).Returns(Enumerable.Empty<JobEntity>());
            JobFileLogRepository jobFileLogRepo = Substitute.For<JobFileLogRepository>();
            jobFileLogRepo.GetFileCountsByJobBetweenAsync(Arg.Any<IDbContext>(), Arg.Any<DateTime>(), Arg.Any<DateTime>()).Returns(Enumerable.Empty<JobFileCountEntity>());

            DateTime startDate = new DateTime(2025, 1, 1, 14, 30, 0);
            DateTime endDate = new DateTime(2025, 3, 31, 9, 15, 0);

            IReportFileCountsOrchestrator orchestrator = new ReportFileCountsOrchestrator(dbContextFactory, jobRepo, jobFileLogRepo);
            var result = orchestrator.Execute(startDate, endDate).Result as OkObjectResult;

            Assert.That(result, Is.Not.Null);
            jobFileLogRepo.Received(1).GetFileCountsByJobBetweenAsync(Arg.Any<IDbContext>(), new DateTime(2025, 1, 1), new DateTime(2025, 4, 1).AddTicks(-1));
        }

        [Test]
        public void Execute_ReturnsAllJobsWithCounts_OrderedByCountThenName()
        {
            IDbContextFactory dbContextFactory = Substitute.For<IDbContextFactory>();
            JobRepository jobRepo = Substitute.For<JobRepository>();
            JobFileLogRepository jobFileLogRepo = Substitute.For<JobFileLogRepository>();

            JobEntity jobFew = new JobEntity { Id = 1, Name = "Few" };
            JobEntity jobNone = new JobEntity { Id = 2, Name = "None" };
            JobEntity jobMany = new JobEntity { Id = 3, Name = "Many" };
            JobEntity jobAlsoFew = new JobEntity { Id = 4, Name = "Also few" };
            jobRepo.GetAllAsync(Arg.Any<IDbContext>()).Returns(new[] { jobFew, jobNone, jobMany, jobAlsoFew });

            jobFileLogRepo.GetFileCountsByJobBetweenAsync(Arg.Any<IDbContext>(), Arg.Any<DateTime>(), Arg.Any<DateTime>()).Returns(new[]
            {
                new JobFileCountEntity { JobId = jobFew.Id, FileCount = 5 },
                new JobFileCountEntity { JobId = jobMany.Id, FileCount = 50 },
                new JobFileCountEntity { JobId = jobAlsoFew.Id, FileCount = 5 },
            });

            IReportFileCountsOrchestrator orchestrator = new ReportFileCountsOrchestrator(dbContextFactory, jobRepo, jobFileLogRepo);
            var result = orchestrator.Execute(DateTime.Today.AddMonths(-3), DateTime.Today).Result as OkObjectResult;

            JobFileCountViewModel[] viewModels = ((IEnumerable<JobFileCountViewModel>)result.Value).ToArray();

            Assert.That(viewModels.Select(x => x.Name), Is.EqualTo(new[] { "Many", "Also few", "Few", "None" }));
            Assert.That(viewModels.Select(x => x.FileCount), Is.EqualTo(new[] { 50, 5, 5, 0 }));
        }
    }
}
