namespace GDLauncherSync.Configuration;

public sealed class AppConfig
{
    public GdLauncherOptions GdLauncher { get; set; } = new();

    public GoogleDriveOptions GoogleDrive { get; set; } = new();

    public ArchiveOptions Archives { get; set; } = new();

    public static AppConfig CreateDefault() => new();
}

public sealed class GdLauncherOptions
{
    public string RootPath { get; set; } = "%APPDATA%\\gdlauncher_carbon";
}

public sealed class GoogleDriveOptions
{
    public string CredentialsFilePath { get; set; } = string.Empty;

    public string TokenStorePath { get; set; } = "%LOCALAPPDATA%\\GDLauncherSync\\tokens";

    public string SavesFolderId { get; set; } = string.Empty;

    public string ApplicationName { get; set; } = "GDLauncherSync";
}

public sealed class ArchiveOptions
{
    public string StagingPath { get; set; } = "%TEMP%\\GDLauncherSync\\archives";
}

