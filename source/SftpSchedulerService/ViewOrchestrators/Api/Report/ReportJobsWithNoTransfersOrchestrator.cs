using Microsoft.AspNetCore.Mvc;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Repositories;
using SftpSchedulerService.Models.Job;

namespace SftpSchedulerService.ViewOrchestrators.Api.Report
{
    public interface IReportJobsWithNoTransfersOrchestrator : IViewOrchestrator
    {
        Task<IActionResult> Execute(DateTime startDate, DateTime endDate);
    }

    public class ReportJobsWithNoTransfersOrchestrator : IReportJobsWithNoTransfersOrchestrator
    {
        private readonly IDbContextFactory _dbContextFactory;
        private readonly JobRepository _jobRepository;
        private readonly JobFileLogRepository _jobFileLogRepository;

        public ReportJobsWithNoTransfersOrchestrator(IDbContextFactory dbContextFactory, JobRepository jobRepository, JobFileLogRepository jobFileLogRepository)
        {
            _dbContextFactory = dbContextFactory;
            _jobRepository = jobRepository;
            _jobFileLogRepository = jobFileLogRepository;
        }

        public async Task<IActionResult> Execute(DateTime startDate, DateTime endDate)
        {
            using (IDbContext dbContext = _dbContextFactory.GetDefaultDbContext())
            {
                // transfer dates are recorded in server local time, so the range is not converted to UTC; the range is
                // inclusive of whole days so transfers made on the end date are included
                DateTime rangeStart = startDate.Date;
                DateTime rangeEnd = endDate.Date.AddDays(1).AddTicks(-1);
                var jobEntities = (await _jobRepository.GetAllWithoutTransfersBetweenAsync(dbContext, rangeStart, rangeEnd)).ToArray();
                var latestFileLogs = (await _jobFileLogRepository.GetLatestByJobIdsAsync(dbContext, jobEntities.Select(x => x.Id)))
                    .ToDictionary(x => x.JobId);

                var result = jobEntities.Select(x => JobWithNoTransfersViewModel.FromJobEntity(x, latestFileLogs.GetValueOrDefault(x.Id))).ToArray();
                return new OkObjectResult(result);
            }
        }
    }
}
