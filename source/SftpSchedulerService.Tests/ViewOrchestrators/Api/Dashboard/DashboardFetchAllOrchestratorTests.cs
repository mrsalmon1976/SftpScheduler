using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Models;
using SftpScheduler.BLL.Repositories;
using SftpScheduler.Test.Common;
using SftpSchedulerService.Models.Dashboard;
using SftpSchedulerService.ViewOrchestrators.Api.Dashboard;

#pragma warning disable CS8604 // Possible null reference argument.

namespace SftpSchedulerService.Tests.ViewOrchestrators.Api.Dashboard
{
    [TestFixture]
    public class DashboardFetchAllOrchestratorTests
    {

        [Test]
        public void Execute_LoadsStatus_ReturnsPopulatedModel()
        {
            // setup
            IDbContextFactory dbContextFactory = Substitute.For<IDbContextFactory>();
            IDbContext dbContext = Substitute.For<IDbContext>();
            dbContextFactory.GetDefaultDbContext().Returns(dbContext);
            JobRepository jobRepo = Substitute.For<JobRepository>();
            JobLogRepository jobLogRepo = Substitute.For<JobLogRepository>();

            int totalCount = Faker.RandomNumber.Next(10, 30);
            int failedCount = Faker.RandomNumber.Next(1, 10);
            IEnumerable<JobEntity> failedJobs = CreateJobEntities(failedCount);

            jobRepo.GetAllCountAsync(dbContext).Returns(totalCount);
            jobRepo.GetAllFailingActiveAsync(dbContext).Returns(failedJobs);
            JobLogCountsEntity jobLogCounts = new JobLogCountsEntity { TotalCount = Faker.RandomNumber.Next(50, 100), FailedCount = Faker.RandomNumber.Next(1, 50) };
            jobLogRepo.GetCountsSinceAsync(dbContext, Arg.Any<DateTime>()).Returns(jobLogCounts);

            // execute
            IDashboardFetchAllOrchestrator orchestrator = CreateOrchestrator(dbContextFactory, jobRepo, jobLogRepo);
            var result = orchestrator.Execute().Result as OkObjectResult;

            Assert.That(result, Is.Not.Null);

            DashboardViewModel viewModelResult = (result.Value as DashboardViewModel)!;

            Assert.That(viewModelResult, Is.Not.Null);
            Assert.That(viewModelResult.JobFailingCount, Is.EqualTo(failedCount));
            Assert.That(viewModelResult.JobTotalCount, Is.EqualTo(totalCount));
            Assert.That(viewModelResult.JobLogTotalCount24Hours, Is.EqualTo(jobLogCounts.TotalCount));
            Assert.That(viewModelResult.JobLogFailedCount24Hours, Is.EqualTo(jobLogCounts.FailedCount));
            jobLogRepo.Received(1).GetCountsSinceAsync(dbContext, Arg.Is<DateTime>(x => x > DateTime.UtcNow.AddHours(-24).AddMinutes(-1) && x < DateTime.UtcNow.AddHours(-23)));
        }

        private IEnumerable<JobEntity> CreateJobEntities(int count)
        {
            List<JobEntity> jobs = new List<JobEntity>();
            for (int i=0; i< count; i++)
            {
                int hostId = Faker.RandomNumber.Next();
                JobEntity jobEntity = new SubstituteBuilder<JobEntity>()
                    .WithRandomProperties()
                    .WithProperty(x => x.HostId, hostId).Build();
                jobs.Add(jobEntity);
            }
            return jobs;
        }

        private IDashboardFetchAllOrchestrator CreateOrchestrator(IDbContextFactory dbContextFactory, JobRepository jobRepo, JobLogRepository jobLogRepo)
        {
            return new DashboardFetchAllOrchestrator(dbContextFactory, jobRepo, jobLogRepo);
        }

    }
}
