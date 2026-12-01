using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SftpSchedulerService.ViewOrchestrators.Api.Report;

namespace SftpSchedulerService.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ReportsController : ControllerBase
    {
        private readonly IReportJobsWithNoTransfersOrchestrator _reportJobsWithNoTransferOrchestrator;
        private readonly IReportFailingJobsOrchestrator _reportFailingJobsOrchestrator;
        private readonly IReportFileCountsOrchestrator _reportFileCountsOrchestrator;

        public ReportsController(IReportJobsWithNoTransfersOrchestrator reportJobsWithNoTransferOrchestrator
            , IReportFailingJobsOrchestrator reportFailingJobsOrchestrator
            , IReportFileCountsOrchestrator reportFileCountsOrchestrator
            )
        {
            _reportJobsWithNoTransferOrchestrator = reportJobsWithNoTransferOrchestrator;
            _reportFailingJobsOrchestrator = reportFailingJobsOrchestrator;
            _reportFileCountsOrchestrator = reportFileCountsOrchestrator;
        }

        //// GET: api/reports/filecounts
        [HttpGet()]
        [Route("filecounts")]
        public async Task<IActionResult> GetFileCounts([FromQuery]DateTime startDate, [FromQuery]DateTime endDate)
        {
            return await _reportFileCountsOrchestrator.Execute(startDate, endDate);
        }

        //// GET: api/reports/failingjobs
        [HttpGet()]
        [Route("failingjobs")]
        public async Task<IActionResult> GetFailingJobs()
        {
            return await _reportFailingJobsOrchestrator.Execute();
        }

        //// GET: api/reports/notransfers
        [HttpGet()]
        [Route("notransfers")]
        public async Task<IActionResult> Get([FromQuery]DateTime startDate, [FromQuery]DateTime endDate)
        {
            return await _reportJobsWithNoTransferOrchestrator.Execute(startDate, endDate);
        }

    }
}
