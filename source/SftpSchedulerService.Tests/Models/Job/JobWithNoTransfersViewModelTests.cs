using SftpScheduler.BLL.Models;
using SftpScheduler.Test.Common;
using SftpSchedulerService.Mapping;
using SftpSchedulerService.Models.Job;

namespace SftpSchedulerService.Tests.Models.Job
{
    [TestFixture]
    public class JobWithNoTransfersViewModelTests
    {
        #region FromJobEntity Tests

        [Test]
        public void FromJobEntity_NullJobEntity_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => JobWithNoTransfersViewModel.FromJobEntity(null!, new JobFileLogEntity()));
        }

        [Test]
        public void FromJobEntity_MapsAllJobProperties()
        {
            JobEntity jobEntity = new SubstituteBuilder<JobEntity>().WithRandomProperties().Build();

            JobWithNoTransfersViewModel result = JobWithNoTransfersViewModel.FromJobEntity(jobEntity, null);

            Assert.That(result.Id, Is.EqualTo(jobEntity.Id));
            Assert.That(result.Name, Is.EqualTo(jobEntity.Name));
            Assert.That(result.HostId, Is.EqualTo(jobEntity.HostId));
            Assert.That(result.Type, Is.EqualTo(jobEntity.Type));
            Assert.That(result.Schedule, Is.EqualTo(jobEntity.Schedule));
            Assert.That(result.ScheduleInWords, Is.EqualTo(jobEntity.ScheduleInWords));
            Assert.That(result.LocalPath, Is.EqualTo(jobEntity.LocalPath));
            Assert.That(result.RemotePath, Is.EqualTo(jobEntity.RemotePath));
            Assert.That(result.DeleteAfterDownload, Is.EqualTo(jobEntity.DeleteAfterDownload));
            Assert.That(result.RemoteArchivePath, Is.EqualTo(jobEntity.RemoteArchivePath));
            Assert.That(result.LocalArchivePath, Is.EqualTo(jobEntity.LocalArchivePath));
            Assert.That(result.LocalPrefix, Is.EqualTo(jobEntity.LocalPrefix));
            Assert.That(result.LocalCopyPaths, Is.EqualTo(jobEntity.LocalCopyPaths));
            Assert.That(result.IsEnabled, Is.EqualTo(jobEntity.IsEnabled));
            Assert.That(result.RestartOnFailure, Is.EqualTo(jobEntity.RestartOnFailure));
            Assert.That(result.CompressionMode, Is.EqualTo(jobEntity.CompressionMode));
            Assert.That(result.FileMask, Is.EqualTo(jobEntity.FileMask));
            Assert.That(result.PreserveTimestamp, Is.EqualTo(jobEntity.PreserveTimestamp));
            Assert.That(result.TransferMode, Is.EqualTo(jobEntity.TransferMode));
        }

        [Test]
        public void FromJobEntity_MatchesStandardJobViewModelMapping()
        {
            // guards against a property being added to the job mapping but not carried through to the report model
            JobEntity jobEntity = new SubstituteBuilder<JobEntity>().WithRandomProperties().Build();

            JobViewModel expected = jobEntity.ToViewModel();
            JobWithNoTransfersViewModel result = JobWithNoTransfersViewModel.FromJobEntity(jobEntity, null);

            foreach (var property in typeof(JobViewModel).GetProperties().Where(p => p.CanRead))
            {
                Assert.That(property.GetValue(result), Is.EqualTo(property.GetValue(expected)), $"Property {property.Name} was not mapped");
            }
        }

        [Test]
        public void FromJobEntity_PositiveId_GeneratesHashId()
        {
            JobEntity jobEntity = new SubstituteBuilder<JobEntity>().WithRandomProperties().WithProperty(x => x.Id, 123).Build();

            JobWithNoTransfersViewModel result = JobWithNoTransfersViewModel.FromJobEntity(jobEntity, null);

            Assert.That(result.HashId, Is.Not.Empty);
            Assert.That(result.HashId, Is.EqualTo(jobEntity.ToViewModel().HashId));
        }

        [Test]
        public void FromJobEntity_WithLastFileLog_SetsLastTransferDetails()
        {
            JobEntity jobEntity = new SubstituteBuilder<JobEntity>().WithRandomProperties().Build();
            JobFileLogEntity lastFileLog = new JobFileLogEntity
            {
                Id = 55,
                JobId = jobEntity.Id,
                FileName = "invoice_20250615.csv",
                FileLength = 2048,
                StartDate = new DateTime(2025, 6, 15, 8, 30, 15),
                EndDate = new DateTime(2025, 6, 15, 8, 30, 45),
            };

            JobWithNoTransfersViewModel result = JobWithNoTransfersViewModel.FromJobEntity(jobEntity, lastFileLog);

            Assert.That(result.LastFileName, Is.EqualTo("invoice_20250615.csv"));
            Assert.That(result.LastTransferDate, Is.EqualTo(new DateTime(2025, 6, 15, 8, 30, 15)));
        }

        [Test]
        public void FromJobEntity_WithLastFileLog_UsesStartDateNotEndDate()
        {
            JobEntity jobEntity = new SubstituteBuilder<JobEntity>().WithRandomProperties().Build();
            DateTime startDate = new DateTime(2025, 1, 1, 23, 59, 50);
            JobFileLogEntity lastFileLog = new JobFileLogEntity { JobId = jobEntity.Id, FileName = "file.txt", StartDate = startDate, EndDate = startDate.AddMinutes(5) };

            JobWithNoTransfersViewModel result = JobWithNoTransfersViewModel.FromJobEntity(jobEntity, lastFileLog);

            Assert.That(result.LastTransferDate, Is.EqualTo(startDate));
        }

        [Test]
        public void FromJobEntity_WithLastFileLogWithoutEndDate_SetsLastTransferDate()
        {
            JobEntity jobEntity = new SubstituteBuilder<JobEntity>().WithRandomProperties().Build();
            DateTime startDate = new DateTime(2025, 3, 10, 12, 0, 0);
            JobFileLogEntity lastFileLog = new JobFileLogEntity { JobId = jobEntity.Id, FileName = "file.txt", StartDate = startDate, EndDate = null };

            JobWithNoTransfersViewModel result = JobWithNoTransfersViewModel.FromJobEntity(jobEntity, lastFileLog);

            Assert.That(result.LastFileName, Is.EqualTo("file.txt"));
            Assert.That(result.LastTransferDate, Is.EqualTo(startDate));
        }

        [Test]
        public void FromJobEntity_WithLastFileLog_PreservesDateTimeKind()
        {
            JobEntity jobEntity = new SubstituteBuilder<JobEntity>().WithRandomProperties().Build();
            DateTime startDate = new DateTime(2025, 3, 10, 12, 0, 0, DateTimeKind.Local);
            JobFileLogEntity lastFileLog = new JobFileLogEntity { JobId = jobEntity.Id, FileName = "file.txt", StartDate = startDate };

            JobWithNoTransfersViewModel result = JobWithNoTransfersViewModel.FromJobEntity(jobEntity, lastFileLog);

            Assert.That(result.LastTransferDate!.Value.Kind, Is.EqualTo(DateTimeKind.Local));
        }

        [Test]
        public void FromJobEntity_WithLastFileLog_StillMapsJobProperties()
        {
            JobEntity jobEntity = new SubstituteBuilder<JobEntity>().WithRandomProperties().Build();
            JobFileLogEntity lastFileLog = new JobFileLogEntity { Id = 999, JobId = jobEntity.Id, FileName = "file.txt", StartDate = DateTime.Now };

            JobWithNoTransfersViewModel result = JobWithNoTransfersViewModel.FromJobEntity(jobEntity, lastFileLog);

            // the job's own id must be used, not the file log's id
            Assert.That(result.Id, Is.EqualTo(jobEntity.Id));
            Assert.That(result.Name, Is.EqualTo(jobEntity.Name));
            Assert.That(result.IsEnabled, Is.EqualTo(jobEntity.IsEnabled));
        }

        [Test]
        public void FromJobEntity_WithoutLastFileLog_LeavesLastTransferDetailsNull()
        {
            JobEntity jobEntity = new SubstituteBuilder<JobEntity>().WithRandomProperties().Build();

            JobWithNoTransfersViewModel result = JobWithNoTransfersViewModel.FromJobEntity(jobEntity, null);

            Assert.That(result.LastFileName, Is.Null);
            Assert.That(result.LastTransferDate, Is.Null);
        }

        [Test]
        public void FromJobEntity_WithLastFileLogWithEmptyFileName_SetsEmptyFileName()
        {
            JobEntity jobEntity = new SubstituteBuilder<JobEntity>().WithRandomProperties().Build();
            JobFileLogEntity lastFileLog = new JobFileLogEntity { JobId = jobEntity.Id, FileName = String.Empty, StartDate = DateTime.Now };

            JobWithNoTransfersViewModel result = JobWithNoTransfersViewModel.FromJobEntity(jobEntity, lastFileLog);

            Assert.That(result.LastFileName, Is.Empty);
            Assert.That(result.LastTransferDate, Is.Not.Null);
        }

        [TestCase("report.csv")]
        [TestCase("file with spaces.txt")]
        [TestCase("ünïcødé_файл.dat")]
        [TestCase("/remote/path/nested/file.zip")]
        public void FromJobEntity_WithLastFileLog_PreservesFileNameExactly(string fileName)
        {
            JobEntity jobEntity = new SubstituteBuilder<JobEntity>().WithRandomProperties().Build();
            JobFileLogEntity lastFileLog = new JobFileLogEntity { JobId = jobEntity.Id, FileName = fileName, StartDate = DateTime.Now };

            JobWithNoTransfersViewModel result = JobWithNoTransfersViewModel.FromJobEntity(jobEntity, lastFileLog);

            Assert.That(result.LastFileName, Is.EqualTo(fileName));
        }

        [Test]
        public void FromJobEntity_ReturnsNewInstanceEachCall()
        {
            JobEntity jobEntity = new SubstituteBuilder<JobEntity>().WithRandomProperties().Build();

            JobWithNoTransfersViewModel result1 = JobWithNoTransfersViewModel.FromJobEntity(jobEntity, null);
            JobWithNoTransfersViewModel result2 = JobWithNoTransfersViewModel.FromJobEntity(jobEntity, null);

            Assert.That(result1, Is.Not.SameAs(result2));
        }

        #endregion
    }
}
