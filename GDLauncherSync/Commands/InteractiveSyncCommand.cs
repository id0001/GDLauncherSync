using GDLauncherSync.Extensions;
using GDLauncherSync.Models.Config;
using GDLauncherSync.Services;

namespace GDLauncherSync.Commands;

public sealed record InteractiveSyncCommand : Command
{
    public override async Task<ExitCode> InvokeAsync()
    {
        var appSettings = await AppSettings.LoadAsync();
        var localDrive = new LocalDriveService(appSettings.GDLauncher);
        var googleDrive = await GoogleDriveService.CreateAsync(appSettings.GoogleDrive);

        var instances = localDrive.GetInstances();

        var selected = AnsiConsole.ListPrompt(@"Select an instance:", instances);

        if (selected is null)
            return new ExitCode.Success();

        AnsiConsole.MarkupLine($"You selected: [green]{selected.Name}[/]");

        var remoteSaves = await googleDrive.GetSavesAsync(selected);
        var localSaves = localDrive.GetSaves(selected);

        await SynchronizeAsync(selected, localSaves, remoteSaves, localDrive, googleDrive);

        return new ExitCode.Success();
    }
}
