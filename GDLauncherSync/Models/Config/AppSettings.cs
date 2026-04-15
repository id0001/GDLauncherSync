using System.Text.Json;

namespace GDLauncherSync.Models.Config;

public record AppSettings
{
    private const string FileName = "appsettings.json";
    private static string SettingsFilePath => Path.Combine(AppContext.BaseDirectory, FileName);

    private static JsonSerializerOptions JsonSerializerOptions => new()
    {
        WriteIndented = true
    };

    public GdLauncherConfig GdLauncher { get; init; } = new();
    public GoogleDriveConfig GoogleDrive { get; init; } = new();

    public async Task SaveAsync()
    {
        using var stream = File.Create(SettingsFilePath);
        await JsonSerializer.SerializeAsync(stream, this, JsonSerializerOptions);
    }

    public static async Task<AppSettings> LoadAsync()
    {
        await EnsureAppSettingsExistsAsync();

        using var stream = File.OpenRead(SettingsFilePath);
        var appSettings = await JsonSerializer.DeserializeAsync<AppSettings>(stream, JsonSerializerOptions)
                          ?? throw new InvalidOperationException("Unable to load app settings.");

        return appSettings;
    }

    private static async Task EnsureAppSettingsExistsAsync()
    {
        if (File.Exists(SettingsFilePath))
            return;

        await new AppSettings().SaveAsync();
    }
}