using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SftpScheduler.BLL.Repositories
{
    public class JobLogRepository
    {
        public virtual async Task<IEnumerable<JobLogEntity>> GetAllByJobAsync(IDbContext dbContext, int jobId, int maxLogId, int maxRowCount)
        {
            const string sql = @"SELECT * from JobLog WHERE JobId = @JobId AND Id <= @MaxLogId ORDER BY Id DESC LIMIT @Limit";
            return await dbContext.QueryAsync<JobLogEntity>(sql, new { JobId = jobId, MaxLogId = maxLogId, Limit = maxRowCount});
        }

        /// <summary>
        /// Returns the most recent completed (i.e. not in progress) log for each of the supplied jobs. Jobs without a
        /// completed log are not included in the result.
        /// </summary>
        public virtual async Task<IEnumerable<JobLogEntity>> GetLatestCompletedByJobIdsAsync(IDbContext dbContext, IEnumerable<int> jobIds)
        {
            int[] ids = jobIds.Distinct().ToArray();
            if (ids.Length == 0)
            {
                return Enumerable.Empty<JobLogEntity>();
            }

            // a correlated MAX(Id) per job uses IX_JobLog_JobId rather than reading every log row for the jobs; this
            // matches how JobRepository.GetAllFailingAsync determines a job's last status
            const string sql = @"SELECT jl.*
                FROM JobLog jl
                WHERE jl.Id IN (
                    SELECT (SELECT MAX(x.Id) FROM JobLog x WHERE x.JobId = j.Id AND x.Status <> @StatusInProgress)
                    FROM Job j
                    WHERE j.Id IN @JobIds
                )";
            return await dbContext.QueryAsync<JobLogEntity>(sql, new { JobIds = ids, StatusInProgress = JobStatus.InProgress });
        }

    }
}
