# GDLauncherSync

`GDLauncherSync` is a .NET 10 console application for synchronizing Minecraft save folders from local GDLauncher instances to Google Drive and back again.
The built executable name is `gdsync`.

## What it does
- Scans the GDLauncher data folder for local instances
- Lets you choose an instance interactively with a numbered list, arrow keys, and direct number selection
- Lists remote save archives stored in Google Drive for that instance
- Synchronizes local save folders and Google Drive zip archives using the newest modification timestamp
- Downloads remote saves by unzipping them back into the local instance `saves` folder

## Product requirements
- App remains a .NET console application (`GDLauncherSync/GDLauncherSync.csproj`, target `net10.0`).
- Discover GDLauncher instances from configurable `GdLauncher.RootPath` (default `%APPDATA%\gdlauncher_carbon`).
- Let users choose instances interactively and via CLI commands.
- Synchronize saves between local instance saves and Google Drive.
- Compare local/remote save modification times to choose upload, download, or skip.
- Local saves are directories that must be zipped before upload and unzipped on download.\
- Local save directories are zipped before upload and extracted after download.
- Synchronization compares local folder timestamps against Google Drive file modified times with a small tolerance to avoid noisy re-syncs.
- If the configured GDLauncher folder does not exist, the app will simply report that no instances were found.

## Required nuget packages
- `Google.Apis.Drive.v3` for Google Drive API interactions
- `DocoptNet` for CLI parsing and help generation
- `spectre.console` for interactive console UI and prompts
No other packages must be used.

## Configuration
The app reads `GDLauncherSync/appsettings.json`.

Important settings:
- `GdLauncher.RootPath`: defaults to `%APPDATA%\gdlauncher_carbon`
- `GoogleDrive.CredentialsFilePath`: Path to OAuth2 credentials JSON file (with `client_id` and `client_secret`)
- `GoogleDrive.TokenStorePath`: Directory where OAuth2 tokens are cached; defaults to `%LOCALAPPDATA%\GDLauncherSync\tokens`
- `GoogleDrive.SavesFolderId`: Drive root folder ID or nested path; defaults to `Backups\\Minecraft\\GDLauncherSync`
- `Archives.StagingPath`: temporary folder for zip files during upload/download

### Google Drive authentication note
Google Drive operations in this tool use OAuth2 credentials from `GoogleDrive.CredentialsFilePath`.

1. Set up a Google Cloud project and create an OAuth2 desktop application credential
2. Download the credentials JSON file containing your `client_id` and `client_secret`
3. Place the credentials file path in `GoogleDrive.CredentialsFilePath` in `appsettings.json`
4. On first run, the app will open your browser to authorize access to your Google Drive
5. The OAuth2 token will be cached in `GoogleDrive.TokenStorePath` for subsequent runs

The configured Drive root folder will contain a subfolder for each GDLauncher instance ID, and each save is stored there as `<save-name>.zip`.

## Run
From the repository root:

```powershell
dotnet build GDLauncherSync.slnx -v minimal
dotnet run --project GDLauncherSync/GDLauncherSync.csproj
```

After building in Debug on Windows, the executable is typically at:

`GDLauncherSync\bin\Debug\net10.0\gdsync.exe`

## CLI commands

```powershell
gdsync --help
gdsync list-instances
gdsync sync --instance 1
gdsync list-remote --instance 1
gdsync download --instance 1 --save "My World"
```

Equivalent project-run commands:

```powershell
dotnet run --project GDLauncherSync/GDLauncherSync.csproj -- --help
dotnet run --project GDLauncherSync/GDLauncherSync.csproj -- list-instances
dotnet run --project GDLauncherSync/GDLauncherSync.csproj -- sync --instance 1
dotnet run --project GDLauncherSync/GDLauncherSync.csproj -- list-remote --instance 1
dotnet run --project GDLauncherSync/GDLauncherSync.csproj -- download --instance 1 --save "My World"
```

## Release workflow

- Use `docs/release-notes-template.md` as the notes checklist for each version.
- Use `scripts/release.ps1` to build, publish, package, and upload release assets.

Example for the next patch release:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\release.ps1 -Version v0.1.1
```

Useful dry-run options:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\release.ps1 -Version v0.1.1 -SkipUpload
powershell -ExecutionPolicy Bypass -File .\scripts\release.ps1 -Version v0.1.1 -SkipPublish -SkipUpload
```

## Notes
- Interactive mode is sync-focused; use CLI commands for `list-remote` and `download`.

## Instructions for testing
Run the following test commands to verify functionality after every build:
- gdsync --help
- gdsync list-instances
- gdsync sync --instance 1
