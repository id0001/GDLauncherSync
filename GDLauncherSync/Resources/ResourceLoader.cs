using System.Reflection;

namespace GDLauncherSync.Resources;

public static class ResourceLoader
{
    public static async Task<string> ReadStringAsync(string resourcePath)
    {
        var assembly = Assembly.GetEntryAssembly()!;
        using var stream = assembly.GetManifestResourceStream(resourcePath)
            ?? throw new InvalidOperationException($"Unable to read resource stream: {resourcePath}");

        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync();
    }
}
