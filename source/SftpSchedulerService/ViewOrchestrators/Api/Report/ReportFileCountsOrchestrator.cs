using Microsoft.AspNetCore.Mvc;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Repositories;
using SftpSchedulerService.Models.Job;

namespace SftpSchedulerService.ViewOrchestrators.Api.Report
{
    public interface IReportFileCountsOrchestrator : IViewOrchestrator
    {
        Task<IActionResult> Execute(DateTime startDate, DateTime endDate);
    }

    public class ReportFileCountsOrchestrator : IReportFileCountsOrchestrator
    {
        private readonly IDbContextFactory _dbContextFactory;
        private readonly JobRepository _jobRepository;
        private readonly JobFileLogRepository _jobFileLogRepository;

        public ReportFileCountsOrchestrator(IDbContextFactory dbContextFactory, JobRepository jobRepository, JobFileLogRepository jobFileLogRepository)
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
                var jobEntities = await _jobRepository.GetAllAsync(dbContext);
                var fileCounts = (await _jobFileLogRepository.GetFileCountsByJobBetweenAsync(dbContext, rangeStart, rangeEnd))
                    .ToDictionary(x => x.JobId, x => x.FileCount);

                // all jobs are returned (including those with no files) so the report gives a complete picture
                var result = jobEntities
                    .Select(x => JobFileCountViewModel.FromJobEntity(x, fileCounts.GetValueOrDefault(x.Id)))
                    .OrderByDescending(x => x.FileCount)
                    .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
                return new OkObjectResult(result);
            }
        }
    }
}
