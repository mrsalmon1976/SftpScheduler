using SftpScheduler.BLL.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;

namespace SftpScheduler.BLL.Models
{
    public class DownloadOptions
    {
        public DownloadOptions() 
        {
            this.LocalPath = String.Empty;
            this.RemotePath = String.Empty;
            this.LocalCopyPaths = new List<string>();
            this.FileMask = String.Empty;
            this.IgnoreFileMasks = new List<string>();
        }

        public int JobId { get; set; }

        public string LocalPath { get; set; }

        public string RemotePath { get; set; }

        public string? RemoteArchivePath { get; set; }
        
        public bool DeleteAfterDownload { get; set; }

        public List<string> LocalCopyPaths { get; private set; }

        /// <summary>
        /// When set, downloaded local files are renamed with this prefix (supports date variables such as {YEAR}).
        /// </summary>
        public string? LocalPrefix { get; set; }

        public string FileMask { get; set; }

        public TransferMode TransferMode { get; set; }

        /// <summary>
        /// Remote files matching any of these masks are ignored (not downloaded).
        /// </summary>
        public List<string> IgnoreFileMasks { get; private set; }

        /// <summary>
        /// When true, files in remote sub-folders are also downloaded, into matching (created if missing) local sub-folders.
        /// </summary>
        public bool Recursive { get; set; }
    }
}
