using System.Text.Json;

namespace GDLauncherSync.Models.Config;

public record AppSettings
{
    private const string FileName = "appsettings.json";

    private static JsonSerializerOptions JsonSerializerOptions => new()
    {
        WriteIndented = true,
    };

    public GDLauncherConfig GDLauncher { get; init; } = new GDLauncherConfig();
    public GoogleDriveConfig GoogleDrive { get; init; } = new GoogleDriveConfig();

    public async Task SaveAsync()
    {
        await EnsureAppSettingsExistsAsync();

        using FileStream stream = File.Create(FileName);
        await JsonSerializer.SerializeAsync(stream, this, JsonSerializerOptions);
    }

    public static async Task<AppSettings> LoadAsync()
    {
        await EnsureAppSettingsExistsAsync();

        using FileStream stream = File.OpenRead(FileName);
        var appSettings = await JsonSerializer.DeserializeAsync<AppSettings>(stream, JsonSerializerOptions)
            ?? throw new InvalidOperationException("Unable to load app settings.");

        return appSettings;
    }

    private static async Task EnsureAppSettingsExistsAsync()
    {
        if (File.Exists(FileName))
            return;

        await new AppSettings().SaveAsync();
    }
}