using System.Text.Json;
namespace GDLauncherSync.Configuration;
public sealed class AppConfigLoader
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };
    public AppConfig Load(string? explicitPath = null)
    {
        var configPath = ResolveConfigPath(explicitPath);
        EnsureConfigFileExists(configPath);
        using var stream = File.OpenRead(configPath);
        var config = JsonSerializer.Deserialize<AppConfig>(stream, SerializerOptions) ?? AppConfig.CreateDefault();
        Normalize(config, Path.GetDirectoryName(configPath) ?? AppContext.BaseDirectory);
        return config;
    }

    public void Save(AppConfig config, string? explicitPath = null)
    {
        var configPath = ResolveConfigPath(explicitPath);
        Directory.CreateDirectory(Path.GetDirectoryName(configPath) ?? AppContext.BaseDirectory);
        var serialized = JsonSerializer.Serialize(config, SerializerOptions);
        File.WriteAllText(configPath, serialized);
    }

    private static string ResolveConfigPath(string? explicitPath)
    {
        if (!string.IsNullOrWhiteSpace(explicitPath))
        {
            var expanded = Environment.ExpandEnvironmentVariables(explicitPath);
            return Path.GetFullPath(expanded);
        }
        var candidates = new[]
        {
            Path.Combine(Directory.GetCurrentDirectory(), "appsettings.json"),
            Path.Combine(AppContext.BaseDirectory, "appsettings.json")
        };

        return candidates.FirstOrDefault(File.Exists) ?? candidates.First();
    }
    private static void EnsureConfigFileExists(string configPath)
    {
        if (File.Exists(configPath))
        {
            return;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(configPath) ?? AppContext.BaseDirectory);
        var defaultConfig = JsonSerializer.Serialize(AppConfig.CreateDefault(), SerializerOptions);
        File.WriteAllText(configPath, defaultConfig);
    }
    private static void Normalize(AppConfig config, string baseDirectory)
    {
        config.GdLauncher.RootPath = ResolvePath(config.GdLauncher.RootPath, baseDirectory);
        config.Archives.StagingPath = ResolvePath(config.Archives.StagingPath, baseDirectory);

        config.GoogleDrive.CredentialsFilePath = ResolveOptionalPath(config.GoogleDrive.CredentialsFilePath, baseDirectory);
        config.GoogleDrive.TokenStorePath = ResolvePath(config.GoogleDrive.TokenStorePath, baseDirectory);
        config.GoogleDrive.SavesFolderId = config.GoogleDrive.SavesFolderId.Trim();
        config.GoogleDrive.ApplicationName = string.IsNullOrWhiteSpace(config.GoogleDrive.ApplicationName)
            ? "GDLauncherSync"
            : config.GoogleDrive.ApplicationName.Trim();
    }
    private static string ResolvePath(string path, string baseDirectory)
    {
        var expanded = Environment.ExpandEnvironmentVariables(path);
        if (Path.IsPathRooted(expanded))
        {
            return Path.GetFullPath(expanded);
        }
        return Path.GetFullPath(Path.Combine(baseDirectory, expanded));
    }
    private static string ResolveOptionalPath(string path, string baseDirectory)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return string.Empty;
        }
        return ResolvePath(path, baseDirectory);
    }
}
