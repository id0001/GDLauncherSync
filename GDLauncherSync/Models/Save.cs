namespace GDLauncherSync.Models;

public abstract record Save(string Name, DateTimeUtc LastModified);

public sealed record RemoteSaveArchive(string Id, string Name, DateTimeUtc LastModified, long Size)
    : Save(Name, LastModified);

public record LocalSaveFolder(string Path, string Name, DateTimeUtc LastModified) : Save(Name, LastModified);