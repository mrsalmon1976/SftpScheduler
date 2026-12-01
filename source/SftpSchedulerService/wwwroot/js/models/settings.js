class SettingsModel {
    constructor() {
        this.digestDays = [];
        this.digestTime = 17;

        this.maxConcurrentJobs = 2;
        this.port = 8642;
        this.certificatePath = '';
        this.certificatePassword = '';
        this.fileLogRetentionDays = 365;

        this.smtpHost = '';
        this.smtpPort = 25;
        this.smtpUserName = '';
        this.smtpPassword = '';
        this.smtpEnableSsl = true;
        this.smtpPasswordIgnored = true;
        this.smtpFromName = 'SftpScheduler';
        this.smtpFromEmail = '';

        this.isMaxConcurrentJobsValid = true;
        this.isPortValid = true;
        this.isCertificatePathValid = true;
        this.isFileLogRetentionDaysValid = true;
        this.isSmtpHostValid = true;
        this.isSmtpPortValid = true;
        this.isSmtpFromEmailValid = true;
        this.isDigestTimeValid = true;
        this.isDigestDaysValid = true;
    }

    // validates all fields (so all invalid fields are flagged), returning true if all are valid
    validate = function () {
        return (this.getValidationErrors().length == 0);
    }

    // validates all fields and returns a list of error messages - these match the server-side messages
    getValidationErrors = function () {
        var errors = [];
        if (!this.validateMaxConcurrentJobs()) errors.push('Concurrent jobs must be between 1 and 20');
        if (!this.validatePort()) errors.push('Port must be between 1 and 49151');
        if (!this.validateCertificatePath()) errors.push('Certificate path must be an absolute path');
        if (!this.validateFileLogRetentionDays()) errors.push('File log retention days must be 0 (keep forever) or a positive whole number');
        if (!this.validateSmtpHost()) errors.push('SMTP host must be a valid host name or IP address');
        if (!this.validateSmtpPort()) errors.push('SMTP port must be between 1 and 65535');
        if (!this.validateSmtpFromEmail()) {
            errors.push(this.isBlank(this.smtpFromEmail) ? 'SMTP from email is required when an SMTP host is supplied' : 'SMTP from email must be a valid email address');
        }
        if (!this.validateDigestTime()) errors.push('Email digest time must be between 0 and 23');
        if (!this.validateDigestDays()) errors.push('Email digest days contain invalid values');
        return errors;
    }

    isGeneralTabValid = function () {
        return this.isMaxConcurrentJobsValid && this.isPortValid && this.isCertificatePathValid && this.isFileLogRetentionDaysValid;
    }

    isSmtpTabValid = function () {
        return this.isSmtpHostValid && this.isSmtpPortValid && this.isSmtpFromEmailValid;
    }

    isNotificationsTabValid = function () {
        return this.isDigestTimeValid && this.isDigestDaysValid;
    }

    validateMaxConcurrentJobs = function () {
        this.isMaxConcurrentJobsValid = this.isIntegerInRange(this.maxConcurrentJobs, 1, 20);
        return this.isMaxConcurrentJobsValid;
    }

    validatePort = function () {
        this.isPortValid = this.isIntegerInRange(this.port, 1, 49151);
        return this.isPortValid;
    }

    // blank is allowed (HTTP); otherwise must be an absolute path e.g. C:\Certs\server.pfx or \\server\share\server.pfx
    // - the server checks that the file exists and can be loaded with the password
    validateCertificatePath = function () {
        this.isCertificatePathValid = (this.isBlank(this.certificatePath) || /^([a-zA-Z]:\\|\\\\[^\\]+\\)/.test(this.certificatePath));
        return this.isCertificatePathValid;
    }

    // 0 means logs are kept forever
    validateFileLogRetentionDays = function () {
        this.isFileLogRetentionDaysValid = this.isIntegerInRange(this.fileLogRetentionDays, 0, 2147483647);
        return this.isFileLogRetentionDaysValid;
    }

    // blank is allowed (no SMTP); otherwise must be a host name (e.g. mail or mail.domain.com) or IPv4 address
    validateSmtpHost = function () {
        this.isSmtpHostValid = (this.isBlank(this.smtpHost) || ValidationUtils.isHostValid(this.smtpHost));
        return this.isSmtpHostValid;
    }

    validateSmtpPort = function () {
        this.isSmtpPortValid = this.isIntegerInRange(this.smtpPort, 1, 65535);
        return this.isSmtpPortValid;
    }

    // optional, unless an SMTP host has been supplied
    validateSmtpFromEmail = function () {
        if (this.isBlank(this.smtpFromEmail)) {
            this.isSmtpFromEmailValid = this.isBlank(this.smtpHost);
        }
        else {
            this.isSmtpFromEmailValid = ValidationUtils.isEmailValid(this.smtpFromEmail);
        }
        return this.isSmtpFromEmailValid;
    }

    validateDigestTime = function () {
        this.isDigestTimeValid = this.isIntegerInRange(this.digestTime, 0, 23);
        return this.isDigestTimeValid;
    }

    validateDigestDays = function () {
        var validDays = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
        this.isDigestDaysValid = Array.isArray(this.digestDays) && this.digestDays.every(d => validDays.includes(d));
        return this.isDigestDaysValid;
    }

    isBlank = function (value) {
        return (value == null || String(value).trim().length == 0);
    }

    isIntegerInRange = function (value, min, max) {
        if (this.isBlank(value)) {
            return false;
        }
        var num = Number(value);
        return (Number.isInteger(num) && num >= min && num <= max);
    }

}
