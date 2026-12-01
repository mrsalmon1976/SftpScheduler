using SftpScheduler.BLL.Security;
using SftpScheduler.BLL.Validators;
using SftpScheduler.Common.IO;
using SftpSchedulerService.Models.Settings;

namespace SftpSchedulerService.Validators
{
    public interface IGlobalSettingsValidator
    {
        ValidationResult Validate(GlobalSettingsViewModel settings);
    }

    /// <summary>
    /// Validates global settings submitted by the user before they are saved.  Startup settings (port, certificate) are
    /// validated strictly, as invalid values can prevent the service from starting.
    /// </summary>
    public class GlobalSettingsValidator : IGlobalSettingsValidator
    {
        public const int MinMaxConcurrentJobs = 1;
        public const int MaxMaxConcurrentJobs = 20;
        public const int MinPort = 1;
        public const int MaxPort = 49151;
        public const int MinSmtpPort = 1;
        public const int MaxSmtpPort = 65535;
        public const int MinDigestTime = 0;
        public const int MaxDigestTime = 23;
        public const int MinFileLogRetentionDays = 0;

        private readonly ILogger<GlobalSettingsValidator> _logger;
        private readonly IFileUtility _fileUtility;
        private readonly ICertificateProvider _certificateProvider;
        private readonly IEmailValidator _emailValidator;

        public GlobalSettingsValidator(ILogger<GlobalSettingsValidator> logger, IFileUtility fileUtility, ICertificateProvider certificateProvider, IEmailValidator emailValidator)
        {
            _logger = logger;
            _fileUtility = fileUtility;
            _certificateProvider = certificateProvider;
            _emailValidator = emailValidator;
        }

        public ValidationResult Validate(GlobalSettingsViewModel settings)
        {
            ArgumentNullException.ThrowIfNull(settings);

            List<string> errors = new List<string>();

            // general (startup) settings
            if (settings.MaxConcurrentJobs < MinMaxConcurrentJobs || settings.MaxConcurrentJobs > MaxMaxConcurrentJobs)
            {
                errors.Add($"Concurrent jobs must be between {MinMaxConcurrentJobs} and {MaxMaxConcurrentJobs}");
            }
            if (settings.Port < MinPort || settings.Port > MaxPort)
            {
                errors.Add($"Port must be between {MinPort} and {MaxPort}");
            }
            ValidateCertificate(settings, errors);
            if (settings.FileLogRetentionDays < MinFileLogRetentionDays)
            {
                errors.Add("File log retention days must be 0 (keep forever) or a positive whole number");
            }

            // SMTP settings
            string smtpHost = settings.SmtpHost ?? String.Empty;
            if (smtpHost.Length > 0 && !new SftpScheduler.BLL.DataAnnotations.HostAttribute().IsValid(smtpHost))
            {
                errors.Add("SMTP host must be a valid host name or IP address");
            }
            if (settings.SmtpPort < MinSmtpPort || settings.SmtpPort > MaxSmtpPort)
            {
                errors.Add($"SMTP port must be between {MinSmtpPort} and {MaxSmtpPort}");
            }
            string smtpFromEmail = settings.SmtpFromEmail ?? String.Empty;
            if (smtpFromEmail.Length > 0)
            {
                if (!_emailValidator.IsValidEmail(smtpFromEmail))
                {
                    errors.Add("SMTP from email must be a valid email address");
                }
            }
            else if (smtpHost.Length > 0)
            {
                errors.Add("SMTP from email is required when an SMTP host is supplied");
            }

            // notification settings
            if (settings.DigestTime < MinDigestTime || settings.DigestTime > MaxDigestTime)
            {
                errors.Add($"Email digest time must be between {MinDigestTime} and {MaxDigestTime}");
            }
            if (settings.DigestDays == null)
            {
                errors.Add("Email digest days must be supplied");
            }
            else
            {
                string[] validDays = Enum.GetNames<DayOfWeek>();
                IEnumerable<string> invalidDays = settings.DigestDays.Where(x => !validDays.Contains(x));
                if (invalidDays.Any())
                {
                    errors.Add($"Email digest days contain invalid values: {String.Join(", ", invalidDays)}");
                }
            }

            return new ValidationResult(errors);
        }

        private void ValidateCertificate(GlobalSettingsViewModel settings, List<string> errors)
        {
            string certificatePath = settings.CertificatePath ?? String.Empty;
            if (certificatePath.Length == 0)
            {
                return;
            }

            if (!Path.IsPathFullyQualified(certificatePath))
            {
                errors.Add("Certificate path must be an absolute path");
                return;
            }
            if (!_fileUtility.Exists(certificatePath))
            {
                errors.Add($"Certificate file '{certificatePath}' does not exist");
                return;
            }

            // make sure the certificate can actually be loaded - if not, the service will fail on restart
            try
            {
                using var certificate = _certificateProvider.LoadCertificate(certificatePath, settings.CertificatePassword ?? String.Empty);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Unable to load certificate {CertificatePath}", certificatePath);
                errors.Add("Certificate could not be loaded - check that the file is a valid .pfx certificate and the password is correct");
            }
        }
    }
}
