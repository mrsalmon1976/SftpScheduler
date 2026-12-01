Clear-Host
$ErrorActionPreference = "Stop"
$global:scriptRoot = $PSScriptRoot

# variables
$global:latestVersionUrl = "https://api.github.com/repos/mrsalmon1976/SftpScheduler/releases/latest"
$global:serviceExecutableName = "SftpSchedulerService.exe"
$global:serviceName = "SftpScheduler"
$global:tempFolder = "$global:scriptRoot\TempUpdate"
$global:backupFolder = "$global:scriptRoot\Backup"
$global:tempExtractionFolder = "$global:tempFolder\TempUpdate\Content"
$global:processExitTimeoutSeconds = 60

[System.Net.ServicePointManager]::SecurityProtocol = [System.Net.SecurityProtocolType]::Tls12 -bor [System.Net.SecurityProtocolType]::Tls13

function BackupCurrent {
    param ([System.String]$currentVersion) 

    $source = $global:scriptRoot
    $destination = "$global:backupFolder\$currentVersion"

    LogMessage -msg "Backing up current version to '$destination' (this may take a while)"

    # Data is intentionally included in the backup as a safety copy of the local DBs/settings, even though
    # it's excluded from deletion (it's never touched in place). Exclusions are relative to the install folder.
    CopyFolderContents -source $source -destination $destination -excludeFolders @("Backup", "logs", "TempUpdate")

    LogMessage -msg "Current version backed up to '$destination'"
    return $destination
}

# Copies everything under $source into $destination. $excludeFolders are top-level folder names relative to $source.
function CopyFolderContents {
    param ([System.String]$source, [System.String]$destination, [System.String[]]$excludeFolders = @())

    if (-not (Test-Path $destination)) {
        New-Item -ItemType Directory -Path $destination | Out-Null
    }

    Get-ChildItem -Path $source -Recurse -Force | Where-Object {
        foreach ($folder in $excludeFolders) {
            if ($_.FullName -eq "$source\$folder" -or $_.FullName -like "$source\$folder\*") {
                return $false
            }
        }
        return $true
    } | ForEach-Object {
        $targetPath = $destination + $_.FullName.Substring($source.Length)

        if ($_.PSIsContainer) {
            if (-not (Test-Path $targetPath)) {
                New-Item -ItemType Directory -Path $targetPath | Out-Null
            }
        } else {
            Copy-Item -Path $_.FullName -Destination $targetPath -Force
        }
    }
}

function CopyNewVersion {
    CopyFolderContents -source $global:tempExtractionFolder -destination $global:scriptRoot
    LogMessage -msg "Latest version copied into service folder '$global:scriptRoot'"
}

# Deletes the installed program files, keeping Data (SQLite DBs, startup settings), logs, backups and this script.
# Only files are deleted: emptied folders are left behind and reused by the copy that follows.
function DeleteCurrent {
    $source = $global:scriptRoot

    $excludeFiles = @("updates.log", "Update.ps1")
    $excludeFolders = @("Backup", "Data", "logs", "TempUpdate")

    Get-ChildItem -Path $source -Recurse -Force -File | Where-Object {
        if ($excludeFiles -contains $_.Name -and $_.DirectoryName -eq $source) {
            return $false
        }
        foreach ($folder in $excludeFolders) {
            if ($_.FullName -like "$source\$folder\*") {
                return $false
            }
        }
        return $true
    } | ForEach-Object {
        RemoveFileWithRetry -path $_.FullName
    }

    LogMessage -msg "Deleted current version"
}

# A file can stay locked for a moment after its process exits (e.g. an antivirus scan), so retry briefly before giving up.
function RemoveFileWithRetry {
    param ([System.String]$path)

    $attempts = 5
    for ($i = 1; $i -le $attempts; $i++) {
        try {
            Remove-Item -Path $path -Force
            return
        }
        catch {
            if ($i -eq $attempts) {
                throw
            }
            Start-Sleep -Seconds 1
        }
    }
}

# Puts the backed-up version back after a failed update. Data was never touched, so it is not restored.
function RestoreBackup {
    param ([System.String]$backupPath)

    LogMessage -msg "Restoring previous version from '$backupPath'" -level "WARN"
    DeleteCurrent
    CopyFolderContents -source $backupPath -destination $global:scriptRoot -excludeFolders @("Data")
    LogMessage -msg "Previous version restored" -level "WARN"
}

function ExitWithError {
    param ([System.String]$msg) 
    LogMessage -msg $msg -level "ERROR"
    Exit 1
}
function GetCurrentVersion {
    $pathToExe = "$global:scriptRoot\$global:serviceExecutableName"
    if (!(Test-Path -Path $pathToExe)) {
        LogMessage -msg "File '$pathToExe' does not exist" -level "WARN"
        return "0.0.0"
    }

    $versionInfo = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($pathToExe)
    $versionInstalled = $versionInfo.FileVersion
    LogMessage -msg "Version installed: $versionInstalled"
    return [System.Version]::Parse($versionInstalled).ToString(3)
}

function CreateTempFolder {
    $path = $global:tempFolder
    if (-Not (Test-Path -Path $path)) {
        New-Item -Path $path -ItemType Directory | Out-Null
        LogMessage -msg "Created temporary folder '$global:tempFolder'"
    }
}

function DownloadRelease {
    param ([System.String]$url, [System.String]$fileName) 

    $zipPath = "$global:tempFolder\$fileName"

    if (Test-Path -Path $zipPath) {
        LogMessage -msg "Latest release already downloaded to '$zipPath'"
    }
    else {
        Invoke-WebRequest -Uri $url -OutFile $zipPath    
        LogMessage -msg "Downloaded latest release to '$zipPath'"
    }
    return $zipPath
}

function ExtractRelease {
    param ([System.String]$zipPath) 

    $path = $global:tempExtractionFolder

    # remove the folder if it exists
    if (Test-Path -Path $path) {
        Remove-Item -Path $path -Recurse -Force -ErrorAction SilentlyContinue | Out-Null
    }

    Expand-Archive -Path $zipPath -DestinationPath $path
    LogMessage -msg "Release unzipped to '$global:tempExtractionFolder'"
}

# Returns the folders where the .NET runtimes may be installed, in the order the .NET host searches them.
function GetDotNetInstallFolders {
    $folders = @()
    if ($Env:DOTNET_ROOT) {
        $folders += $Env:DOTNET_ROOT
    }
    $registered = Get-ItemProperty -Path "HKLM:\SOFTWARE\dotnet\Setup\InstalledVersions\x64" -Name "InstallLocation" -ErrorAction SilentlyContinue
    if ($registered -and $registered.InstallLocation) {
        $folders += $registered.InstallLocation
    }
    $folders += "$Env:ProgramFiles\dotnet"
    return $folders | Select-Object -Unique
}

# Parses a runtime version such as "10.0.1" or "10.0.0-rc.1", ignoring any pre-release suffix.
function ParseRuntimeVersion {
    param ([System.String]$version)
    $parsed = $null
    if ([System.Version]::TryParse(($version -split '-')[0], [ref]$parsed)) {
        return $parsed
    }
    return $null
}

# Checks that every framework the new release needs (as listed in its runtimeconfig.json) is installed.
# A framework is satisfied by an installed version with the same major version that is at least the
# required version, which matches the .NET default roll-forward behaviour.
function AssertRequiredRuntimesInstalled {
    $runtimeConfigPath = "$global:tempExtractionFolder\$([System.IO.Path]::GetFileNameWithoutExtension($global:serviceExecutableName)).runtimeconfig.json"
    if (-not (Test-Path -Path $runtimeConfigPath)) {
        LogMessage -msg "Runtime configuration '$runtimeConfigPath' not found - skipping runtime check" -level "WARN"
        return
    }

    $runtimeOptions = (Get-Content -Path $runtimeConfigPath -Raw | ConvertFrom-Json).runtimeOptions
    $frameworks = @()
    if ($runtimeOptions.frameworks) { $frameworks += $runtimeOptions.frameworks }
    if ($runtimeOptions.framework) { $frameworks += $runtimeOptions.framework }

    $installFolders = GetDotNetInstallFolders
    $missing = @()

    foreach ($framework in $frameworks) {
        $required = ParseRuntimeVersion -version $framework.version
        $installed = @()
        foreach ($folder in $installFolders) {
            $frameworkFolder = Join-Path $folder "shared\$($framework.name)"
            if (Test-Path -Path $frameworkFolder) {
                $installed += Get-ChildItem -Path $frameworkFolder -Directory | ForEach-Object { ParseRuntimeVersion -version $_.Name } | Where-Object { $_ }
            }
        }

        $match = $installed | Where-Object { $_.Major -eq $required.Major -and $_ -ge $required } | Sort-Object -Descending | Select-Object -First 1
        if ($match) {
            LogMessage -msg "Required runtime $($framework.name) $($framework.version) found (installed: $match)"
        }
        else {
            $missing += "$($framework.name) $($framework.version)"
        }
    }

    if ($missing.Count -gt 0) {
        $major = (ParseRuntimeVersion -version $frameworks[0].version).Major
        throw "The new version requires runtime(s) that are not installed: $($missing -join ', '). Install the ASP.NET Core Runtime $major.0 from https://dotnet.microsoft.com/download/dotnet/$major.0 and run this script again. No changes have been made."
    }
}

function GetLatestVersion {

    # GitHub requires a User-Agent; Accept and X-GitHub-Api-Version are recommended
    $headers = @{
        'User-Agent'           = 'SftpSchedulerServiceUpdater'
        'Accept'               = 'application/vnd.github+json'
        'X-GitHub-Api-Version' = '2022-11-28'
    }

    try {
        $data = Invoke-RestMethod -Uri $global:latestVersionUrl -Headers $headers
    }
    catch {
        $response = $_.Exception.Response
        if ($response -and ($response.StatusCode -eq [System.Net.HttpStatusCode]::Forbidden -or $response.StatusCode -eq 429)) {
            # GitHub rate limit responses include X-RateLimit-Reset (Unix time, seconds)
            $reset = [string]($response.Headers['X-RateLimit-Reset'] | Select-Object -First 1)
            $resetMsg = "unknown time"
            if ($reset -match '^\d+$') {
                $resetMsg = [System.DateTimeOffset]::FromUnixTimeSeconds([long]$reset).LocalDateTime.ToString("yyyy-MM-dd HH:mm:ss")
            }
            throw "GitHub API rate limit reached (unauthenticated limit is 60 requests per hour per IP). Try again after $resetMsg."
        }
        throw
    }

    $result = [PSCustomObject]@{
        version = $data.tag_name.Trim().TrimStart('v')
        fileName = $data.assets[0].name
        downloadUrl = $data.assets[0].browser_download_url
    }    
    LogMessage -msg "Latest version available: $($result.version)"
    return $result
}

function IsLatestVersionInstalled {
    param ([System.String]$installedVersion, [System.String]$latestVersion) 

    $vInstalled = [System.Version]::Parse($installedVersion);
    $vLatest = [System.Version]::Parse($latestVersion);
    $result = ($vInstalled -eq $vLatest)

    if ($result) {
        LogMessage -msg "The latest version is already installed" -level "WARN"
    }
    return $result
}

function LogMessage {

    param ([System.String]$msg, [System.String]$level = "INFO") 

    $consoleText = "$(Get-Date) $msg"
    if ($level -eq "ERROR") {
        Write-Host $consoleText -BackgroundColor Red
    }
    elseif ($level -eq "WARN") {
        Write-Host $consoleText -ForegroundColor Yellow
    }
    else {
        Write-Host $consoleText
    }
    Add-Content -Path "$scriptRoot\updates.log" -Value "$(Get-Date)|$level|$msg"
}

function RemoveTempFolder {
    $path = $global:tempFolder
    if (Test-Path -Path $path) {
        Remove-Item -Path $path -Recurse -Force -ErrorAction SilentlyContinue | Out-Null
        LogMessage -msg "Temp folder '$path' deleted."

    }
}

function RemoveLegacyFolder {
    param ([System.String]$folder) 

    $path = "$global:scriptRoot\$folder"
    if (Test-Path -Path $path) {
        Remove-Item -Path $path -Recurse -Force -ErrorAction SilentlyContinue | Out-Null
        LogMessage -msg "Legacy folder '$path' deleted."
    }
}

function StartService {

    $service = Get-Service -Name $global:serviceName -ErrorAction SilentlyContinue
    $exePath = "$global:scriptRoot\$global:serviceExecutableName"

    if (!$service) {
        sc.exe create $global:serviceName binPath= "`"$exePath`"" DisplayName= "`"$global:serviceName`"" start= auto
        LogMessage -msg "Service '$global:serviceName' installed."
    } 

    Start-Service -Name $serviceName
    LogMessage -msg "Service '$global:serviceName' started."
}

function StopService {
    $service = Get-Service -Name $global:serviceName -ErrorAction SilentlyContinue

    if ($service) {
        if ($service.Status -ne 'Stopped') {
            LogMessage -msg "Stopping service '$global:serviceName'"

            # Windows reports the service as stopped before its process has exited and released its files,
            # so note the process id now and wait for that process to go away before touching any files.
            $processId = (Get-CimInstance -ClassName Win32_Service -Filter "Name='$global:serviceName'").ProcessId
            try {
                Stop-Service -Name $global:serviceName -Force
                LogMessage -msg "Stopped service '$global:serviceName'"
            }
            catch
            {
                $ex = $_.Exception
                throw "Failed to stop service: $($ex.Message) - make sure you are running in Administrator mode"
            }

            WaitForProcessExit -processId $processId
        } 
        else 
        {
            LogMessage -msg "Service '$global:serviceName' is already stopped."
        }
    } 
    else {
        LogMessage -msg "Service '$global:serviceName' is not installed."
    }    
}

function WaitForProcessExit {
    param ([int]$processId)

    if (-not $processId) {
        return
    }

    $process = Get-Process -Id $processId -ErrorAction SilentlyContinue
    if (-not $process) {
        return
    }

    LogMessage -msg "Waiting for the service process ($processId) to exit"
    if (-not $process.WaitForExit($global:processExitTimeoutSeconds * 1000)) {
        LogMessage -msg "Service process ($processId) did not exit within $global:processExitTimeoutSeconds seconds - ending it" -level "WARN"
        Stop-Process -Id $processId -Force
        $process.WaitForExit(10000) | Out-Null
    }
    LogMessage -msg "Service process ($processId) has exited"
}

function IsRunningAsAdministrator {
    $identity = [System.Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = New-Object System.Security.Principal.WindowsPrincipal($identity)
    return $principal.IsInRole([System.Security.Principal.WindowsBuiltInRole]::Administrator)
}

function Run {
    # Set once the installed files start changing, so a failure after that point restores the backup.
    $backupPath = $null
    $filesChanged = $false

    try {
        if (-not (IsRunningAsAdministrator)) {
            throw "This script must be run in Administrator mode (right-click PowerShell and choose 'Run as administrator')."
        }

        LogMessage -msg "----------------------------------------------------------------------"
        LogMessage -msg "Starting update initiated by user '$Env:UserName'"
        LogMessage -msg "----------------------------------------------------------------------"

        # get installed version
        $versionInstalled = GetCurrentVersion

        # get latest version - includes "version,fileName,downloadUrl"
        $latestVersionInfo = GetLatestVersion
        $versionLatest = $latestVersionInfo.version

        # if versions match - print and exit
        if (IsLatestVersionInstalled -installedVersion $versionInstalled -latestVersion $versionLatest) {
            Exit
        }

        # create temp folder for update
        CreateTempFolder

        # download latest version if it has not been downloaded already
        $zipPath = DownloadRelease -url $latestVersionInfo.downloadUrl -fileName $latestVersionInfo.fileName

        # unzip latest version
        ExtractRelease -zipPath $zipPath

        # make sure the runtimes the new version needs are installed before anything is changed
        AssertRequiredRuntimesInstalled

        # back up current service files
        $backupPath = BackupCurrent -currentVersion $versionInstalled

        # stop the service - don't uninstall it as we don't want to lose credentials
        StopService

        # delete current service files
        $filesChanged = $true
        DeleteCurrent

        # copy new service files into folder
        CopyNewVersion

        # clean up temporary folder - delete everything in it and remove the folder
        RemoveTempFolder

        # remove legacy folders if they are still hanging around
        RemoveLegacyFolder -folder "Updater"

        # install the service if it is not installed, and start it
        StartService
    }
    catch {
        $ex = $_.Exception
        LogMessage -msg "An error occurred: $($ex.Message)" -level "ERROR"

        # Don't leave a half-updated install with the service down: put the previous version back and restart it.
        if ($filesChanged -and $backupPath) {
            try {
                # the new version may have started before failing - make sure nothing holds the files
                StopService
                RestoreBackup -backupPath $backupPath
                StartService
                ExitWithError("Update failed - the previous version has been restored and restarted")
            }
            catch {
                ExitWithError("Update failed and the previous version could not be restored automatically: $($_.Exception.Message). Copy the files from '$backupPath' back into '$global:scriptRoot' (except Data) and start the '$global:serviceName' service.")
            }
        }

        ExitWithError("Update failed")
    }

}

Run