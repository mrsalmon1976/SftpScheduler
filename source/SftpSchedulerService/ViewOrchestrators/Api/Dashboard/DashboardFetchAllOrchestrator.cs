using Microsoft.AspNetCore.Mvc;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Repositories;
using SftpSchedulerService.Models.Dashboard;

namespace SftpSchedulerService.ViewOrchestrators.Api.Dashboard
{
    public interface IDashboardFetchAllOrchestrator : IViewOrchestrator
    {
        Task<IActionResult> Execute();
    }

    public class DashboardFetchAllOrchestrator : IDashboardFetchAllOrchestrator
    {
        private readonly IDbContextFactory _dbContextFactory;
        private readonly JobRepository _jobRepository;
        private readonly JobLogRepository _jobLogRepository;

        public DashboardFetchAllOrchestrator(IDbContextFactory dbContextFactory, JobRepository jobRepository, JobLogRepository jobLogRepository)
        {
            _dbContextFactory = dbContextFactory;
            _jobRepository = jobRepository;
            _jobLogRepository = jobLogRepository;
        }

        public async Task<IActionResult> Execute()
        {
            using (IDbContext dbContext = _dbContextFactory.GetDefaultDbContext())
            {
                var totalJobCountTask = _jobRepository.GetAllCountAsync(dbContext);
                var failingJobsTask = _jobRepository.GetAllFailingActiveAsync(dbContext);
                // JobLog dates are stored in UTC
                var jobLogCountsTask = _jobLogRepository.GetCountsSinceAsync(dbContext, DateTime.UtcNow.AddHours(-24));

                await Task.WhenAll(totalJobCountTask, failingJobsTask, jobLogCountsTask);

                DashboardViewModel result = new DashboardViewModel();
                var jobLogCounts = await jobLogCountsTask;
                result.JobTotalCount = await totalJobCountTask;
                result.JobFailingCount = (await failingJobsTask).Count();
                result.JobLogTotalCount24Hours = jobLogCounts.TotalCount;
                result.JobLogFailedCount24Hours = jobLogCounts.FailedCount;

                return new OkObjectResult(result);
            }
        }
    }
}
