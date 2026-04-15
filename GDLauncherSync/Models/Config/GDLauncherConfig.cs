namespace GDLauncherSync.Models.Config;

public record GdLauncherConfig
{
    public string RootPath { get; init; } = @"%APPDATA%\gdlauncher_carbon";
}