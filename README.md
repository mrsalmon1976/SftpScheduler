SftpScheduler
==================

SftpScheduler is a web-based tool used to schedule SFTP jobs. It can be installed as a Windows service on a company server, and is accessed via a browser.  Hosts and jobs can be configured with schedules, and if you have access to an SMTP server, notifications can be configured for repeated job failures.

This is useful if your company creates a large number of scheduled SFTP up/downloads.

[![Build status](https://ci.appveyor.com/api/projects/status/snreekxcc215u4if?svg=true)](https://ci.appveyor.com/project/mrsalmon1976/sftpscheduler)

# Features

- Create a singular set of hosts
- Supports SFTP, FTPS (implicit and explicit) and FTP
- Passwords are encrypted
- Flexible scheduling via CRON
- Create multiple upload jobs, monitoring local folders
- Create multiple download jobs, monitoring remote folders - download jobs can be configured to delete downloaded files, or move them into a remote archive path
- Option to copy downloaded files into additional local folders
- Zipping of files before upload
- Recursive transfers, with the folder structure recreated at the destination
- File masks and ignore masks to control which files are transferred
- Configurable date/time prefixes for local file names
- Full history of downloads and job success
- Dashboard with statistics for the last 24 hours
- Reports for failing jobs, jobs with no transfers, and file counts
- Notifications for repeated failures, and configurable daily digest emails containing details of failing jobs from the past 24 hours (requires SMTP server)
- Configurable user list with Admin and User roles
- Audit logs of host, job and user changes
- HTTP or HTTPS support - see Configuration section below for details on how to configure for HTTPS

# Requirements

- Windows (SftpScheduler runs as a Windows service)
- The [ASP.NET Core Runtime 10.0](https://dotnet.microsoft.com/download/dotnet/10.0) must be installed on the server
- A service account with permission to read/write the local and network folders used by your jobs

WinSCP is bundled with the release, so you do not need to install it separately.

# Installation

## First Time and/or Manual Installation

- Download the latest release.
- Extract the contents of the zip folder, and move them to the installation directory.
- Open a command prompt as an administator, and navigate to the installation directory.  Run `install.bat` - this will install SftpScheduler as a service on the machine.
- You may want to edit the installed service properties through the Windows services console and adjust the service user.  By default, running as SYSTEM may not have the permissions required to access folders on your machine or network, so you may want to set the Logon user as a local administrator or a domain user.
- Once the service is installed and running, you will be able to access the application at `http://YOURMACHINE:8642` by default.  The user name / password is _admin_ / _admin_.  **Change this password as soon as you have logged in.**
- If you want to access the application from other machines, make sure the port (8642 by default) is open in the Windows firewall.

## Updates

- SftpScheduler will notify you when new versions are released:
  <br />![Update notifications screenshot](/img/screenshots/notifications_update.png?raw=true "Update notifications screenshot")
- Clicking this will send you to a page that will confirm if you want to update - proceeding from this point will attempt to run update process - be warned that this does not always work due to permissions or anti-virus blocking the process
- The preferred method to update is done running the `Update.ps1` powershell script on the server as administrator.  The script backs up the current installation (including the `Data` folder) into a `Backup\<version>` folder before updating.  If this fails, you may need to complete a manual installation.
- To manually update, follow the steps in "First Time and/or Manual Installation" section.  Make sure you do not delete the "Data" folder - this contains all pevious settings, hosts and jobs.

## Uninstalling

Open a command prompt as an administrator and run:

```
sc.exe stop SftpScheduler
sc.exe delete SftpScheduler
```

Then delete the installation directory (back up the `Data` folder first if you may want to reinstall later).

## Configuration

After installation, there are some configurable settings that can be adjusted in the file `Data\startup.settings.json`.  Note that these settings can also be adjusted within the application, but the service will need to be restarted before they take effect.

| **Setting Name**        | **Setting Value** |
| -                       | -                 |
| *CertificatePath*       | The path to a certificate for SSL support.  This must be the absolute location of the .pfx file, e.g. `C:\\MyFolder\\MyCertificate.pfx`.  Note that this is a JSON document, so path separators must be `\\`.  Permissions on the file must allow the service user access to load the .pfx file, otherwise the application will default back to HTTP.  If this is set, HTTP will not be available. |
| *CertificatePassword*  | Accompanies the `CertificatePath` - this is the password for the .pfx file.
| *MaxConcurrentJobs*    | The maximum number of jobs that can be run concurrently - defaults to 2.  Be careful not to set this too high! More is not always better. |
| *Port*                 | The port that the application uses - defaults to 8642.  Note that the application will only ever occupy a single port (either over HTTP, or HTTPS if a certificate is configured) |

Other settings are managed on the Settings page within the application (Admin users only):

| **Tab**           | **Settings** |
| -                 | -            |
| *General*         | Concurrent jobs, port, certificate, and *File Log Retention (days)* - how long the history of transferred files is kept (defaults to 365 days). |
| *SMTP*            | SMTP host, port, credentials, SSL and sender details used for email notifications.  A test email can be sent to confirm the settings work. |
| *Notifications*   | The days of the week and time at which the daily digest email of failing jobs is sent. |

# Usage

## Hosts

A host is a server that jobs connect to.  For each host, you configure the protocol (SFTP, FTP or FTPS), address, port, and credentials.  For SFTP hosts, the server's key fingerprint can be scanned and stored from the host form.  A host can be shared by any number of jobs.

## Jobs

Each job is either an **upload** or a **download** job, linked to a host and run on a CRON schedule.  The job form shows the schedule in plain English so you can confirm it is correct.

| **Option**              | **Description** |
| -                       | -               |
| *Local / Remote Path*   | The folders that files are transferred from and to. |
| *File Mask*             | Only files matching this mask are transferred. |
| *Ignore File Masks*     | Files matching these masks (separated by space, comma or semi-colon) are skipped.  Download jobs ignore `*.filepart` and `*.tmp` by default. |
| *Recursive*             | Also transfer files in sub-folders, recreating the folder structure at the destination. |
| *Local Prefix*          | Renames the local file with a prefix: after upload for upload jobs, and after download for download jobs.  Supports the case-insensitive date variables `{YEAR}`, `{MONTH}`, `{DAY}`, `{HOUR}`, `{MINUTE}` and `{SECOND}`, e.g. `{YEAR}{MONTH}{DAY}-`. |
| *Compression*           | Upload jobs can zip files before they are uploaded. |
| *Local Archive Path*    | Upload jobs move files here after a successful upload.  If not set, uploaded files are renamed with a `.uploaded` suffix so they are not uploaded again. |
| *Delete After Download* / *Remote Archive Path* | Download jobs can delete remote files once downloaded, or move them into a remote archive folder. |
| *Local Copy Paths*      | Download jobs can copy downloaded files into additional local folders. |
| *Transfer Mode*         | Binary, ASCII or Automatic. |
| *Preserve Timestamp*    | Keep the original file timestamps on transferred files. |
| *Restart On Failure*    | Resume interrupted uploads where supported. |

If a file with the same name already exists at a local destination, the new file is saved with a numeric suffix (e.g. `file_1.txt`) rather than overwriting it or failing the job.

Jobs can be enabled or disabled, and run on demand from the Jobs page.

## Users

There are two roles:

- **Admin** - full access, including creating and editing hosts, jobs, users and settings, and running updates.
- **User** - can view the dashboard, hosts, jobs, logs and reports, but cannot make changes.

## Reports

- **Failing Jobs** - jobs that have recently failed.
- **No Transfers** - jobs that have not transferred any files, with the date and file of their last transfer.
- **File Counts** - the number of files transferred per job over a selected date range.

# Data and Logs

All files are stored relative to the installation directory:

| **Location**                  | **Contents** |
| -                             | -            |
| `Data\SftpScheduler.db`       | Application database (hosts, jobs, users, settings, history and audit logs) |
| `Data\SftpScheduler_Quartz.db`| Job scheduling database |
| `Data\startup.settings.json`  | Startup settings (see Configuration above) |
| `logs\`                       | Daily application log files (`yyyy-MM-dd.log`), kept for 90 days |

To back up SftpScheduler, stop the service and copy the `Data` folder.  When a job fails, the daily log file is the best place to start troubleshooting.

# Security

To report a security vulnerability, see [SECURITY.md](SECURITY.md).

# Screenshots

![Dashboard screenshot](/img/screenshots/screenshot_dashboard.png?raw=true "Dashboard screenshot")

![Jobs screenshot](/img/screenshots/screenshot_jobs.png?raw=true "Jobs screenshot")

![Job log screenshot](/img/screenshots/screenshot_job_log.png?raw=true "Job log screenshot")
