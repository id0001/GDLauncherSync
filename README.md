# GDLauncherSync

`GDLauncherSync` is a .NET 10 console application for synchronizing Minecraft save folders from local GDLauncher instances to Google Drive and back again.
The built executable name is `gdsync`.

## What it does
- Scans the GDLauncher data folder for local instances
- Lets you choose an instance interactively with a numbered list, arrow keys, and direct number selection
- Lists remote instances on Google Drive
- Lists local instances 
- Synchronizes local save folders and Google Drive zip archives using the latest modification date
- Uploads saves by zipping the folder and uploading it to Google Drive
- Downloads remote saves from Google Drive and unzips them back into the local instance `saves` folder

## Configuration
The app reads `GDLauncherSync/appsettings.json`.

Important settings:
- `GdLauncher.RootPath`: defaults to `%APPDATA%\gdlauncher_carbon`
- `GoogleDrive.CredentialsFilePath`: Path to OAuth2 credentials JSON file (with `client_id` and `client_secret`)
- `GoogleDrive.TokenStorePath`: Directory where OAuth2 tokens are cached; defaults to `%LOCALAPPDATA%\GDLauncherSync\tokens`
- `GoogleDrive.SavesFolderId`: Drive root folder ID or nested path;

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
gdsync list
gdsync list local
gdsync list remote
gdsync sync "My instance name"
gdsync --log sync "My instance name"
```

Equivalent project-run commands:

```powershell
dotnet run --project GDLauncherSync/GDLauncherSync.csproj -- --help
dotnet run --project GDLauncherSync/GDLauncherSync.csproj -- list
dotnet run --project GDLauncherSync/GDLauncherSync.csproj -- list local
dotnet run --project GDLauncherSync/GDLauncherSync.csproj -- list remote
dotnet run --project GDLauncherSync/GDLauncherSync.csproj -- sync "My instance name"
```

Pass `--log` to any command (or the interactive mode) to also write console output and errors to a timestamped `.log` file in the system temp directory under `gdsync`.

## Release workflow

- Use `docs/release-notes-template.md` as the notes checklist for each version.
- Bump `<Version>` in `GDLauncherSync/GDLauncherSync.csproj` before cutting a release.
- Use `scripts/release.ps1` to build, publish, package, and upload release assets using that project version.

Example for the next patch release:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\release.ps1
```

Useful dry-run options:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\release.ps1 -SkipUpload
powershell -ExecutionPolicy Bypass -File .\scripts\release.ps1 -SkipPublish -SkipUpload
```

## Notes
- Interactive mode is sync-focused; use CLI commands for `list`.
