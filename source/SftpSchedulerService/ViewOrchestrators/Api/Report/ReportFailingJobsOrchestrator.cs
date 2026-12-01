using Microsoft.AspNetCore.Mvc;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Repositories;
using SftpSchedulerService.Models.Job;

namespace SftpSchedulerService.ViewOrchestrators.Api.Report
{
    public interface IReportFailingJobsOrchestrator : IViewOrchestrator
    {
        Task<IActionResult> Execute();
    }

    public class ReportFailingJobsOrchestrator : IReportFailingJobsOrchestrator
    {
        private readonly IDbContextFactory _dbContextFactory;
        private readonly JobRepository _jobRepository;
        private readonly JobLogRepository _jobLogRepository;

        public ReportFailingJobsOrchestrator(IDbContextFactory dbContextFactory, JobRepository jobRepository, JobLogRepository jobLogRepository)
        {
            _dbContextFactory = dbContextFactory;
            _jobRepository = jobRepository;
            _jobLogRepository = jobLogRepository;
        }

        public async Task<IActionResult> Execute()
        {
            using (IDbContext dbContext = _dbContextFactory.GetDefaultDbContext())
            {
                var jobEntities = (await _jobRepository.GetAllFailingAsync(dbContext)).ToArray();
                var latestJobLogs = (await _jobLogRepository.GetLatestCompletedByJobIdsAsync(dbContext, jobEntities.Select(x => x.Id)))
                    .ToDictionary(x => x.JobId);

                var result = jobEntities.Select(x => FailingJobViewModel.FromJobEntity(x, latestJobLogs.GetValueOrDefault(x.Id))).ToArray();
                return new OkObjectResult(result);
            }
        }
    }
}
