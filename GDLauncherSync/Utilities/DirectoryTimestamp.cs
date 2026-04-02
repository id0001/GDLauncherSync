namespace GDLauncherSync.Utilities;
public static class DirectoryTimestamp
{
    public static DateTimeOffset GetLatestWriteTimeUtc(string directoryPath)
    {
        if (!Directory.Exists(directoryPath))
        {
            throw new DirectoryNotFoundException($"Directory '{directoryPath}' was not found.");
        }
        var latest = new DateTimeOffset(Directory.GetLastWriteTimeUtc(directoryPath), TimeSpan.Zero);
        var enumerationOptions = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            ReturnSpecialDirectories = false
        };
        foreach (var filePath in Directory.EnumerateFiles(directoryPath, "*", enumerationOptions))
        {
            var candidate = new DateTimeOffset(File.GetLastWriteTimeUtc(filePath), TimeSpan.Zero);
            if (candidate > latest)
            {
                latest = candidate;
            }
        }
        foreach (var childDirectory in Directory.EnumerateDirectories(directoryPath, "*", enumerationOptions))
        {
            var candidate = new DateTimeOffset(Directory.GetLastWriteTimeUtc(childDirectory), TimeSpan.Zero);
            if (candidate > latest)
            {
                latest = candidate;
            }
        }
        return latest;
    }
    public static void ApplyLastWriteTimeUtc(string directoryPath, DateTimeOffset timestamp)
    {
        if (!Directory.Exists(directoryPath))
        {
            return;
        }
        var enumerationOptions = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            ReturnSpecialDirectories = false
        };
        foreach (var filePath in Directory.EnumerateFiles(directoryPath, "*", enumerationOptions))
        {
            File.SetLastWriteTimeUtc(filePath, timestamp.UtcDateTime);
        }
        foreach (var childDirectory in Directory.EnumerateDirectories(directoryPath, "*", enumerationOptions))
        {
            Directory.SetLastWriteTimeUtc(childDirectory, timestamp.UtcDateTime);
        }
        Directory.SetLastWriteTimeUtc(directoryPath, timestamp.UtcDateTime);
    }
}
