using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SftpScheduler.BLL.Repositories
{
    public class JobFileLogRepository
    {
        public virtual async Task<IEnumerable<JobFileLogEntity>> GetAllByJobAsync(IDbContext dbContext, int jobId, int maxLogId, int maxRowCount)
        {
            const string sql = @"SELECT * from JobFileLog WHERE JobId = @JobId AND Id <= @MaxLogId ORDER BY Id DESC LIMIT @Limit";
            return await dbContext.QueryAsync<JobFileLogEntity>(sql, new { JobId = jobId, MaxLogId = maxLogId, Limit = maxRowCount});
        }

        /// <summary>
        /// Returns the most recently logged file entry (highest Id) for each of the supplied jobs. Jobs that have never transferred a
        /// file are not included. Id is used rather than StartDate because rows are logged as each file completes, and StartDate is
        /// server local time which can go backwards (e.g. at the end of daylight saving).
        /// </summary>
        public virtual async Task<IEnumerable<JobFileLogEntity>> GetLatestByJobIdsAsync(IDbContext dbContext, IEnumerable<int> jobIds)
        {
            int[] ids = jobIds.Distinct().ToArray();
            if (ids.Length == 0)
            {
                return Enumerable.Empty<JobFileLogEntity>();
            }

            // a correlated MAX(Id) per job lets SQLite seek straight to each job's newest row using IX_JobFileLog_JobId
            // (which implicitly includes the rowid), rather than reading every log row for the jobs
            const string sql = @"SELECT jfl.Id, jfl.JobId, jfl.FileName, jfl.FileLength, jfl.StartDate, jfl.EndDate
                FROM JobFileLog jfl
                WHERE jfl.Id IN (
                    SELECT (SELECT MAX(x.Id) FROM JobFileLog x WHERE x.JobId = j.Id)
                    FROM Job j
                    WHERE j.Id IN @JobIds
                )";
            return await dbContext.QueryAsync<JobFileLogEntity>(sql, new { JobIds = ids });
        }

        /// <summary>
        /// Returns the number of files logged for each job with a StartDate within the supplied (inclusive) range. Jobs with no
        /// files in the range are not included.
        /// </summary>
        public virtual async Task<IEnumerable<JobFileCountEntity>> GetFileCountsByJobBetweenAsync(IDbContext dbContext, DateTime startDate, DateTime endDate)
        {
            const string sql = @"SELECT JobId, COUNT(*) AS FileCount
                FROM JobFileLog
                WHERE StartDate >= @StartDate
                AND StartDate <= @EndDate
                GROUP BY JobId";
            // pass the dates as DateTime parameters so the provider formats them exactly as it does when JobFileLog rows are
            // written (full precision text), so comparisons at the range boundaries are correct
            return await dbContext.QueryAsync<JobFileCountEntity>(sql, new { StartDate = startDate, EndDate = endDate });
        }


    }
}
