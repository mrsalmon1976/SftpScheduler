using SftpScheduler.BLL.Data;

namespace SftpScheduler.BLL.Commands.Job
{
    public interface IDeleteJobFileLogsCommand
    {
        /// <summary>
        /// Deletes all file transfer logs with a StartDate earlier than the supplied date, returning the number of rows deleted.
        /// </summary>
        Task<int> ExecuteAsync(IDbContext dbContext, DateTime olderThan, CancellationToken cancellationToken = default);
    }

    public class DeleteJobFileLogsCommand : IDeleteJobFileLogsCommand
    {
        /// <summary>
        /// The number of rows deleted per statement.  Deleting in batches keeps each statement well within the command timeout,
        /// and releases the database write lock between batches so running transfer jobs can continue to log files.
        /// </summary>
        public const int DefaultBatchSize = 5000;

        public int BatchSize { get; set; } = DefaultBatchSize;

        public virtual async Task<int> ExecuteAsync(IDbContext dbContext, DateTime olderThan, CancellationToken cancellationToken = default)
        {
            if (this.BatchSize < 1)
            {
                throw new InvalidOperationException("Batch size must be at least 1");
            }

            // SQLite does not support DELETE ... LIMIT by default, so the batch is selected via a sub-query, which uses
            // IX_JobFileLog_StartDate.  The date is passed as a DateTime parameter so the provider formats it exactly as it
            // does when JobFileLog rows are written, keeping the text comparison valid.
            const string sql = @"DELETE FROM JobFileLog
                WHERE Id IN (
                    SELECT Id FROM JobFileLog WHERE StartDate < @OlderThan LIMIT @BatchSize
                )";

            int totalDeleted = 0;
            int deleted;
            do
            {
                cancellationToken.ThrowIfCancellationRequested();
                deleted = await dbContext.ExecuteNonQueryAsync(sql, new { OlderThan = olderThan, BatchSize = this.BatchSize });
                totalDeleted += deleted;
            }
            while (deleted > 0);

            return totalDeleted;
        }
    }
}
