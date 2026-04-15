using GDLauncherSync.Models.Config;
using GDLauncherSync.Services;

namespace GDLauncherSync.Commands;

public sealed record ListRemoteCommand : Command
{
    public override async Task<ExitCode> InvokeAsync()
    {
        var appSettings = await AppSettings.LoadAsync();
        var googleDrive = await GoogleDriveService.CreateAsync(appSettings.GoogleDrive);

        var instances = await googleDrive.GetInstancesAsync();
        foreach (var (index, instance) in instances.Index())
        {
            AnsiConsole.MarkupLine($"[gray]{index + 1,2}.[/] {instance.Name}");
        }

        return new ExitCode.Success();
    }
}
