using GDLauncherSync.Models;
using GDLauncherSync.Models.Config;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Google.Apis.Upload;
using Google.Apis.Util.Store;
using File = Google.Apis.Drive.v3.Data.File;

namespace GDLauncherSync.Services;

public sealed class GoogleDriveService
{
    private readonly DriveService _driveService;
    private readonly string _savesFolderId;

    private GoogleDriveService(DriveService driveService, string savesFolderId)
    {
        _driveService = driveService;
        _savesFolderId = savesFolderId;
    }

    public static async Task<GoogleDriveService> CreateAsync(GoogleDriveConfig config,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(config.CredentialsFilePath))
            throw new InvalidOperationException("Google Drive credentials file path is not set in the configuration.");

        if (string.IsNullOrWhiteSpace(config.TokenStorePath))
            throw new InvalidOperationException("Google Drive token store path is not set in the configuration.");

        if (string.IsNullOrWhiteSpace(config.SavesFolderId))
            throw new InvalidOperationException("Google Drive saves folder ID is not set in the configuration.");

        var credentialsPath = Environment.ExpandEnvironmentVariables(config.CredentialsFilePath);
        var tokenStorePath = Environment.ExpandEnvironmentVariables(config.TokenStorePath);

        using var stream = new FileStream(credentialsPath, FileMode.Open, FileAccess.Read);
        var secrets = await GoogleClientSecrets.FromStreamAsync(stream, cancellationToken);

        var credential = await GoogleWebAuthorizationBroker.AuthorizeAsync(
            secrets.Secrets,
            [DriveService.Scope.Drive],
            "user",
            CancellationToken.None,
            new FileDataStore(tokenStorePath)
        );

        var service = new DriveService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = "GDLauncherSync"
        });

        return new GoogleDriveService(service, config.SavesFolderId);
    }

    public async Task UploadAsync(Instance instance, LocalSaveFolder localSave, Stream contentStream,
        CancellationToken cancellationToken = default)
    {
        var folderId = await GetOrCreateInstanceFolderId(instance, cancellationToken);
        var existingFileId = await FindFileIdAsync(folderId, $"{localSave.Name}.zip", cancellationToken);

        var progress = existingFileId is null
            ? await CreateZipFileAsync(folderId, $"{localSave.Name}.zip", localSave.LastModified, contentStream,
                cancellationToken)
            : await UpdateZipFileAsync(existingFileId, localSave.LastModified, contentStream, cancellationToken);

        progress.ThrowOnFailure();
    }

    public async Task<Stream> DownloadAsync(RemoteSaveArchive remoteSave, CancellationToken cancellationToken = default)
    {
        var request = _driveService.Files.Get(remoteSave.Id);
        var memoryStream = new MemoryStream();
        await request.DownloadAsync(memoryStream, cancellationToken);
        memoryStream.Seek(0, SeekOrigin.Begin);
        return memoryStream;
    }

    public async Task<IReadOnlyList<RemoteInstance>> GetInstancesAsync(CancellationToken cancellationToken = default)
    {
        var result = new List<RemoteInstance>();
        string? pageToken = null;
        do
        {
            var request = _driveService.Files.List();
            request.Q =
                $"mimeType='application/vnd.google-apps.folder' and '{EscapeQueryString(_savesFolderId)}' in parents and trashed=false";
            request.Fields = "files(id, name)";
            request.PageToken = pageToken;
            request.PageSize = 100;

            var response = await request.ExecuteAsync(cancellationToken);
            foreach (var file in response.Files ?? [])
                result.Add(new RemoteInstance(Path.GetFileNameWithoutExtension(file.Name), file.Id));
        } while (!string.IsNullOrWhiteSpace(pageToken));

        return result.OrderBy(x => x.Name).ToList();
    }

    public async Task<IReadOnlyList<RemoteSaveArchive>> GetSavesAsync(Instance instance,
        CancellationToken cancellationToken = default)
    {
        var instanceFolderId = instance is RemoteInstance remoteInstance
            ? remoteInstance.FolderId
            : await FindInstanceFolderIdAsync(instance, cancellationToken);

        if (instanceFolderId is null)
            return [];

        var result = new List<RemoteSaveArchive>();
        string? pageToken = null;
        do
        {
            var request = _driveService.Files.List();
            request.Q =
                $"trashed = false and '{EscapeQueryString(instanceFolderId)}' in parents and mimeType != 'application/vnd.google-apps.folder'";
            request.Fields = "nextPageToken, files(id, name, modifiedTime, size)";
            request.PageToken = pageToken;
            request.PageSize = 100;

            var response = await request.ExecuteAsync(cancellationToken);
            foreach (var file in (response.Files ?? []).Where(file =>
                         file.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)))
                result.Add(new RemoteSaveArchive(file.Id, Path.GetFileNameWithoutExtension(file.Name),
                    file.ModifiedTimeDateTimeOffset ?? DateTimeOffset.MinValue, file.Size ?? 0L));
        } while (!string.IsNullOrWhiteSpace(pageToken));

        return result.OrderBy(x => x.Name).ToList();
    }

    private async Task<string> GetOrCreateInstanceFolderId(Instance instance,
        CancellationToken cancellationToken = default)
    {
        var folderId = instance is RemoteInstance remoteInstance
            ? remoteInstance.FolderId
            : await FindInstanceFolderIdAsync(instance, cancellationToken);

        if (!string.IsNullOrWhiteSpace(folderId))
            return folderId;

        return await CreateFolderAsync(_savesFolderId, instance.Name, cancellationToken);
    }

    private async Task<string?> FindInstanceFolderIdAsync(Instance instance, CancellationToken cancellationToken) =>
        await FindFolderIdAsync(_savesFolderId, instance.Name, cancellationToken);

    private async Task<string?> FindFolderIdAsync(string parentId, string folderName,
        CancellationToken cancellationToken)
    {
        var request = _driveService.Files.List();
        request.Q =
            $"mimeType='application/vnd.google-apps.folder' and name='{EscapeQueryString(folderName)}' and '{EscapeQueryString(parentId)}' in parents and trashed=false";
        request.Fields = "files(id, name)";
        request.PageSize = 1;
        var result = await request.ExecuteAsync(cancellationToken);
        return result.Files.FirstOrDefault()?.Id;
    }

    private async Task<string?> FindFileIdAsync(string parentId, string fileName, CancellationToken cancellationToken)
    {
        var request = _driveService.Files.List();
        request.Q =
            $"name='{EscapeQueryString(fileName)}' and '{EscapeQueryString(parentId)}' in parents and trashed=false";
        request.Fields = "files(id, name)";
        request.PageSize = 1;
        var result = await request.ExecuteAsync(cancellationToken);
        return result.Files.FirstOrDefault()?.Id;
    }

    private async Task<IUploadProgress> CreateZipFileAsync(string parentId, string fileName, DateTimeUtc lastModified,
        Stream contentStream, CancellationToken cancellationToken)
    {
        var metadata = new File
        {
            Name = fileName,
            Parents = [parentId],
            ModifiedTimeDateTimeOffset = lastModified
        };
        var request = _driveService.Files.Create(metadata, contentStream, "application/zip");
        request.Fields = "id, modifiedTime";
        return await request.UploadAsync(cancellationToken);
    }

    private async Task<IUploadProgress> UpdateZipFileAsync(string fileId, DateTimeUtc lastModified,
        Stream contentStream, CancellationToken cancellationToken)
    {
        var metadata = new File
        {
            Parents = null,
            ModifiedTimeDateTimeOffset = lastModified
        };
        var request = _driveService.Files.Update(metadata, fileId, contentStream, "application/zip");
        request.Fields = "id, modifiedTime";
        return await request.UploadAsync(cancellationToken);
    }

    private async Task<string> CreateFolderAsync(string parentId, string folderName,
        CancellationToken cancellationToken)
    {
        var metadata = new File
        {
            Name = folderName,
            MimeType = "application/vnd.google-apps.folder",
            Parents = [parentId]
        };

        var request = _driveService.Files.Create(metadata);
        request.Fields = "id";
        var created = await request.ExecuteAsync(cancellationToken);
        return created.Id;
    }

    private static string EscapeQueryString(string input) => input.Replace("'", "\\'");
}