using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SftpScheduler.BLL.Commands.Job;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Models;
using SftpScheduler.BLL.Utility;
using SftpScheduler.Common;
using SftpScheduler.Common.IO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using WinSCP;

namespace SftpScheduler.BLL.Commands.Transfer
{
    public interface IFileTransferService
    {
        void DownloadFiles(ISessionWrapper sessionWrapper, IDbContext dbContext, DownloadOptions options);

        void UploadFiles(ISessionWrapper sessionWrapper, IDbContext dbContext, UploadOptions options);

        IEnumerable<string> UploadFilesAvailable(string localPath, IEnumerable<string> ignoreFileMasks, bool recursive, string? localArchivePath);
    }

    public class FileTransferService : IFileTransferService
    {
        private readonly ILogger<FileTransferService> _logger;
		private readonly ICreateJobFileLogCommand _createJobFileLogCommand;
        private readonly IUploadCompressionService _uploadCompressionService;
        private readonly IDirectoryUtility _dirUtility;
        private readonly IFileUtility _fileUtility;
        private readonly IDateTimeProvider _dateTimeProvider;

        public const string UploadNamePattern = "^*.uploaded_?\\d?\\d?\\d?$";

        public FileTransferService(ILogger<FileTransferService> logger
            , ICreateJobFileLogCommand createJobFileLogCommand
            , IUploadCompressionService uploadCompressionService
            , IDirectoryUtility dirUtility
            , IFileUtility fileUtility
            , IDateTimeProvider dateTimeProvider)
        {
            _logger = logger;
			_createJobFileLogCommand = createJobFileLogCommand;
            _uploadCompressionService = uploadCompressionService;
            _dirUtility = dirUtility;
            _fileUtility = fileUtility;
            _dateTimeProvider = dateTimeProvider;
        }

        public void DownloadFiles(ISessionWrapper sessionWrapper, IDbContext dbContext, DownloadOptions options)
        {
            List<(SftpScheduler.BLL.Models.RemoteFileInfo RemoteFile, string RelativeFolder)> filesToDownload = new();
            ListRemoteFiles(sessionWrapper, options, options.RemotePath, String.Empty, filesToDownload);

            if (filesToDownload.Count == 0)
            {
                _logger.LogInformation("No files available for download job {jobId}", options.JobId);
                return;
            }

            // remote folders already checked/created this run, so we don't keep checking the server
            HashSet<string> ensuredRemoteFolders = new HashSet<string>(StringComparer.Ordinal);

            foreach (var (remoteFile, relativeFolder) in filesToDownload)
            {
                string fileName = remoteFile.Name;

                // skip any files that match one of the ignore masks (e.g. partially uploaded files)
                string? ignoreMask = IgnoreFileMaskUtils.FindMatchingMask(fileName, options.IgnoreFileMasks);
                if (ignoreMask != null)
                {
                    _logger.LogInformation("Remote file {remoteFileName} ignored for download job {jobId}: matches ignore file mask {ignoreMask}", remoteFile.FullName, options.JobId, ignoreMask);
                    continue;
                }

                // for files in remote sub-folders (recursive jobs), download into the matching local sub-folder
                string localFolder = options.LocalPath;
                if (relativeFolder.Length > 0)
                {
                    localFolder = Path.Combine(options.LocalPath, ToLocalRelativePath(relativeFolder));
                    _dirUtility.EnsureExists(localFolder);
                }

                // never overwrite an existing local file - if one exists with the same name, download to a numerically suffixed name
                string fileNameWithoutExt = Path.GetFileNameWithoutExtension(fileName);
                string extension = Path.GetExtension(fileName);
                string localFilePath = GetUniqueFileName(localFolder, fileNameWithoutExt, String.Empty, extension);
                DateTime startDate = _dateTimeProvider.Now;

				// get the files - note that if options.DeleteAfterDownload is set to true, the file will automatically be deleted by the client
				int downloadedCount = sessionWrapper.GetFiles(remoteFile.FullName, localFilePath, options);
                if (downloadedCount < 1)
                {
                    _logger.LogInformation("Remote file {remoteFileName} not downloaded: does not match mask or other download option(s)", remoteFile.FullName);
                    continue;
                }
                _logger.LogInformation("Downloaded file {remoteFileName} to {localPath}", remoteFile.FullName, localFilePath);

                // local copies are named from the remote (or prefixed) name, with their own numerical suffix if needed
                string copyFileNameWithoutExt = fileNameWithoutExt;

                // if a prefix has been set, rename the downloaded local file with the prefix
                if (!String.IsNullOrEmpty(options.LocalPrefix))
                {
                    // based on the remote file name, so a file downloaded to a suffixed name doesn't end up double-suffixed
                    copyFileNameWithoutExt = $"{ResolveLocalPrefix(options.LocalPrefix)}{fileNameWithoutExt}";
                    string prefixedFilePath = GetUniqueFileName(localFolder, copyFileNameWithoutExt, String.Empty, extension);
                    _fileUtility.Move(localFilePath, prefixedFilePath, false);
                    _logger.LogInformation("Downloaded file {localPath} renamed to {prefixedFilePath}", localFilePath, prefixedFilePath);
                    localFilePath = prefixedFilePath;
                }

                // archive file remotely
                if (!options.DeleteAfterDownload)
                {
                    string archiveFolder = options.RemoteArchivePath ?? "/";
                    if (relativeFolder.Length > 0)
                    {
                        archiveFolder = CombineRemotePath(archiveFolder, relativeFolder);
                        EnsureRemoteFolderExists(sessionWrapper, archiveFolder, ensuredRemoteFolders);
                    }
                    string archivePath = sessionWrapper.GetUniquePath(archiveFolder, fileName);
                    sessionWrapper.MoveFile(remoteFile.FullName, archivePath);
                    _logger.LogInformation("Remote file moved to {archivePath}", archivePath);
                }

                // make local copies, if any
                foreach (string localCopyPath in options.LocalCopyPaths)
                {
                    string copyFolder = localCopyPath;
                    if (relativeFolder.Length > 0)
                    {
                        copyFolder = Path.Combine(localCopyPath, ToLocalRelativePath(relativeFolder));
                        _dirUtility.EnsureExists(copyFolder);
                    }
                    string fileCopyPath = GetUniqueFileName(copyFolder, copyFileNameWithoutExt, String.Empty, extension);
                    _fileUtility.Copy(localFilePath, fileCopyPath);
                }

				// log the transfer
				JobFileLogEntity fileLog = new JobFileLogEntity();
				fileLog.JobId = options.JobId;
				fileLog.StartDate = startDate;
				fileLog.EndDate = _dateTimeProvider.Now;
                fileLog.FileLength = _fileUtility.GetFileSize(localFilePath);
                fileLog.FileName = (relativeFolder.Length > 0 ? $"{relativeFolder}/{fileName}" : fileName);
                _createJobFileLogCommand.ExecuteAsync(dbContext, fileLog);
			}
		}

        public IEnumerable<string> UploadFilesAvailable(string localPath, IEnumerable<string> ignoreFileMasks, bool recursive, string? localArchivePath)
        {
            IEnumerable<string> files = (recursive ? _dirUtility.EnumerateFilesRecursive(localPath) : _dirUtility.EnumerateFiles(localPath));
            List<string> newFiles = new List<string>();
            Regex regEx = new Regex(UploadNamePattern, RegexOptions.IgnoreCase);

            // if the archive folder sits within the local folder, recursive uploads must not pick up the archived files
            string? excludedFolder = (recursive && !String.IsNullOrWhiteSpace(localArchivePath) ? NormaliseLocalFolder(localArchivePath) : null);

            foreach (string file in files)
            {
                string fileName = Path.GetFileNameWithoutExtension(file);

                if (excludedFolder != null && Path.GetFullPath(file).StartsWith(excludedFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogDebug("File '{file}' skipped: in local archive path", file);
                    continue;
                }

                if (regEx.IsMatch(fileName))
                {
                    _logger.LogDebug("File '{file}' skipped: already uploaded", file);
                    continue;
                }

                // skip any files that match one of the ignore masks (e.g. files still being written)
                string? ignoreMask = IgnoreFileMaskUtils.FindMatchingMask(Path.GetFileName(file), ignoreFileMasks);
                if (ignoreMask != null)
                {
                    _logger.LogInformation("Local file {file} ignored for upload: matches ignore file mask {ignoreMask}", file, ignoreMask);
                    continue;
                }

                newFiles.Add(file);

            }

            return newFiles;
        }

        public void UploadFiles(ISessionWrapper sessionWrapper, IDbContext dbContext, UploadOptions options)
        {
            // remote folders already checked/created this run, so we don't keep checking the server
            HashSet<string> ensuredRemoteFolders = new HashSet<string>(StringComparer.Ordinal);

            foreach (string filePath in options.LocalFilePaths)
            {
                // for files in local sub-folders (recursive jobs), upload into the matching remote sub-folder
                string relativeFolder = GetRelativeLocalFolder(options, filePath);
                string remoteFolder = options.RemotePath;
                if (relativeFolder.Length > 0)
                {
                    remoteFolder = CombineRemotePath(options.RemotePath, relativeFolder.Replace('\\', '/'));
                    EnsureRemoteFolderExists(sessionWrapper, remoteFolder, ensuredRemoteFolders);
                }

                string fileNameWithoutExt = Path.GetFileNameWithoutExtension(filePath);
				string fileName = Path.GetFileName(filePath);
				string extension = Path.GetExtension(filePath);
                string? folder = Path.GetDirectoryName(filePath);
                long fileSize = _fileUtility.GetFileSize(filePath);
                DateTime startDate = _dateTimeProvider.Now;

                CompressedFileInfo compressedFileInfo = _uploadCompressionService.PrepareUploadFile(filePath, options.CompressionMode);
                string fileToUpload = (compressedFileInfo.CompressedFilePath ?? filePath);
				int uploadedCount = sessionWrapper.PutFiles(fileToUpload, remoteFolder, options);
                _uploadCompressionService.RemoveCompressedFile(compressedFileInfo);

                if (uploadedCount < 1)
                {
                    _logger.LogInformation("File {file} not uploaded: does not match mask or other upload option(s)", fileToUpload);
                    continue;
                }

                // if a prefix has been set, update the file name with the prefix
                if (!String.IsNullOrEmpty(options.LocalPrefix))
                {
                    fileNameWithoutExt = $"{ResolveLocalPrefix(options.LocalPrefix)}{fileNameWithoutExt}";
                }

                // if we are not moving the file out, then rename with a ".uploaded" so we don't try and upload again
                string destFilePath = String.Empty;
                if (!String.IsNullOrEmpty(options.LocalArchivePath) && _dirUtility.Exists(options.LocalArchivePath))
                {
                    string archiveFolder = options.LocalArchivePath;
                    if (relativeFolder.Length > 0)
                    {
                        archiveFolder = Path.Combine(options.LocalArchivePath, relativeFolder);
                        _dirUtility.EnsureExists(archiveFolder);
                    }
                    destFilePath = GetUniqueFileName(archiveFolder, fileNameWithoutExt, "", extension);
                }
                else
                {
                    destFilePath = GetUniqueFileName(folder, fileNameWithoutExt, ".uploaded", extension);
                }
                _fileUtility.Move(filePath, destFilePath, false);
                _logger.LogInformation("File {file} uploaded and renamed to {destFilePath}", filePath, destFilePath);

                // log the transfer
                JobFileLogEntity fileLog = new JobFileLogEntity();
				fileLog.JobId = options.JobId;
				fileLog.StartDate = startDate;
				fileLog.EndDate = _dateTimeProvider.Now;
				fileLog.FileLength = fileSize;
				fileLog.FileName = (relativeFolder.Length > 0 ? Path.Combine(relativeFolder, fileName) : fileName);
				_createJobFileLogCommand.ExecuteAsync(dbContext, fileLog);

			}
		}

        /// <summary>
        /// Lists the files in the remote folder, recursing into sub-folders if the job is recursive.  Each file is returned
        /// with its folder relative to the job's remote path ('/' separated, empty for files in the remote path itself).
        /// </summary>
        private void ListRemoteFiles(ISessionWrapper sessionWrapper, DownloadOptions options, string remoteFolder, string relativeFolder
            , List<(SftpScheduler.BLL.Models.RemoteFileInfo RemoteFile, string RelativeFolder)> results)
        {
            foreach (var remoteFile in sessionWrapper.ListDirectory(remoteFolder))
            {
                if (!remoteFile.IsDirectory)
                {
                    results.Add((remoteFile, relativeFolder));
                    continue;
                }

                if (!options.Recursive || remoteFile.Name == "." || remoteFile.Name == "..")
                {
                    continue;
                }

                // if the archive folder sits within the remote folder, don't download the archived files
                if (!options.DeleteAfterDownload && !String.IsNullOrWhiteSpace(options.RemoteArchivePath)
                    && remoteFile.FullName.TrimEnd('/') == options.RemoteArchivePath.TrimEnd('/'))
                {
                    _logger.LogDebug("Remote folder {remoteFolder} skipped for download job {jobId}: is the remote archive path", remoteFile.FullName, options.JobId);
                    continue;
                }

                string subFolder = (relativeFolder.Length > 0 ? $"{relativeFolder}/{remoteFile.Name}" : remoteFile.Name);
                ListRemoteFiles(sessionWrapper, options, remoteFile.FullName, subFolder, results);
            }
        }

        private void EnsureRemoteFolderExists(ISessionWrapper sessionWrapper, string remoteFolder, HashSet<string> ensuredRemoteFolders)
        {
            if (ensuredRemoteFolders.Add(remoteFolder))
            {
                sessionWrapper.EnsureDirectoryExists(remoteFolder);
            }
        }

        /// <summary>
        /// Returns the folder of the file relative to the job's local path for recursive uploads, or an empty string if the
        /// job is not recursive or the file is directly within the local path.
        /// </summary>
        private static string GetRelativeLocalFolder(UploadOptions options, string filePath)
        {
            string? folder = Path.GetDirectoryName(filePath);
            if (!options.Recursive || String.IsNullOrWhiteSpace(options.LocalPath) || String.IsNullOrEmpty(folder))
            {
                return String.Empty;
            }

            string relativeFolder = Path.GetRelativePath(options.LocalPath, folder);
            if (relativeFolder == "." || relativeFolder == ".." || relativeFolder.StartsWith(".." + Path.DirectorySeparatorChar) || Path.IsPathRooted(relativeFolder))
            {
                return String.Empty;
            }
            return relativeFolder;
        }

        /// <summary>
        /// Combines a remote folder with a '/' separated relative folder, returning a path that ends with '/' so WinSCP
        /// treats it as a folder.
        /// </summary>
        private static string CombineRemotePath(string remoteFolder, string relativeFolder)
        {
            string root = remoteFolder.TrimEnd('/');
            string relative = relativeFolder.Trim('/');
            if (root.Length == 0)
            {
                return (remoteFolder.StartsWith('/') ? $"/{relative}/" : $"{relative}/");
            }
            return $"{root}/{relative}/";
        }

        private static string ToLocalRelativePath(string remoteRelativeFolder)
        {
            return remoteRelativeFolder.Replace('/', Path.DirectorySeparatorChar);
        }

        private static string NormaliseLocalFolder(string folder)
        {
            return Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }

        /// <summary>
        /// Replaces the case-insensitive date variables ({YEAR}, {MONTH}, {DAY}, {HOUR}, {MINUTE}, {SECOND}) in a local prefix
        /// with the current date/time.
        /// </summary>
        private string ResolveLocalPrefix(string localPrefix)
        {
            const string format = "0#";
            DateTime now = _dateTimeProvider.Now;
            string prefix = localPrefix;
            prefix = prefix.Replace("{YEAR}", now.Year.ToString(), StringComparison.OrdinalIgnoreCase);
            prefix = prefix.Replace("{MONTH}", now.Month.ToString(format), StringComparison.OrdinalIgnoreCase);
            prefix = prefix.Replace("{DAY}", now.Day.ToString(format), StringComparison.OrdinalIgnoreCase);
            prefix = prefix.Replace("{HOUR}", now.Hour.ToString(format), StringComparison.OrdinalIgnoreCase);
            prefix = prefix.Replace("{MINUTE}", now.Minute.ToString(format), StringComparison.OrdinalIgnoreCase);
            prefix = prefix.Replace("{SECOND}", now.Second.ToString(format), StringComparison.OrdinalIgnoreCase);
            return prefix;
        }

        private string GetUniqueFileName(string? folder, string fileName, string fileNameSuffix, string extension)
        {
            string destFilePath = Path.Combine(folder ?? String.Empty, $"{fileName}{fileNameSuffix}{extension}");
            int fileSuffix = 1;

            while (_fileUtility.Exists(destFilePath))
            {
                destFilePath = Path.Combine(folder ?? String.Empty, $"{fileName}{fileNameSuffix}_{fileSuffix}{extension}");
                fileSuffix++;
            }

            return destFilePath;
        }
    }
}
