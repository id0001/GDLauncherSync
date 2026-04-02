# Copilot Instructions

Follow `AGENTS.md` as the primary implementation guide for this repository.

## High-priority rules
- Keep `GDLauncherSync/Program.cs` thin; put non-trivial behavior in feature folders (`Configuration`, `Discovery`, `ConsoleUi`, `Drive`, `Archives`, `Sync`).
- Preserve sync behavior in `GDLauncherSync/Sync/SaveSyncService.cs` that compares timestamps with a small tolerance.
- Local saves are directories: zip before upload and extract after download.
- CLI/help examples should use `gdsync` (with `dotnet run --project ...` as development equivalent).
- Do not add NuGet packages beyond `Google.Apis.Drive.v3`, `DocoptNet`, and `Spectre.Console` unless explicitly requested.

## Before editing behavior
Read these files first:
- `GDLauncherSync/Program.cs`
- `GDLauncherSync/appsettings.json`
- `GDLauncherSync/Application/AppRunner.cs`
- `GDLauncherSync/Drive/GoogleDriveSaveClient.cs`
- `GDLauncherSync/Sync/SaveSyncService.cs`

## Validation after edits
From repo root run:
- `dotnet build GDLauncherSync.slnx -v minimal`
- `dotnet run --project GDLauncherSync/GDLauncherSync.csproj -- --help`
- `dotnet run --project GDLauncherSync/GDLauncherSync.csproj -- list-instances`

