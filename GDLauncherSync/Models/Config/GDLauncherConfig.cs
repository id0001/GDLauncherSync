namespace GDLauncherSync.Models.Config;

public record GDLauncherConfig
{
    public string RootPath { get; init; } = @"%APPDATA%\gdlauncher_carbon";
}
