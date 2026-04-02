# AGENTS.md

## Snapshot
- Repository root contains one solution file, `GDLauncherSync.slnx`, with one executable project: `GDLauncherSync/GDLauncherSync.csproj`.
- The app is a `.NET 10` console sync tool for GDLauncher Minecraft saves and Google Drive. Entry starts in `GDLauncherSync/Program.cs`, which wires config loading, local discovery, Drive access, sync logic, and the interactive console UI.
- Root docs now include `README.md` and this `AGENTS.md`. There are still no other AI-rule files from the standard search patterns.

## Architecture and boundaries
- Keep `Program.cs` thin. The actual behavior is split across focused folders:
  - `Configuration/` loads and normalizes `appsettings.json`
  - `Discovery/` finds GDLauncher instances and local save folders
  - `ConsoleUi/` handles command parsing and the numbered-list arrow/number selector for interactive mode
  - `Drive/` wraps Google Drive auth and file/folder operations
  - `Archives/` zips local save folders and extracts downloaded archives
  - `Sync/` compares modification timestamps and decides upload/download/skip
- Remote storage is organized as: configured Drive root folder ID → per-instance subfolder named from local instance ID → one `<save-name>.zip` per world.
- There is no database, background worker, or web API. All workflows are synchronous console commands over the local filesystem plus Google Drive.

## Build and run workflow
- Verified build from repo root:
  - `dotnet build GDLauncherSync.slnx -v minimal`
- Typical runs from repo root:
  - `dotnet run --project GDLauncherSync/GDLauncherSync.csproj`
  - `dotnet run --project GDLauncherSync/GDLauncherSync.csproj -- --help`
  - `dotnet run --project GDLauncherSync/GDLauncherSync.csproj -- list-instances`
- Built executable name is `gdsync` (for example: `GDLauncherSync\\bin\\Debug\\net10.0\\gdsync.exe` on Windows debug builds).
- `appsettings.json` and `appsettings.sample.json` are copied to output; runtime config is loaded from the current directory or executable directory.
- No `global.json` is present, so the active local SDK controls builds.
- No test project exists yet.

## Project-specific conventions
- Preserve `ImplicitUsings` and nullable reference types from `GDLauncherSync/GDLauncherSync.csproj`.
- This repo uses top-level statements in `Program.cs`, but all non-trivial logic should live in small classes under the feature folders above.
- Prefer discoverable CLI + interactive behavior together. Example: `CommandLineOptions` supports automation-friendly commands, while `ConsoleMenu` implements the arrow-key and numeric selector.
- Interactive mode is sync-focused; advanced remote browsing/downloading stays available through CLI commands.
- Save sync compares timestamps with a small tolerance in `Sync/SaveSyncService.cs`; do not replace that with naive exact timestamp equality.
- Local saves are directories, not files. Uploads must zip them first and downloads must extract them back into the instance `saves` folder.

## Integration points and dependencies
- NuGet packages currently in use:
  - `Google.Apis.Drive.v3` for Drive file operations
  - `DocoptNet` for command parsing and help text
  - `Spectre.Console` for interactive CLI UI
- Config lives in `GDLauncherSync/appsettings.json`:
  - `GdLauncher.RootPath` defaults to `%APPDATA%\gdlauncher_carbon`
  - `GoogleDrive.SavesFolderId` defaults to `Backups\\Minecraft\\GDLauncherSync` and is resolved as a Drive folder ID or nested path
  - `GoogleDrive.CredentialsFilePath` is the OAuth2 credentials JSON path (contains `client_id` and `client_secret`)
  - `GoogleDrive.TokenStorePath` defaults to `%LOCALAPPDATA%\GDLauncherSync\tokens` and stores cached OAuth2 tokens
- `Drive/DriveClientFactory.cs` uses `GoogleWebAuthorizationBroker` for OAuth2 authentication. If you change Drive auth behavior, update `README.md` and this file.

## Practical guidance for coding agents
- Read these files before changing behavior: `GDLauncherSync/Program.cs`, `GDLauncherSync/appsettings.json`, `GDLauncherSync/Application/AppRunner.cs`, `GDLauncherSync/Drive/GoogleDriveSaveClient.cs`, and `GDLauncherSync/Sync/SaveSyncService.cs`.
- For new features, extend the existing folders instead of collapsing logic back into `Program.cs`.
- When changing sync rules, verify both local-only and remote-only cases, plus a timestamp conflict where the newer side should win.
- After edits, run the build command above and at least one `dotnet run ... -- --help` or `list-instances` command from the repo root.
- For release/docs examples, prefer `gdsync --help`, `gdsync list-instances`, and keep `dotnet run --project ...` examples as equivalent development invocations.

## Coding style and conventions
- Follow standard C# conventions for naming, formatting, and file organization.
- Use `var` when the type is obvious from the right-hand side, but prefer explicit types when it improves readability.
- Keep methods focused and under ~20 lines when possible. If a method grows too large, consider extracting helper methods or classes.
- Use `async/await` for any I/O-bound operations, especially when interacting with Google Drive APIs, to keep the UI responsive and avoid blocking the main thread.
- Handle exceptions gracefully, especially around file I/O and network operations. Log errors to the console with clear messages to help users understand what went wrong and how to fix it.
- Use record types for simple data structures that primarily hold data, such as configuration settings or file metadata. This can improve readability and reduce boilerplate code.
- When working with file paths, use `Path.Combine` and other `System.IO` utilities to ensure cross-platform compatibility and avoid issues with path separators.