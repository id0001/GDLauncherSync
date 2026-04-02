using GDLauncherSync.Configuration;
using GDLauncherSync.ConsoleUi;
using GDLauncherSync.Discovery;
using GDLauncherSync.Drive;
using GDLauncherSync.Models;
using GDLauncherSync.Sync;
using Spectre.Console;

namespace GDLauncherSync.Application;

public sealed class AppRunner
{
    private readonly InstanceDiscoveryService _instanceDiscoveryService;
    private readonly SaveSyncService _saveSyncService;
    private readonly ConsoleMenu _consoleMenu;
    private readonly GoogleDriveOptions _googleDriveOptions;

    public AppRunner(
        InstanceDiscoveryService instanceDiscoveryService,
        SaveSyncService saveSyncService,
        ConsoleMenu consoleMenu,
        GoogleDriveOptions googleDriveOptions)
    {
        _instanceDiscoveryService = instanceDiscoveryService;
        _saveSyncService = saveSyncService;
        _consoleMenu = consoleMenu;
        _googleDriveOptions = googleDriveOptions;
    }

    public async Task<int> RunAsync(CommandLineOptions options, CancellationToken cancellationToken)
    {
        return options.Command switch
        {
            CommandKind.Help => ShowHelp(),
            CommandKind.ListInstances => await ListInstancesAsync(),
            CommandKind.Sync => await SyncAsync(options, cancellationToken),
            CommandKind.ListRemote => await ListRemoteAsync(options, cancellationToken),
            CommandKind.Download => await DownloadAsync(options, cancellationToken),
            _ => await RunInteractiveAsync(cancellationToken)
        };
    }

    private static int ShowHelp()
    {
        CommandLineOptions.PrintHelp();
        return 0;
    }

    private Task<int> ListInstancesAsync()
    {
        var instances = _instanceDiscoveryService.DiscoverInstances();
        if (instances.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]No GDLauncher instances were found in the configured root folder.[/]");
            return Task.FromResult(1);
        }

        AnsiConsole.Write(CreateInstancesTable(instances));
        return Task.FromResult(0);
    }

    private async Task<int> RunInteractiveAsync(CancellationToken cancellationToken)
    {
        var instance = SelectInstance(null);
        if (instance is null)
        {
            return 0;
        }

        if (!await EnsureDriveConfigurationAsync(cancellationToken))
        {
            return 1;
        }

        await RunSyncForInstanceAsync(instance, cancellationToken);
        return 0;
    }

    private async Task<int> SyncAsync(CommandLineOptions options, CancellationToken cancellationToken)
    {
        var instance = SelectInstance(options.InstanceSelector);
        if (instance is null)
        {
            return 1;
        }

        if (!await EnsureDriveConfigurationAsync(cancellationToken))
        {
            return 1;
        }

        await RunSyncForInstanceAsync(instance, cancellationToken);
        return 0;
    }

    private async Task<int> ListRemoteAsync(CommandLineOptions options, CancellationToken cancellationToken)
    {
        var instance = SelectInstance(options.InstanceSelector);
        if (instance is null)
        {
            return 1;
        }

        if (!await EnsureDriveConfigurationAsync(cancellationToken))
        {
            return 1;
        }

        var remoteSaves = await _saveSyncService.ListRemoteSavesAsync(instance, cancellationToken);
        if (remoteSaves.Count == 0)
        {
            AnsiConsole.MarkupLine($"[yellow]No remote saves were found for {Markup.Escape(instance.Name)}.[/]");
            return 0;
        }

        AnsiConsole.Write(CreateRemoteSavesTable(remoteSaves));
        return 0;
    }

    private async Task<int> DownloadAsync(CommandLineOptions options, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.SaveName))
        {
            throw new ArgumentException("The download command requires --save <saveName>.");
        }

        var instance = SelectInstance(options.InstanceSelector);
        if (instance is null)
        {
            return 1;
        }

        if (!await EnsureDriveConfigurationAsync(cancellationToken))
        {
            return 1;
        }

        var remoteSaves = await _saveSyncService.ListRemoteSavesAsync(instance, cancellationToken);
        var remoteSave = remoteSaves.FirstOrDefault(save =>
            string.Equals(save.SaveName, options.SaveName, StringComparison.OrdinalIgnoreCase));

        if (remoteSave is null)
        {
            throw new InvalidOperationException($"Remote save '{options.SaveName}' was not found for instance '{instance.Name}'.");
        }

        var result = await _saveSyncService.DownloadRemoteSaveAsync(instance, remoteSave, cancellationToken);
        WriteSyncItemResult(result);
        return 0;
    }

    private GdLauncherInstance? SelectInstance(string? selector)
    {
        var instances = _instanceDiscoveryService.DiscoverInstances();
        if (instances.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]No GDLauncher instances were found in the configured root folder.[/]");
            return null;
        }

        if (string.IsNullOrWhiteSpace(selector))
        {
            return _consoleMenu.Select(
                "Select a GDLauncher instance",
                instances,
                static instance => $"{instance.Name} [{instance.Id}]");
        }

        if (int.TryParse(selector, out var numericSelection) &&
            numericSelection >= 1 &&
            numericSelection <= instances.Count)
        {
            return instances[numericSelection - 1];
        }

        return instances.FirstOrDefault(instance =>
            string.Equals(instance.Id, selector, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(instance.Name, selector, StringComparison.OrdinalIgnoreCase));
    }

    private async Task RunSyncForInstanceAsync(GdLauncherInstance instance, CancellationToken cancellationToken)
    {
        var summary = await AnsiConsole
            .Status()
            .Spinner(Spinner.Known.Dots)
            .StartAsync($"Synchronizing saves for {Markup.Escape(instance.Name)}...", async _ =>
                await _saveSyncService.SynchronizeAsync(instance, cancellationToken));

        AnsiConsole.MarkupLine($"[green]Synchronization complete for {Markup.Escape(instance.Name)}.[/]");

        foreach (var item in summary.Items)
        {
            WriteSyncItemResult(item);
        }

        AnsiConsole.MarkupLine($"[grey]Uploaded: {summary.UploadedCount}  Downloaded: {summary.DownloadedCount}  Skipped: {summary.SkippedCount}[/]");
    }

    private async Task<bool> EnsureDriveConfigurationAsync(CancellationToken cancellationToken)
    {
        try
        {
            await new DriveClientFactory(_googleDriveOptions).CreateAsync(cancellationToken);
            return true;
        }
        catch (Exception exception) when (exception is FileNotFoundException or InvalidOperationException)
        {
            AnsiConsole.MarkupLine($"[red]{Markup.Escape(exception.Message)}[/]");
            return false;
        }
    }

    private static void WriteSyncItemResult(SyncItemResult result)
    {
        AnsiConsole.MarkupLine(
            $"- [blue]{Markup.Escape(result.Outcome.ToString())}[/]: {Markup.Escape(result.SaveName)} - {Markup.Escape(result.Details)}");
    }

    private static Table CreateInstancesTable(IReadOnlyList<GdLauncherInstance> instances)
    {
        var table = new Table().Border(TableBorder.Rounded);
        table.AddColumn("#");
        table.AddColumn("Instance");
        table.AddColumn("ID");
        table.AddColumn("Saves");

        for (var index = 0; index < instances.Count; index++)
        {
            var instance = instances[index];
            table.AddRow(
                (index + 1).ToString(),
                Markup.Escape(instance.Name),
                Markup.Escape(instance.Id),
                Markup.Escape(instance.SavesPath));
        }

        return table;
    }

    private static Table CreateRemoteSavesTable(IReadOnlyList<RemoteSaveArchive> remoteSaves)
    {
        var table = new Table().Border(TableBorder.Rounded);
        table.AddColumn("#");
        table.AddColumn("Save");
        table.AddColumn("Modified (UTC)");

        for (var index = 0; index < remoteSaves.Count; index++)
        {
            var save = remoteSaves[index];
            table.AddRow(
                (index + 1).ToString(),
                Markup.Escape(save.SaveName),
                save.ModifiedTimeUtc.ToString("yyyy-MM-dd HH:mm:ss"));
        }

        return table;
    }

}
