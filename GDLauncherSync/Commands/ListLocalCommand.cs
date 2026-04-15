using GDLauncherSync.Models.Config;
using GDLauncherSync.Services;

namespace GDLauncherSync.Commands;

public sealed record ListLocalCommand : Command
{
    public override async Task<ExitCode> InvokeAsync()
    {
        var appSettings = await AppSettings.LoadAsync();
        var localDrive = new LocalDriveService(appSettings.GDLauncher);

        var instances = localDrive.GetInstances();
        foreach (var (index, instance) in instances.Index())
        {
            AnsiConsole.MarkupLine($"[gray]{index + 1,2}.[/] {instance.Name}");
        }

        return new ExitCode.Success();
    }
}
