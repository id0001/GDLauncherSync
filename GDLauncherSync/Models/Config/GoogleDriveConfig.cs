namespace GDLauncherSync.Models.Config;

public record GoogleDriveConfig
{
    public string CredentialsFilePath { get; init; } = @"%USERPROFILE%\client_secrets.json";
    public string SavesFolderId { get; init; } = string.Empty;
    public string TokenStorePath { get; init; } = @"%APPDATA%\GDLauncherSync\tokens";
}