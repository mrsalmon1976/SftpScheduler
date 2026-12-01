using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Models;
using SftpScheduler.Test.Common;
using SftpSchedulerService.Mapping;
using SftpSchedulerService.Models.Job;

namespace SftpSchedulerService.Tests.Models.Job
{
    [TestFixture]
    public class FailingJobViewModelTests
    {
        #region FromJobEntity Tests

        [Test]
        public void FromJobEntity_NullJobEntity_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => FailingJobViewModel.FromJobEntity(null!, new JobLogEntity()));
        }

        [Test]
        public void FromJobEntity_MatchesStandardJobViewModelMapping()
        {
            // guards against a property being added to the job mapping but not carried through to the report model
            JobEntity jobEntity = new SubstituteBuilder<JobEntity>().WithRandomProperties().Build();

            JobViewModel expected = jobEntity.ToViewModel();
            FailingJobViewModel result = FailingJobViewModel.FromJobEntity(jobEntity, null);

            foreach (var property in typeof(JobViewModel).GetProperties().Where(p => p.CanRead && p.Name != nameof(JobViewModel.IsFailing)))
            {
                Assert.That(property.GetValue(result), Is.EqualTo(property.GetValue(expected)), $"Property {property.Name} was not mapped");
            }
        }

        [Test]
        public void FromJobEntity_SetsIsFailing()
        {
            JobEntity jobEntity = new SubstituteBuilder<JobEntity>().WithRandomProperties().Build();

            FailingJobViewModel result = FailingJobViewModel.FromJobEntity(jobEntity, null);

            Assert.That(result.IsFailing, Is.True);
        }

        [Test]
        public void FromJobEntity_WithLastJobLog_SetsLastRunDetailsUsingStartDate()
        {
            JobEntity jobEntity = new SubstituteBuilder<JobEntity>().WithRandomProperties().Build();
            DateTime startDate = new DateTime(2025, 6, 15, 8, 30, 15);
            JobLogEntity lastJobLog = new JobLogEntity
            {
                Id = 999,
                JobId = jobEntity.Id,
                StartDate = startDate,
                EndDate = startDate.AddHours(-2),
                Status = JobStatus.Failed,
                ErrorMessage = "Connection refused",
            };

            FailingJobViewModel result = FailingJobViewModel.FromJobEntity(jobEntity, lastJobLog);

            Assert.That(result.Id, Is.EqualTo(jobEntity.Id));
            Assert.That(result.LastRunDate, Is.EqualTo(startDate));
            Assert.That(result.LastErrorMessage, Is.EqualTo("Connection refused"));
        }

        [Test]
        public void FromJobEntity_WithoutLastJobLog_LeavesLastRunDetailsNull()
        {
            JobEntity jobEntity = new SubstituteBuilder<JobEntity>().WithRandomProperties().Build();

            FailingJobViewModel result = FailingJobViewModel.FromJobEntity(jobEntity, null);

            Assert.That(result.LastRunDate, Is.Null);
            Assert.That(result.LastErrorMessage, Is.Null);
        }

        #endregion
    }
}
