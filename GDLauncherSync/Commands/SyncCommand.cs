using GDLauncherSync.Models.Config;
using GDLauncherSync.Services;

namespace GDLauncherSync.Commands;

public sealed record SyncCommand(string InstanceName) : Command
{
    public override async Task<ExitCode> InvokeAsync()
    {
        var appSettings = await AppSettings.LoadAsync();
        var localDrive = new LocalDriveService(appSettings.GdLauncher);
        var googleDrive = await GoogleDriveService.CreateAsync(appSettings.GoogleDrive);

        var localInstances = localDrive.GetInstances();
        var instance =
            localInstances.FirstOrDefault(x => x.Name.Equals(InstanceName, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Instance not found locally: {InstanceName}");

        var localSaves = localDrive.GetSaves(instance);
        var remoteSaves = await googleDrive.GetSavesAsync(instance);

        await SynchronizeAsync(instance, localSaves, remoteSaves, localDrive, googleDrive);
        return new ExitCode.Success();
    }
}