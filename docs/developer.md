SftpScheduler - Developer Guide
==================

SftpScheduler is built with ASP.NET Core 10.0, [Quartz.NET](https://www.quartz-scheduler.net/), [WinSCP](https://winscp.net/), SQLite, Vue.js and AdminLTE.

# Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Node.js](https://nodejs.org/) and terser (`npm install -g terser`), for minifying JavaScript

# Building, Testing and Running

```
# build
dotnet build source/SftpScheduler.slnx

# run tests
dotnet test source/SftpScheduler.slnx

# run locally - browse to http://localhost:8642 (admin / admin)
dotnet run --project source/SftpSchedulerService/SftpSchedulerService.csproj
```

# Project Structure

| **Project**                        | **Purpose** |
| -                                  | -           |
| `SftpSchedulerService`             | ASP.NET Core host: controllers, Razor views and `wwwroot` |
| `SftpScheduler.BLL`                | Business logic: commands, services, jobs, repositories and data access |
| `SftpScheduler.Common`             | Cross-cutting utilities: IO, HTTP and diagnostics |
| `*.Tests`                          | Unit tests (NSubstitute is used for mocking) |
| `SftpScheduler.BLL.Tests.Builders` | Builders for test data |

Application data is stored in `Data\SftpScheduler.db` (accessed via Dapper), and Quartz job persistence in `Data\SftpScheduler_Quartz.db`.

# Minifying JavaScript

The `.min.js` files under `source/SftpSchedulerService/wwwroot/js` are committed, and production serves them instead of the source files.  Whenever you change a source `.js` file listed in `source/SftpSchedulerService/bundleconfig.json`, regenerate its `.min.js` file, e.g.

```
cd source/SftpSchedulerService/wwwroot/js
terser models/settings.js -c -m -o models/settings.min.js
node --check models/settings.min.js
```

A stale `.min.js` file will silently break features in production.

# Creating a Release

1. Run `deployment\build.ps1`, which prompts for a version number (format `1.2.3`), updates the version in the source files, builds a release version and produces `SftpScheduler_v{version}.zip`.
2. Create a new GitHub release and attach the zip file.  The tag name **must** be in the format `v<Version>`, e.g. `v2.3.0` - this is used by the update checker.
