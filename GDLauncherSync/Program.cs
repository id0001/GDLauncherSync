using GDLauncherSync.Application;
using GDLauncherSync.Archives;
using GDLauncherSync.Configuration;
using GDLauncherSync.ConsoleUi;
using GDLauncherSync.Discovery;
using GDLauncherSync.Drive;
using GDLauncherSync.Sync;
var cancellationTokenSource = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cancellationTokenSource.Cancel();
};
try
{
    var options = CommandLineOptions.Parse(args);
    var configLoader = new AppConfigLoader();
    var config = configLoader.Load(options.ConfigPath);
    if (!string.IsNullOrWhiteSpace(options.GdLauncherRootPathOverride))
    {
        config.GdLauncher.RootPath = Path.GetFullPath(Environment.ExpandEnvironmentVariables(options.GdLauncherRootPathOverride));
    }
    var instanceDiscoveryService = new InstanceDiscoveryService(config.GdLauncher);
    var driveSaveClient = new GoogleDriveSaveClient(config.GoogleDrive);
    var saveSyncService = new SaveSyncService(instanceDiscoveryService, new ZipArchiveService(config.Archives), driveSaveClient);
    var appRunner = new AppRunner(
        instanceDiscoveryService,
        saveSyncService,
        new ConsoleMenu(),
        config.GoogleDrive);
    return await appRunner.RunAsync(options, cancellationTokenSource.Token);
}
catch (OperationCanceledException)
{
    Console.WriteLine();
    Console.WriteLine("Operation cancelled.");
    return 1;
}
catch (Exception exception)
{
    var previousColor = Console.ForegroundColor;
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"Error: {exception.Message}");
    Console.ForegroundColor = previousColor;
    return 1;
}
