namespace GDLauncherSync.Models;
public sealed record GdLauncherInstance(
    string Id,
    string Name,
    string InstancePath,
    string SavesPath);
