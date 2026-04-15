using System.IO.Compression;
using GDLauncherSync.Models;
using GDLauncherSync.Models.Config;

namespace GDLauncherSync.Services;

public class LocalDriveService
{
    private const string InstancesPath = @"data\instances";

    private readonly string _rootPath;

    public LocalDriveService(GdLauncherConfig config)
    {
        if (string.IsNullOrWhiteSpace(config.RootPath))
            throw new InvalidOperationException("GDLauncher root path is not set in the configuration.");

        _rootPath = Environment.ExpandEnvironmentVariables(config.RootPath);
    }

    public IReadOnlyList<LocalInstance> GetInstances()
    {
        var instancesFolderPath = Path.Combine(_rootPath, InstancesPath);

        if (!Directory.Exists(instancesFolderPath))
            throw new InvalidOperationException(
                @"Unable to find local instances. Expected path: " + instancesFolderPath);

        return Directory.EnumerateDirectories(instancesFolderPath)
            .Select(dir => new DirectoryInfo(dir))
            .Select(info => new LocalInstance(info.Name, info.FullName))
            .OrderBy(x => x.Name)
            .ToList();
    }

    public IReadOnlyList<LocalSaveFolder> GetSaves(LocalInstance instance)
    {
        var savesPath = Path.Combine(instance.Path, "instance", "saves");
        if (!Directory.Exists(savesPath))
            return [];

        return Directory.EnumerateDirectories(savesPath)
            .Select(dir => new DirectoryInfo(dir))
            .Select(info => new LocalSaveFolder(info.FullName, info.Name, info.LastWriteTimeUtc))
            .OrderBy(x => x.Name)
            .ToList();
    }

    public async Task<Stream> PackAsync(LocalSaveFolder localSave)
    {
        var memoryStream = new MemoryStream();
        await ZipFile.CreateFromDirectoryAsync(localSave.Path, memoryStream);
        memoryStream.Seek(0, SeekOrigin.Begin);
        return memoryStream;
    }

    public async Task UnpackAsync(LocalInstance instance, RemoteSaveArchive remoteSave, Stream contentStream,
        CancellationToken cancellationToken = default)
    {
        var rootPath = Path.Combine(instance.Path, "instance", "saves");
        var saveFolderPath = Path.Combine(rootPath, remoteSave.Name);
        
        if(Directory.Exists(saveFolderPath))
            Directory.Delete(saveFolderPath, true);
        
        await ZipFile.ExtractToDirectoryAsync(contentStream, saveFolderPath, cancellationToken);
        Directory.SetLastWriteTimeUtc(saveFolderPath, remoteSave.LastModified);
    }
}