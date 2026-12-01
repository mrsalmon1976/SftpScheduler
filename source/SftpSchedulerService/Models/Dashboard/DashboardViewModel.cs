namespace SftpSchedulerService.Models.Dashboard
{
    public class DashboardViewModel
    {
        public int JobFailingCount { get; set; }

        public int JobTotalCount { get; set; }

        public int JobLogTotalCount24Hours { get; set; }

        public int JobLogFailedCount24Hours { get; set; }
    }
}
