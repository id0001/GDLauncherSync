using GDLauncherSync.Models;
namespace GDLauncherSync.Drive;
public interface IDriveSaveClient
{
    bool HasReadAccessConfigured { get; }
    bool HasWriteAccessConfigured { get; }
    Task EnsureWriteTargetAccessibleAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<RemoteSaveArchive>> ListSaveArchivesAsync(GdLauncherInstance instance, CancellationToken cancellationToken);
    Task UploadSaveArchiveAsync(GdLauncherInstance instance, LocalSaveInfo localSave, string archivePath, CancellationToken cancellationToken);
    Task DownloadSaveArchiveAsync(RemoteSaveArchive archive, string destinationArchivePath, CancellationToken cancellationToken);
}
