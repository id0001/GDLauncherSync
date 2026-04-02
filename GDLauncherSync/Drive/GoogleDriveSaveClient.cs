using Google;
using Google.Apis.Drive.v3;
using Google.Apis.Upload;
using GDLauncherSync.Configuration;
using GDLauncherSync.Models;

namespace GDLauncherSync.Drive;

public sealed class GoogleDriveSaveClient : IDriveSaveClient
{
    private readonly GoogleDriveOptions _options;
    private readonly DriveClientFactory _driveClientFactory;

    public GoogleDriveSaveClient(GoogleDriveOptions options)
    {
        _options = options;
        _driveClientFactory = new DriveClientFactory(options);
    }

    public bool HasReadAccessConfigured => HasDriveConfiguration();

    public bool HasWriteAccessConfigured => HasDriveConfiguration();

    public async Task EnsureWriteTargetAccessibleAsync(CancellationToken cancellationToken)
    {
        EnsureWriteConfiguration();

        var driveService = await _driveClientFactory.CreateAsync(cancellationToken);
        var rootFolderId = await GetConfiguredRootFolderIdAsync(driveService, createIfMissing: true, cancellationToken)
            ?? throw new InvalidOperationException("Unable to resolve the configured Google Drive root folder.");

        await ValidateWriteCapabilitiesAsync(driveService, rootFolderId, cancellationToken);
        await ValidateBinaryUploadAsync(driveService, rootFolderId, cancellationToken);

        string? probeFolderId = null;
        try
        {
            var metadata = new Google.Apis.Drive.v3.Data.File
            {
                Name = $".gdls-write-check-{Guid.NewGuid():N}",
                MimeType = "application/vnd.google-apps.folder",
                Parents = [rootFolderId]
            };

            var createRequest = driveService.Files.Create(metadata);
            createRequest.Fields = "id";
            createRequest.SupportsAllDrives = true;
            var created = await createRequest.ExecuteAsync(cancellationToken);
            probeFolderId = created.Id;
        }
        catch (GoogleApiException exception)
        {
            throw CreateDriveOperationException("validate write access", exception);
        }
        finally
        {
            if (!string.IsNullOrWhiteSpace(probeFolderId))
            {
                try
                {
                    var deleteRequest = driveService.Files.Delete(probeFolderId);
                    deleteRequest.SupportsAllDrives = true;
                    await deleteRequest.ExecuteAsync(cancellationToken);
                }
                catch
                {
                    // Non-fatal cleanup failure for probe folder.
                }
            }
        }
    }

    public async Task<IReadOnlyList<RemoteSaveArchive>> ListSaveArchivesAsync(
        GdLauncherInstance instance,
        CancellationToken cancellationToken)
    {
        EnsureReadConfiguration();

        var driveService = await _driveClientFactory.CreateAsync(cancellationToken);
        var rootFolderId = await GetConfiguredRootFolderIdAsync(driveService, createIfMissing: false, cancellationToken);
        if (rootFolderId is null)
        {
            return [];
        }

        var instanceFolderId = await FindInstanceFolderIdAsync(driveService, rootFolderId, instance, cancellationToken);
        if (instanceFolderId is null)
        {
            return [];
        }

        var results = new List<RemoteSaveArchive>();
        string? pageToken = null;

        do
        {
            var request = driveService.Files.List();
            request.Q = $"trashed = false and '{EscapeQueryValue(instanceFolderId)}' in parents";
            request.Fields = "nextPageToken, files(id, name, modifiedTime, size)";
            request.PageToken = pageToken;
            request.PageSize = 100;
            request.SupportsAllDrives = true;
            request.IncludeItemsFromAllDrives = true;

            var response = await request.ExecuteAsync(cancellationToken);
            foreach (var file in (response.Files ?? []).Where(static file => file.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)))
            {
                results.Add(new RemoteSaveArchive(
                    Path.GetFileNameWithoutExtension(file.Name),
                    file.Id,
                    file.Name,
                    file.ModifiedTimeDateTimeOffset ?? DateTimeOffset.MinValue,
                    file.Size));
            }

            pageToken = response.NextPageToken;
        }
        while (!string.IsNullOrWhiteSpace(pageToken));

        return results
            .OrderBy(item => item.SaveName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task UploadSaveArchiveAsync(
        GdLauncherInstance instance,
        LocalSaveInfo localSave,
        string archivePath,
        CancellationToken cancellationToken)
    {
        EnsureWriteConfiguration();
        if (!File.Exists(archivePath))
        {
            throw new FileNotFoundException("The local archive to upload was not found.", archivePath);
        }

        var driveService = await _driveClientFactory.CreateAsync(cancellationToken);
        var rootFolderId = await GetConfiguredRootFolderIdAsync(driveService, createIfMissing: true, cancellationToken)
            ?? throw new InvalidOperationException("Unable to resolve the configured Google Drive root folder.");
        var instanceFolderId = await GetOrCreateInstanceFolderIdAsync(driveService, rootFolderId, instance, cancellationToken);
        var remoteFileName = GetArchiveFileName(localSave.Name);
        var existingFileId = await FindFileIdAsync(driveService, instanceFolderId, remoteFileName, cancellationToken);

        await using var stream = File.OpenRead(archivePath);
        var createMetadata = new Google.Apis.Drive.v3.Data.File
        {
            Name = remoteFileName,
            Parents = [instanceFolderId],
            ModifiedTimeDateTimeOffset = localSave.LastModifiedUtc
        };

        try
        {
            if (existingFileId is null)
            {
                var createRequest = driveService.Files.Create(createMetadata, stream, "application/zip");
                createRequest.Fields = "id, modifiedTime";
                createRequest.SupportsAllDrives = true;
                var progress = await createRequest.UploadAsync(cancellationToken);
                EnsureUploadSucceeded(progress, "create", remoteFileName);
            }
            else
            {
                var updateMetadata = new Google.Apis.Drive.v3.Data.File
                {
                    Name = remoteFileName,
                    ModifiedTimeDateTimeOffset = localSave.LastModifiedUtc,
                    Parents = null
                };

                var updateRequest = driveService.Files.Update(updateMetadata, existingFileId, stream, "application/zip");
                updateRequest.Fields = "id, modifiedTime";
                updateRequest.SupportsAllDrives = true;
                var progress = await updateRequest.UploadAsync(cancellationToken);
                EnsureUploadSucceeded(progress, "update", remoteFileName);
            }
        }
        catch (GoogleApiException exception)
        {
            throw CreateDriveOperationException("upload", exception);
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException($"Google Drive upload failed: {exception.Message}", exception);
        }
    }

    public async Task DownloadSaveArchiveAsync(
        RemoteSaveArchive archive,
        string destinationArchivePath,
        CancellationToken cancellationToken)
    {
        EnsureReadConfiguration();

        var driveService = await _driveClientFactory.CreateAsync(cancellationToken);
        await using var stream = File.Create(destinationArchivePath);

        try
        {
            var request = driveService.Files.Get(archive.FileId);
            request.SupportsAllDrives = true;
            await request.DownloadAsync(stream, cancellationToken);
            await stream.FlushAsync(cancellationToken);
            File.SetLastWriteTimeUtc(destinationArchivePath, archive.ModifiedTimeUtc.UtcDateTime);
        }
        catch (GoogleApiException exception)
        {
            throw CreateDriveOperationException("download", exception);
        }
    }

    private async Task<string?> FindInstanceFolderIdAsync(
        DriveService driveService,
        string rootFolderId,
        GdLauncherInstance instance,
        CancellationToken cancellationToken)
    {
        return await FindFolderIdAsync(driveService, rootFolderId, instance.Id, cancellationToken);
    }

    private async Task<string> GetOrCreateInstanceFolderIdAsync(
        DriveService driveService,
        string rootFolderId,
        GdLauncherInstance instance,
        CancellationToken cancellationToken)
    {
        var existingFolderId = await FindInstanceFolderIdAsync(driveService, rootFolderId, instance, cancellationToken);
        if (!string.IsNullOrWhiteSpace(existingFolderId))
        {
            return existingFolderId;
        }

        return await CreateFolderAsync(driveService, rootFolderId, instance.Id, cancellationToken);
    }

    private async Task<string?> GetConfiguredRootFolderIdAsync(
        DriveService driveService,
        bool createIfMissing,
        CancellationToken cancellationToken)
    {
        var configuredValue = _options.SavesFolderId.Trim();
        if (!IsFolderPath(configuredValue))
        {
            return configuredValue;
        }

        var segments = configuredValue
            .Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var currentFolderId = "root";
        foreach (var segment in segments)
        {
            var childFolderId = await FindFolderIdAsync(driveService, currentFolderId, segment, cancellationToken);
            if (childFolderId is null)
            {
                if (!createIfMissing)
                {
                    return null;
                }

                childFolderId = await CreateFolderAsync(driveService, currentFolderId, segment, cancellationToken);
            }

            currentFolderId = childFolderId;
        }

        return currentFolderId;
    }

    private static bool IsFolderPath(string value) => value.Contains('\\') || value.Contains('/');

    private static async Task<string> CreateFolderAsync(
        DriveService driveService,
        string parentId,
        string folderName,
        CancellationToken cancellationToken)
    {
        var metadata = new Google.Apis.Drive.v3.Data.File
        {
            Name = folderName,
            MimeType = "application/vnd.google-apps.folder",
            Parents = [parentId]
        };

        var request = driveService.Files.Create(metadata);
        request.Fields = "id";
        request.SupportsAllDrives = true;
        var created = await request.ExecuteAsync(cancellationToken);
        return created.Id;
    }

    private static async Task<string?> FindFolderIdAsync(
        DriveService driveService,
        string parentId,
        string folderName,
        CancellationToken cancellationToken)
    {
        var request = driveService.Files.List();
        request.Q = $"trashed = false and mimeType = 'application/vnd.google-apps.folder' and '{EscapeQueryValue(parentId)}' in parents and name = '{EscapeQueryValue(folderName)}'";
        request.Fields = "files(id, name)";
        request.PageSize = 1;
        request.SupportsAllDrives = true;
        request.IncludeItemsFromAllDrives = true;

        var response = await request.ExecuteAsync(cancellationToken);
        return (response.Files ?? []).FirstOrDefault()?.Id;
    }

    private static async Task<string?> FindFileIdAsync(
        DriveService driveService,
        string parentId,
        string fileName,
        CancellationToken cancellationToken)
    {
        var request = driveService.Files.List();
        request.Q = $"trashed = false and '{EscapeQueryValue(parentId)}' in parents and name = '{EscapeQueryValue(fileName)}'";
        request.Fields = "files(id, name)";
        request.PageSize = 1;
        request.SupportsAllDrives = true;
        request.IncludeItemsFromAllDrives = true;

        var response = await request.ExecuteAsync(cancellationToken);
        return (response.Files ?? []).FirstOrDefault()?.Id;
    }

    private static string GetArchiveFileName(string saveName) => $"{saveName}.zip";

    private static string EscapeQueryValue(string value) => value.Replace("'", "\\'");

    private async Task ValidateWriteCapabilitiesAsync(DriveService driveService, string folderId, CancellationToken cancellationToken)
    {
        var getRequest = driveService.Files.Get(folderId);
        getRequest.Fields = "id, name, driveId, trashed, capabilities(canAddChildren)";
        getRequest.SupportsAllDrives = true;

        Google.Apis.Drive.v3.Data.File folder;
        try
        {
            folder = await getRequest.ExecuteAsync(cancellationToken);
        }
        catch (GoogleApiException exception)
        {
            throw CreateDriveOperationException("validate write access", exception);
        }

        if (folder.Trashed == true)
        {
            throw new InvalidOperationException(
                "Google Drive folder is in the trash. " +
                "Restore the folder from the trash or update GoogleDrive:SavesFolderId in appsettings.json to point to a valid folder.");
        }

        if (folder.Capabilities?.CanAddChildren is false)
        {
            throw new InvalidOperationException(
                "Google Drive folder is not writable. " +
                "Verify your OAuth2 account has write access to GoogleDrive:SavesFolderId.");
        }
    }

    private static async Task ValidateBinaryUploadAsync(DriveService driveService, string folderId, CancellationToken cancellationToken)
    {
        var probeName = $".gdls-upload-check-{Guid.NewGuid():N}.txt";
        var probeBytes = System.Text.Encoding.UTF8.GetBytes("gdls");
        string? probeFileId = null;

        try
        {
            await using var stream = new MemoryStream(probeBytes);
            var metadata = new Google.Apis.Drive.v3.Data.File
            {
                Name = probeName,
                Parents = [folderId]
            };

            var createRequest = driveService.Files.Create(metadata, stream, "text/plain");
            createRequest.Fields = "id";
            createRequest.SupportsAllDrives = true;
            var progress = await createRequest.UploadAsync(cancellationToken);

            if (progress.Exception is GoogleApiException googleApiException)
            {
                throw CreateDriveOperationException("validate upload", googleApiException);
            }

            if (progress.Status != UploadStatus.Completed)
            {
                throw new InvalidOperationException($"Google Drive validate upload failed with status {progress.Status}.");
            }

            probeFileId = createRequest.ResponseBody?.Id;
        }
        catch (GoogleApiException exception)
        {
            throw CreateDriveOperationException("validate upload", exception);
        }
        finally
        {
            if (!string.IsNullOrWhiteSpace(probeFileId))
            {
                try
                {
                    var deleteRequest = driveService.Files.Delete(probeFileId);
                    deleteRequest.SupportsAllDrives = true;
                    await deleteRequest.ExecuteAsync(cancellationToken);
                }
                catch
                {
                    // Non-fatal cleanup failure for probe file.
                }
            }
        }
    }

    private static void EnsureUploadSucceeded(IUploadProgress progress, string operation, string fileName)
    {
        if (progress.Status == UploadStatus.Completed)
        {
            return;
        }

        if (progress.Exception is GoogleApiException googleException)
        {
            throw CreateDriveOperationException("upload", googleException);
        }

        if (progress.Exception is not null)
        {
            throw new InvalidOperationException(
                $"Google Drive upload {operation} failed for '{fileName}': {progress.Exception.Message}",
                progress.Exception);
        }

        throw new InvalidOperationException(
            $"Google Drive upload {operation} failed for '{fileName}' with status {progress.Status}.");
    }

    private static Exception CreateDriveOperationException(string operation, GoogleApiException exception)
    {
        var reason = exception.Error?.Errors?.FirstOrDefault()?.Reason;

        if (exception.HttpStatusCode == System.Net.HttpStatusCode.Forbidden &&
            string.Equals(reason, "storageQuotaExceeded", StringComparison.OrdinalIgnoreCase))
        {
            return new InvalidOperationException(
                "Google Drive operation failed with storage quota restrictions. " +
                "Verify that your Google Drive account has available storage.",
                exception);
        }

        return new InvalidOperationException($"Google Drive {operation} failed: {exception.Message}", exception);
    }

    private bool HasDriveConfiguration() =>
        !string.IsNullOrWhiteSpace(_options.SavesFolderId) &&
        !string.IsNullOrWhiteSpace(_options.CredentialsFilePath);

    private void EnsureReadConfiguration()
    {
        if (string.IsNullOrWhiteSpace(_options.SavesFolderId))
        {
            throw new InvalidOperationException("Set GoogleDrive:SavesFolderId in appsettings.json before accessing remote saves.");
        }

        if (string.IsNullOrWhiteSpace(_options.CredentialsFilePath))
        {
            throw new InvalidOperationException("Set GoogleDrive:CredentialsFilePath in appsettings.json with OAuth2 credentials JSON file.");
        }
    }

    private void EnsureWriteConfiguration()
    {
        EnsureReadConfiguration();
    }
}
