using NUnit.Framework;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Utility;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SftpScheduler.BLL.Tests.Data
{
    [TestFixture]
    public class SQLiteDbMigratorTests
    {
        private string _dbPath = "";
        private string _quartzPath = "";

        [SetUp]
        public void SQLiteDbMigratorTests_SetUp()
        {
            _dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SQLiteDbMigratorTests.db");
            if (File.Exists(_dbPath))
            {
                File.Delete(_dbPath);
            }

            _quartzPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SQLiteQuartzTests.db");
            if (File.Exists(_quartzPath))
            {
                File.Delete(_quartzPath);
            }
        }

        [TearDown]
        public void SQLiteDbMigratorTests_TearDown()
        {
            if (File.Exists(_dbPath))
            {
                File.Delete(_dbPath);
            }
            if (File.Exists(_quartzPath))
            {
                File.Delete(_quartzPath);
            }
        }

        [Test]
        public void MigrateDbChanges_Integration_DbCreated()
        {
            IDbContextFactory dbContextFactory = new DbContextFactory(_dbPath, _dbPath);
            IDbMigrator dbMigrator = new SQLiteDbMigrator(dbContextFactory, new ResourceUtils());
            dbMigrator.MigrateDbChanges();
            Assert.IsTrue(File.Exists(_dbPath));
        }

        [TestCase("Job")]
        [TestCase("JobAuditLog")]
        [TestCase("UserAuditLog")]
        [TestCase("JobFileLog")]
		[TestCase("JobLog")]
		[TestCase("Host")]
        [TestCase("AspNetRoleClaims")]
        [TestCase("AspNetRoles")]
        [TestCase("AspNetUsers")]
        [TestCase("AspNetUserClaims")]
        [TestCase("AspNetUserLogins")]
        [TestCase("AspNetUserRoles")]
        [TestCase("AspNetUserTokens")]
		[TestCase("GlobalUserSetting")]
		public void MigrateDbChanges_Integration_TableCreated(string tableName)
        {
            IDbContextFactory dbContextFactory = new DbContextFactory(_dbPath, _dbPath);
            IDbMigrator dbMigrator = new SQLiteDbMigrator(dbContextFactory, new ResourceUtils());
            dbMigrator.MigrateDbChanges();

            using (IDbContext dbContext = dbContextFactory.GetDefaultDbContext())
            {
                string sql = String.Format("SELECT * from {0} LIMIT 5", tableName);
                dbContext.ExecuteNonQueryAsync(sql).GetAwaiter().GetResult();
            }

        }

        [Test]
        public void MigrateDbChanges_Integration_IgnoreFileMasksDefaultedForAllExistingJobs()
        {
            IDbContextFactory dbContextFactory = new DbContextFactory(_dbPath, _dbPath);
            IDbMigrator dbMigrator = new SQLiteDbMigrator(dbContextFactory, new ResourceUtils());
            dbMigrator.MigrateDbChanges();

            // simulate a database that pre-dates the IgnoreFileMasks column, containing a download and upload job
            const string insertSql = @"INSERT INTO Job (Name, HostId, Type, Schedule, ScheduleInWords, LocalPath, RemotePath, IsEnabled, Created)
                VALUES (@Name, 1, @Type, '0 * * ? * * *', 'x', 'C:\Temp', '/', 1, '2026-01-01')";
            using (IDbContext dbContext = dbContextFactory.GetDefaultDbContext())
            {
                dbContext.ExecuteNonQueryAsync("ALTER TABLE Job DROP COLUMN IgnoreFileMasks").GetAwaiter().GetResult();
                dbContext.ExecuteNonQueryAsync(insertSql, new { Name = "download", Type = 1 }).GetAwaiter().GetResult();
                dbContext.ExecuteNonQueryAsync(insertSql, new { Name = "upload", Type = 2 }).GetAwaiter().GetResult();
            }

            // first migration adds the column: all existing jobs get the default
            dbMigrator.MigrateDbChanges();
            using (IDbContext dbContext = dbContextFactory.GetDefaultDbContext())
            {
                Assert.That(dbContext.ExecuteScalarAsync<string?>("SELECT IgnoreFileMasks FROM Job WHERE Name = 'download'").GetAwaiter().GetResult(), Is.EqualTo(IgnoreFileMaskUtils.DefaultIgnoreFileMasks));
                Assert.That(dbContext.ExecuteScalarAsync<string?>("SELECT IgnoreFileMasks FROM Job WHERE Name = 'upload'").GetAwaiter().GetResult(), Is.EqualTo(IgnoreFileMaskUtils.DefaultIgnoreFileMasks));
                dbContext.ExecuteNonQueryAsync("UPDATE Job SET IgnoreFileMasks = '*.part'").GetAwaiter().GetResult();
            }

            // subsequent migrations must not overwrite user-entered values
            dbMigrator.MigrateDbChanges();
            using (IDbContext dbContext = dbContextFactory.GetDefaultDbContext())
            {
                Assert.That(dbContext.ExecuteScalarAsync<string?>("SELECT IgnoreFileMasks FROM Job WHERE Name = 'download'").GetAwaiter().GetResult(), Is.EqualTo("*.part"));
                Assert.That(dbContext.ExecuteScalarAsync<string?>("SELECT IgnoreFileMasks FROM Job WHERE Name = 'upload'").GetAwaiter().GetResult(), Is.EqualTo("*.part"));
            }
        }

        [Test]
        public void MigrateDbChanges_Integration_RecursiveOffForAllExistingJobs()
        {
            IDbContextFactory dbContextFactory = new DbContextFactory(_dbPath, _dbPath);
            IDbMigrator dbMigrator = new SQLiteDbMigrator(dbContextFactory, new ResourceUtils());
            dbMigrator.MigrateDbChanges();

            // simulate a database that pre-dates the Recursive column, containing a download and upload job
            const string insertSql = @"INSERT INTO Job (Name, HostId, Type, Schedule, ScheduleInWords, LocalPath, RemotePath, IsEnabled, Created)
                VALUES (@Name, 1, @Type, '0 * * ? * * *', 'x', 'C:\Temp', '/', 1, '2026-01-01')";
            using (IDbContext dbContext = dbContextFactory.GetDefaultDbContext())
            {
                dbContext.ExecuteNonQueryAsync("ALTER TABLE Job DROP COLUMN Recursive").GetAwaiter().GetResult();
                dbContext.ExecuteNonQueryAsync(insertSql, new { Name = "download", Type = 1 }).GetAwaiter().GetResult();
                dbContext.ExecuteNonQueryAsync(insertSql, new { Name = "upload", Type = 2 }).GetAwaiter().GetResult();
            }

            // migration adds the column: all existing jobs are not recursive
            dbMigrator.MigrateDbChanges();
            using (IDbContext dbContext = dbContextFactory.GetDefaultDbContext())
            {
                Assert.That(dbContext.ExecuteScalarAsync<long>("SELECT COUNT(*) FROM Job WHERE Recursive = 0").GetAwaiter().GetResult(), Is.EqualTo(2));
                dbContext.ExecuteNonQueryAsync("UPDATE Job SET Recursive = 1").GetAwaiter().GetResult();
            }

            // subsequent migrations must not overwrite user-entered values
            dbMigrator.MigrateDbChanges();
            using (IDbContext dbContext = dbContextFactory.GetDefaultDbContext())
            {
                Assert.That(dbContext.ExecuteScalarAsync<long>("SELECT COUNT(*) FROM Job WHERE Recursive = 1").GetAwaiter().GetResult(), Is.EqualTo(2));
            }
        }

        [Test]
        public void InitialiseQuartzDb_Integration_DbCreated()
        {
            IDbContextFactory dbContextFactory = new DbContextFactory(_dbPath, _dbPath);
            IDbMigrator dbMigrator = new SQLiteDbMigrator(dbContextFactory, new ResourceUtils());
            dbMigrator.InitialiseQuartzDb(_quartzPath);
            Assert.IsTrue(File.Exists(_quartzPath));
        }

        [TestCase("QRTZ_JOB_DETAILS")]
        [TestCase("QRTZ_TRIGGERS")]
        public void InitialiseQuartzDb_Integration_TableCreated(string tableName)
        {
            IDbContextFactory dbContextFactory = new DbContextFactory(_dbPath, _dbPath);
            IDbMigrator dbMigrator = new SQLiteDbMigrator(dbContextFactory, new ResourceUtils());
            dbMigrator.InitialiseQuartzDb(_quartzPath);

            using (var dbContext = new SQLiteDbContext(_quartzPath))
            {
                string sql = String.Format("SELECT * from {0} LIMIT 5", tableName);
                dbContext.ExecuteNonQueryAsync(sql).GetAwaiter().GetResult();
            }

        }

        [TestCase("QRTZ_TRIGGERS", "MISFIRE_ORIG_FIRE_TIME")]
        [TestCase("QRTZ_TRIGGERS", "EXECUTION_GROUP")]
        [TestCase("QRTZ_TRIGGERS", "PREFERRED_NODE")]
        [TestCase("QRTZ_TRIGGERS", "PREFERRED_NODE_AUTO")]
        [TestCase("QRTZ_FIRED_TRIGGERS", "EXECUTION_GROUP")]
        public void InitialiseQuartzDb_Integration_RunTwice_MigrationColumnsExist(string tableName, string columnName)
        {
            IDbContextFactory dbContextFactory = new DbContextFactory(_dbPath, _dbPath);
            IDbMigrator dbMigrator = new SQLiteDbMigrator(dbContextFactory, new ResourceUtils());

            // run twice to ensure the migrations are safe to re-run on an existing database
            dbMigrator.InitialiseQuartzDb(_quartzPath);
            dbMigrator.InitialiseQuartzDb(_quartzPath);

            using (var dbContext = new SQLiteDbContext(_quartzPath))
            {
                string sql = String.Format("SELECT {0} from {1} LIMIT 1", columnName, tableName);
                dbContext.ExecuteNonQueryAsync(sql).GetAwaiter().GetResult();
            }
        }

    }
}
