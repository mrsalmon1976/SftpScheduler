using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using SftpScheduler.BLL.Security;
using SftpScheduler.BLL.Validators;
using SftpScheduler.Common.IO;
using SftpSchedulerService.Models.Settings;
using SftpSchedulerService.Validators;
using System.Security.Cryptography;

namespace SftpSchedulerService.Tests.Validators
{
    [TestFixture]
    public class GlobalSettingsValidatorTests
    {
        private const string CertificatePath = "C:\\Certs\\server.pfx";

        [Test]
        public void Validate_ValidSettings_IsValid()
        {
            var result = CreateValidator().Validate(CreateValidSettings());
            Assert.That(result.IsValid, Is.True, String.Join("; ", result.ErrorMessages));
        }

        [Test]
        public void Validate_DefaultViewModel_IsInvalid()
        {
            // an empty post (e.g. all numeric values missing) must not be saved
            var result = CreateValidator().Validate(new GlobalSettingsViewModel());
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.ErrorMessages, Has.Some.StartsWith("Concurrent jobs"));
            Assert.That(result.ErrorMessages, Has.Some.StartsWith("Port"));
            Assert.That(result.ErrorMessages, Has.Some.StartsWith("SMTP port"));
        }

        [Test]
        public void Validate_MultipleInvalidValues_AllErrorsReturned()
        {
            var settings = CreateValidSettings();
            settings.MaxConcurrentJobs = 0;
            settings.Port = 0;
            settings.SmtpPort = 0;
            settings.DigestTime = 24;

            var result = CreateValidator().Validate(settings);

            Assert.That(result.ErrorMessages.Count, Is.EqualTo(4));
        }

        #region General

        [TestCase(0, false)]
        [TestCase(-1, false)]
        [TestCase(1, true)]
        [TestCase(20, true)]
        [TestCase(21, false)]
        public void Validate_MaxConcurrentJobs(int value, bool expectedValid)
        {
            var settings = CreateValidSettings();
            settings.MaxConcurrentJobs = value;
            AssertResult(CreateValidator().Validate(settings), expectedValid, "Concurrent jobs must be between 1 and 20");
        }

        [TestCase(0, false)]
        [TestCase(1, true)]
        [TestCase(8642, true)]
        [TestCase(49151, true)]
        [TestCase(49152, false)]
        [TestCase(70000, false)]
        public void Validate_Port(int value, bool expectedValid)
        {
            var settings = CreateValidSettings();
            settings.Port = value;
            AssertResult(CreateValidator().Validate(settings), expectedValid, "Port must be between 1 and 49151");
        }

        [Test]
        public void Validate_CertificatePathBlank_CertificateNotChecked()
        {
            IFileUtility fileUtility = Substitute.For<IFileUtility>();
            ICertificateProvider certificateProvider = Substitute.For<ICertificateProvider>();
            var settings = CreateValidSettings();
            settings.CertificatePath = "";
            settings.CertificatePassword = "ignored";

            var result = CreateValidator(fileUtility: fileUtility, certificateProvider: certificateProvider).Validate(settings);

            Assert.That(result.IsValid, Is.True);
            fileUtility.DidNotReceive().Exists(Arg.Any<string>());
            certificateProvider.DidNotReceive().LoadCertificate(Arg.Any<string>(), Arg.Any<string>());
        }

        [TestCase("server.pfx")]
        [TestCase("Certs\\server.pfx")]
        [TestCase("..\\server.pfx")]
        public void Validate_CertificatePathNotAbsolute_IsInvalid(string path)
        {
            var settings = CreateValidSettings();
            settings.CertificatePath = path;
            AssertResult(CreateValidator().Validate(settings), false, "Certificate path must be an absolute path");
        }

        [Test]
        public void Validate_CertificateFileDoesNotExist_IsInvalid()
        {
            IFileUtility fileUtility = Substitute.For<IFileUtility>();
            fileUtility.Exists(CertificatePath).Returns(false);
            ICertificateProvider certificateProvider = Substitute.For<ICertificateProvider>();
            var settings = CreateValidSettings();
            settings.CertificatePath = CertificatePath;

            var result = CreateValidator(fileUtility: fileUtility, certificateProvider: certificateProvider).Validate(settings);

            AssertResult(result, false, $"Certificate file '{CertificatePath}' does not exist");
            certificateProvider.DidNotReceive().LoadCertificate(Arg.Any<string>(), Arg.Any<string>());
        }

        [Test]
        public void Validate_CertificateCannotBeLoaded_IsInvalid()
        {
            ICertificateProvider certificateProvider = Substitute.For<ICertificateProvider>();
            certificateProvider.LoadCertificate(CertificatePath, "wrong").Throws(new CryptographicException("The specified network password is not correct."));
            var settings = CreateValidSettings();
            settings.CertificatePath = CertificatePath;
            settings.CertificatePassword = "wrong";

            var result = CreateValidator(certificateProvider: certificateProvider).Validate(settings);

            Assert.That(result.IsValid, Is.False);
            Assert.That(result.ErrorMessages.Single(), Does.StartWith("Certificate could not be loaded"));
        }

        [Test]
        public void Validate_CertificateLoadsWithPassword_IsValid()
        {
            ICertificateProvider certificateProvider = Substitute.For<ICertificateProvider>();
            var settings = CreateValidSettings();
            settings.CertificatePath = CertificatePath;
            settings.CertificatePassword = "secret";

            var result = CreateValidator(certificateProvider: certificateProvider).Validate(settings);

            Assert.That(result.IsValid, Is.True);
            certificateProvider.Received(1).LoadCertificate(CertificatePath, "secret");
        }

        [TestCase(-1, false)]
        [TestCase(Int32.MinValue, false)]
        [TestCase(0, true)]
        [TestCase(1, true)]
        [TestCase(365, true)]
        [TestCase(Int32.MaxValue, true)]
        public void Validate_FileLogRetentionDays(int value, bool expectedValid)
        {
            var settings = CreateValidSettings();
            settings.FileLogRetentionDays = value;
            AssertResult(CreateValidator().Validate(settings), expectedValid, "File log retention days must be 0 (keep forever) or a positive whole number");
        }

        #endregion

        #region SMTP

        [TestCase("mail", true)]
        [TestCase("mail.example.com", true)]
        [TestCase("192.168.0.1", true)]
        [TestCase("mail server", false)]
        [TestCase("http://mail.example.com", false)]
        [TestCase("mail_server!", false)]
        public void Validate_SmtpHost(string host, bool expectedValid)
        {
            var settings = CreateValidSettings();
            settings.SmtpHost = host;
            AssertResult(CreateValidator().Validate(settings), expectedValid, "SMTP host must be a valid host name or IP address");
        }

        [Test]
        public void Validate_SmtpNotConfigured_IsValid()
        {
            var settings = CreateValidSettings();
            settings.SmtpHost = "";
            settings.SmtpFromEmail = "";
            Assert.That(CreateValidator().Validate(settings).IsValid, Is.True);
        }

        [TestCase(0, false)]
        [TestCase(1, true)]
        [TestCase(587, true)]
        [TestCase(65535, true)]
        [TestCase(65536, false)]
        public void Validate_SmtpPort(int value, bool expectedValid)
        {
            var settings = CreateValidSettings();
            settings.SmtpPort = value;
            AssertResult(CreateValidator().Validate(settings), expectedValid, "SMTP port must be between 1 and 65535");
        }

        [Test]
        public void Validate_SmtpFromEmailInvalid_IsInvalid()
        {
            var settings = CreateValidSettings();
            settings.SmtpFromEmail = "not-an-email";
            AssertResult(CreateValidator().Validate(settings), false, "SMTP from email must be a valid email address");
        }

        [Test]
        public void Validate_SmtpHostSuppliedWithoutFromEmail_IsInvalid()
        {
            var settings = CreateValidSettings();
            settings.SmtpFromEmail = "";
            AssertResult(CreateValidator().Validate(settings), false, "SMTP from email is required when an SMTP host is supplied");
        }

        #endregion

        #region Notifications

        [TestCase(-1, false)]
        [TestCase(0, true)]
        [TestCase(23, true)]
        [TestCase(24, false)]
        public void Validate_DigestTime(int value, bool expectedValid)
        {
            var settings = CreateValidSettings();
            settings.DigestTime = value;
            AssertResult(CreateValidator().Validate(settings), expectedValid, "Email digest time must be between 0 and 23");
        }

        [Test]
        public void Validate_NoDigestDays_IsValid()
        {
            var settings = CreateValidSettings();
            settings.DigestDays = Array.Empty<string>();
            Assert.That(CreateValidator().Validate(settings).IsValid, Is.True);
        }

        [Test]
        public void Validate_DigestDaysNull_IsInvalid()
        {
            var settings = CreateValidSettings();
            settings.DigestDays = null!;
            AssertResult(CreateValidator().Validate(settings), false, "Email digest days must be supplied");
        }

        [TestCase("Funday")]
        [TestCase("monday")]
        [TestCase("1")]
        [TestCase("")]
        public void Validate_DigestDaysInvalid_IsInvalid(string invalidDay)
        {
            var settings = CreateValidSettings();
            settings.DigestDays = new[] { "Monday", invalidDay };
            AssertResult(CreateValidator().Validate(settings), false, $"Email digest days contain invalid values: {invalidDay}");
        }

        #endregion

        #region Private Methods

        private static void AssertResult(ValidationResult result, bool expectedValid, string expectedError)
        {
            if (expectedValid)
            {
                Assert.That(result.IsValid, Is.True, String.Join("; ", result.ErrorMessages));
            }
            else
            {
                Assert.That(result.IsValid, Is.False);
                Assert.That(result.ErrorMessages, Is.EqualTo(new[] { expectedError }));
            }
        }

        private static GlobalSettingsViewModel CreateValidSettings()
        {
            return new GlobalSettingsViewModel
            {
                MaxConcurrentJobs = 2,
                Port = 8642,
                CertificatePath = "",
                CertificatePassword = "",
                FileLogRetentionDays = 365,
                SmtpHost = "mail.example.com",
                SmtpPort = 25,
                SmtpUserName = "user",
                SmtpPassword = "",
                SmtpPasswordIgnored = true,
                SmtpEnableSsl = true,
                SmtpFromName = "SftpScheduler",
                SmtpFromEmail = "donotreply@example.com",
                DigestTime = 17,
                DigestDays = new[] { "Monday", "Friday" },
            };
        }

        private static GlobalSettingsValidator CreateValidator(IFileUtility? fileUtility = null, ICertificateProvider? certificateProvider = null)
        {
            if (fileUtility == null)
            {
                fileUtility = Substitute.For<IFileUtility>();
                fileUtility.Exists(Arg.Any<string>()).Returns(true);
            }
            certificateProvider ??= Substitute.For<ICertificateProvider>();
            return new GlobalSettingsValidator(Substitute.For<ILogger<GlobalSettingsValidator>>(), fileUtility, certificateProvider, new EmailValidator());
        }

        #endregion
    }
}
