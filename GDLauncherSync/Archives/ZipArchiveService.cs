using System.IO.Compression;
using GDLauncherSync.Configuration;
using GDLauncherSync.Models;
using GDLauncherSync.Utilities;
namespace GDLauncherSync.Archives;
public sealed class ZipArchiveService
{
    private readonly string _stagingPath;
    public ZipArchiveService(ArchiveOptions options)
    {
        _stagingPath = options.StagingPath;
    }
    public string CreateArchive(LocalSaveInfo save)
    {
        Directory.CreateDirectory(_stagingPath);
        var archivePath = Path.Combine(_stagingPath, $"{SanitizeFileName(save.Name)}-{Guid.NewGuid():N}.zip");
        ZipFile.CreateFromDirectory(save.DirectoryPath, archivePath, CompressionLevel.Optimal, includeBaseDirectory: false);
        File.SetLastWriteTimeUtc(archivePath, save.LastModifiedUtc.UtcDateTime);
        return archivePath;
    }
    public void ExtractArchive(string archivePath, string destinationDirectory, DateTimeOffset modifiedTimeUtc)
    {
        if (!File.Exists(archivePath))
        {
            throw new FileNotFoundException("Archive file was not found.", archivePath);
        }
        Directory.CreateDirectory(_stagingPath);
        var temporaryExtractDirectory = Path.Combine(_stagingPath, $"extract-{Guid.NewGuid():N}");
        Directory.CreateDirectory(temporaryExtractDirectory);
        try
        {
            ZipFile.ExtractToDirectory(archivePath, temporaryExtractDirectory, overwriteFiles: true);
            var destinationParent = Path.GetDirectoryName(destinationDirectory);
            if (!string.IsNullOrWhiteSpace(destinationParent))
            {
                Directory.CreateDirectory(destinationParent);
            }
            if (Directory.Exists(destinationDirectory))
            {
                Directory.Delete(destinationDirectory, recursive: true);
            }
            Directory.Move(temporaryExtractDirectory, destinationDirectory);
            DirectoryTimestamp.ApplyLastWriteTimeUtc(destinationDirectory, modifiedTimeUtc);
        }
        finally
        {
            if (Directory.Exists(temporaryExtractDirectory))
            {
                Directory.Delete(temporaryExtractDirectory, recursive: true);
            }
        }
    }
    public string CreateTemporaryArchivePath(string saveName)
    {
        Directory.CreateDirectory(_stagingPath);
        return Path.Combine(_stagingPath, $"download-{SanitizeFileName(saveName)}-{Guid.NewGuid():N}.zip");
    }
    private static string SanitizeFileName(string value)
    {
        var invalidCharacters = Path.GetInvalidFileNameChars();
        return string.Concat(value.Select(character => invalidCharacters.Contains(character) ? '_' : character));
    }
}
