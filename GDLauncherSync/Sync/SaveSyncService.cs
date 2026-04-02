using GDLauncherSync.Archives;
using GDLauncherSync.Discovery;
using GDLauncherSync.Drive;
using GDLauncherSync.Models;
namespace GDLauncherSync.Sync;
public sealed class SaveSyncService
{
    private static readonly TimeSpan TimestampTolerance = TimeSpan.FromSeconds(2);
    private readonly InstanceDiscoveryService _instanceDiscoveryService;
    private readonly ZipArchiveService _zipArchiveService;
    private readonly IDriveSaveClient _driveSaveClient;
    public SaveSyncService(
        InstanceDiscoveryService instanceDiscoveryService,
        ZipArchiveService zipArchiveService,
        IDriveSaveClient driveSaveClient)
    {
        _instanceDiscoveryService = instanceDiscoveryService;
        _zipArchiveService = zipArchiveService;
        _driveSaveClient = driveSaveClient;
    }
    public Task<IReadOnlyList<RemoteSaveArchive>> ListRemoteSavesAsync(GdLauncherInstance instance, CancellationToken cancellationToken)
    {
        return _driveSaveClient.ListSaveArchivesAsync(instance, cancellationToken);
    }
    public async Task<SyncSummary> SynchronizeAsync(GdLauncherInstance instance, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(instance.SavesPath);
        var writeTargetValidated = false;
        var localSaves = _instanceDiscoveryService.GetLocalSaves(instance)
            .ToDictionary(save => save.Name, StringComparer.OrdinalIgnoreCase);
        var remoteSaves = (await _driveSaveClient.ListSaveArchivesAsync(instance, cancellationToken))
            .ToDictionary(save => save.SaveName, StringComparer.OrdinalIgnoreCase);
        var saveNames = new HashSet<string>(localSaves.Keys, StringComparer.OrdinalIgnoreCase);
        saveNames.UnionWith(remoteSaves.Keys);
        var results = new List<SyncItemResult>();
        foreach (var saveName in saveNames.OrderBy(name => name, StringComparer.OrdinalIgnoreCase))
        {
            localSaves.TryGetValue(saveName, out var localSave);
            remoteSaves.TryGetValue(saveName, out var remoteSave);
            if (localSave is not null && remoteSave is null)
            {
                await EnsureWriteTargetValidatedAsync();
                await UploadAsync(instance, localSave, results, cancellationToken);
                continue;
            }
            if (localSave is null && remoteSave is not null)
            {
                await DownloadAsync(instance, remoteSave, results, cancellationToken);
                continue;
            }
            if (localSave is null || remoteSave is null)
            {
                continue;
            }
            if (localSave.LastModifiedUtc > remoteSave.ModifiedTimeUtc.Add(TimestampTolerance))
            {
                await EnsureWriteTargetValidatedAsync();
                await UploadAsync(instance, localSave, results, cancellationToken);
            }
            else if (remoteSave.ModifiedTimeUtc > localSave.LastModifiedUtc.Add(TimestampTolerance))
            {
                await DownloadAsync(instance, remoteSave, results, cancellationToken);
            }
            else
            {
                results.Add(new SyncItemResult(saveName, SyncOutcome.Skipped, "Local and Google Drive copies are already in sync."));
            }
        }
        return new SyncSummary(results);

        async Task EnsureWriteTargetValidatedAsync()
        {
            if (writeTargetValidated)
            {
                return;
            }

            await _driveSaveClient.EnsureWriteTargetAccessibleAsync(cancellationToken);
            writeTargetValidated = true;
        }
    }
    public async Task<SyncItemResult> DownloadRemoteSaveAsync(GdLauncherInstance instance, RemoteSaveArchive remoteSave, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(instance.SavesPath);
        var results = new List<SyncItemResult>();
        await DownloadAsync(instance, remoteSave, results, cancellationToken);
        return results.Single();
    }
    private async Task UploadAsync(GdLauncherInstance instance, LocalSaveInfo localSave, ICollection<SyncItemResult> results, CancellationToken cancellationToken)
    {
        var archivePath = _zipArchiveService.CreateArchive(localSave);
        try
        {
            await _driveSaveClient.UploadSaveArchiveAsync(instance, localSave, archivePath, cancellationToken);
            results.Add(new SyncItemResult(localSave.Name, SyncOutcome.Uploaded, "Uploaded newer local save to Google Drive."));
        }
        catch (Exception exception)
        {
            results.Add(CreateTransferErrorResult(localSave.Name, "upload", exception));
        }
        finally
        {
            if (File.Exists(archivePath))
            {
                File.Delete(archivePath);
            }
        }
    }
    private async Task DownloadAsync(GdLauncherInstance instance, RemoteSaveArchive remoteSave, ICollection<SyncItemResult> results, CancellationToken cancellationToken)
    {
        var archivePath = _zipArchiveService.CreateTemporaryArchivePath(remoteSave.SaveName);
        try
        {
            await _driveSaveClient.DownloadSaveArchiveAsync(remoteSave, archivePath, cancellationToken);
            var destinationDirectory = Path.Combine(instance.SavesPath, remoteSave.SaveName);
            _zipArchiveService.ExtractArchive(archivePath, destinationDirectory, remoteSave.ModifiedTimeUtc);
            results.Add(new SyncItemResult(remoteSave.SaveName, SyncOutcome.Downloaded, "Downloaded newer Google Drive save to the local instance."));
        }
        catch (Exception exception)
        {
            results.Add(CreateTransferErrorResult(remoteSave.SaveName, "download", exception));
        }
        finally
        {
            if (File.Exists(archivePath))
            {
                File.Delete(archivePath);
            }
        }
    }

    private static SyncItemResult CreateTransferErrorResult(string saveName, string operation, Exception exception)
    {
        return new SyncItemResult(
            saveName,
            SyncOutcome.Skipped,
            $"Failed to {operation} save: {exception.Message}");
    }
}
