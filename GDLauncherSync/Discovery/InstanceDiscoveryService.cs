using System.Text.Json;
using GDLauncherSync.Configuration;
using GDLauncherSync.Models;
using GDLauncherSync.Utilities;
namespace GDLauncherSync.Discovery;
public sealed class InstanceDiscoveryService
{
    private static readonly string[] InstanceNameFileCandidates = ["instance.json", "config.json", "manifest.json"];
    private static readonly string[] InstanceNamePropertyCandidates = ["name", "displayName", "instanceName", "title"];
    private readonly GdLauncherOptions _options;
    public InstanceDiscoveryService(GdLauncherOptions options)
    {
        _options = options;
    }
    public IReadOnlyList<GdLauncherInstance> DiscoverInstances()
    {
        var instances = ResolveInstanceRoots()
            .SelectMany(Directory.EnumerateDirectories)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(CreateInstance)
            .Where(static instance => instance is not null)
            .Select(static instance => instance!)
            .OrderBy(instance => instance.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(instance => instance.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return instances;
    }
    public IReadOnlyList<LocalSaveInfo> GetLocalSaves(GdLauncherInstance instance)
    {
        if (!Directory.Exists(instance.SavesPath))
        {
            return [];
        }
        return Directory
            .EnumerateDirectories(instance.SavesPath)
            .Select(saveDirectory => new LocalSaveInfo(
                Path.GetFileName(saveDirectory),
                saveDirectory,
                DirectoryTimestamp.GetLatestWriteTimeUtc(saveDirectory)))
            .OrderBy(save => save.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
    private IReadOnlyList<string> ResolveInstanceRoots()
    {
        var configuredRoot = _options.RootPath;
        var roots = new[]
        {
            Path.Combine(configuredRoot, "data", "instances"),
            Path.Combine(configuredRoot, "instances"),
            configuredRoot
        };

        return roots
            .Where(Directory.Exists)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static GdLauncherInstance? CreateInstance(string instancePath)
    {
        if (!TryResolveSavesPath(instancePath, out var savesPath))
        {
            return null;
        }

        var id = Path.GetFileName(instancePath);
        var name = TryReadInstanceName(instancePath) ?? id;
        return new GdLauncherInstance(id, name, instancePath, savesPath);
    }

    private static bool TryResolveSavesPath(string instancePath, out string savesPath)
    {
        var candidates = new[]
        {
            Path.Combine(instancePath, "instance", "saves"),
            Path.Combine(instancePath, "minecraft", "saves"),
            Path.Combine(instancePath, ".minecraft", "saves"),
            Path.Combine(instancePath, "saves")
        };

        foreach (var candidate in candidates)
        {
            if (Directory.Exists(candidate))
            {
                savesPath = candidate;
                return true;
            }
        }

        savesPath = string.Empty;
        return false;
    }
    private static string? TryReadInstanceName(string instancePath)
    {
        foreach (var fileName in InstanceNameFileCandidates)
        {
            var filePath = Path.Combine(instancePath, fileName);
            if (!File.Exists(filePath))
            {
                continue;
            }
            try
            {
                using var stream = File.OpenRead(filePath);
                using var document = JsonDocument.Parse(stream);
                if (TryReadName(document.RootElement, out var name))
                {
                    return name;
                }
            }
            catch (JsonException)
            {
            }
            catch (IOException)
            {
            }
        }
        return null;
    }
    private static bool TryReadName(JsonElement element, out string? name)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var propertyName in InstanceNamePropertyCandidates)
            {
                if (element.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.String)
                {
                    var value = property.GetString();
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        name = value.Trim();
                        return true;
                    }
                }
            }
            foreach (var property in element.EnumerateObject())
            {
                if (TryReadName(property.Value, out name))
                {
                    return true;
                }
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var child in element.EnumerateArray())
            {
                if (TryReadName(child, out name))
                {
                    return true;
                }
            }
        }
        name = null;
        return false;
    }
}
