# AGENTS Guide for GDLauncherSync

## Purpose and Scope
- `GDLauncherSync` is a .NET 10 CLI that syncs Minecraft save folders between local GDLauncher instances and Google Drive zip files.
- Entry point is `GDLauncherSync/Program.cs`; executable name is `gdsync` (see `GDLauncherSync/GDLauncherSync.csproj`).

## Architecture at a Glance
- **CLI parse layer**: `GDLauncherSync/CommandLineParser.cs` + embedded usage text in `GDLauncherSync/Resources/docopt.txt` (`docopt.net`).
- **Command layer**: `GDLauncherSync/Commands/*.cs` maps user intent to orchestration (`list`, `sync`, interactive default).
- **Service boundaries**:
  - `GDLauncherSync/Services/LocalDriveService.cs` handles filesystem discovery + zip pack/unpack.
  - `GDLauncherSync/Services/GoogleDriveService.cs` handles OAuth + Google Drive folder/file operations.
- **Domain models**: `GDLauncherSync/Models/Instance.cs`, `GDLauncherSync/Models/Save.cs`, `GDLauncherSync/Models/DateTimeUtc.cs`.

## Core Data Flow (Sync)
- `Program.cs` -> `CommandLineParser.ParseAsync(args)` -> `Command.InvokeAsync()`.
- `SyncCommand`/`InteractiveSyncCommand` load config via `AppSettings.LoadAsync()`, then create `LocalDriveService` and `GoogleDriveService`.
- Shared merge logic lives in `Command.SynchronizeAsync(...)` (`GDLauncherSync/Commands/Command.cs`).
- Saves are matched by case-insensitive name; union of local/remote names determines actions.

## Project-Specific Rules You Must Preserve
- Conflict resolution is timestamp-based with a 5-second tolerance (`Command.cs`, `DateTimeUtc.IsGreaterWithTolerance/IsLessWithTolerance`).
- Upload path: local folder -> `LocalDriveService.PackAsync` -> `GoogleDriveService.UploadAsync` (`<save>.zip`).
- Download path: `GoogleDriveService.DownloadAsync` -> `LocalDriveService.UnpackAsync`; unpack then sets folder `LastWriteTimeUtc` to remote modified time.
- Remote instance folder is keyed by instance name; created on demand (`GetOrCreateInstanceFolderId`).
- App config file auto-creates if missing (`AppSettings.EnsureAppSettingsExistsAsync`).
- `appsettings.json` must be resolved from the executable directory (`Path.Combine(AppContext.BaseDirectory, "appsettings.json")`), not the process working directory.

## Configuration and External Integrations
- Runtime config path is executable-relative via `AppContext.BaseDirectory` (file name: `appsettings.json`).
- Environment variables in paths are expected and expanded in services (e.g., `%APPDATA%`, `%USERPROFILE%`).
- Google auth uses OAuth desktop flow and local token cache (`GoogleDriveService.CreateAsync`, `GoogleWebAuthorizationBroker`).
- Key dependencies: `docopt.net`, `Spectre.Console`, `Google.Apis.Drive.v3` (`GDLauncherSync/GDLauncherSync.csproj`).

## Developer Workflows
- Build: `dotnet build GDLauncherSync.slnx -v minimal`.
- Run CLI from source: `dotnet run --project GDLauncherSync/GDLauncherSync.csproj -- <args>`.
- Help/usage behavior is driven by `Resources/docopt.txt`; update both parser expectations and usage text together.
- Debug errors show full exception only in `DEBUG`; release path prints message (`Program.cs`).

## Release process
- Release automation is in `scripts/release.ps1` (build, publish FDD + self-contained, zip, optional GitHub release upload via `gh.exe`).
- Always commit and push all remaining changes before running release script.
- Always update the version in `GDLauncherSync/GDLauncherSync.csproj` before running release script if it has not changed yet.
- For small changes increase the patch version (e.g., 1.0.0 -> 1.0.1); 
- For larger changes change minor version (e.g., 1.0.0 -> 1.1.0). When changing the minor version, also set the patch version to 0 (e.g., 1.0.1 -> 1.1.0).
- Major version bumps are not allowed unless done by a human.

## Conventions and Editing Notes for Agents
- Keep command classes thin; put cross-command sync behavior in `Command`/services, not duplicated in individual commands.
- Preserve Spectre console UX patterns (`AnsiConsole.MarkupLine`, custom `AnsiConsole.ListPrompt` in `Extensions/AnsiConsoleExtensions.ListPrompt.cs`).
- Preserve UTC semantics through `DateTimeUtc`; avoid introducing local-time comparisons.
- There is currently no test project in the repository; validate behavior with targeted CLI runs when changing sync logic.

## Coding conventions
- Follow existing C# conventions as seen in the codebase (PascalCase for methods/properties, camelCase for local variables).
- Use async/await patterns consistently for all I/O operations.
- Preserve the structure of the project with clear separation of concerns (commands, services, models).
- Use C# 14/.NET 10 features where appropriate, but maintain readability and simplicity.
- Prefer record types for simple data models (e.g., `Instance`, `Save`, `DateTimeUtc`) to leverage immutability and value semantics.
- Keep methods focused and concise; if a method exceeds ~20 lines, consider refactoring into smaller helper methods.
- Use expression methods for simple one-liners where it enhances readability (e.g., `public bool IsGreaterWithTolerance(DateTimeUtc other, TimeSpan tolerance) => ...`).
- Use expression methods for simple getter properties in models (e.g., `public string ZipFileName => $"{Name}.zip";` in `Save`).
- Use `var` for local variable declarations when the type is clear from the right-hand side (e.g., `var instanceFolderId = await GetOrCreateInstanceFolderId(instance.Name);`).