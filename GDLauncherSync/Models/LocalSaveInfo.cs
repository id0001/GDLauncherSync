namespace GDLauncherSync.Models;
public sealed record LocalSaveInfo(
    string Name,
    string DirectoryPath,
    DateTimeOffset LastModifiedUtc);
