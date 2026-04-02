namespace GDLauncherSync.Models;
public sealed record RemoteSaveArchive(
    string SaveName,
    string FileId,
    string FileName,
    DateTimeOffset ModifiedTimeUtc,
    long? SizeBytes);
