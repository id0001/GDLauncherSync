using GDLauncherSync.Models;
using GDLauncherSync.Services;

namespace GDLauncherSync.Commands;

public abstract record Command
{
    private static readonly TimeSpan Tolerance = TimeSpan.FromSeconds(5);
    public abstract Task<ExitCode> InvokeAsync();

    protected async Task SynchronizeAsync(
        LocalInstance instance,
        IReadOnlyList<LocalSaveFolder> localSaves,
        IReadOnlyList<RemoteSaveArchive> remoteSaves,
        LocalDriveService localDrive,
        GoogleDriveService googleDrive)
    {
        var localLookup = localSaves.ToDictionary(save => save.Name, StringComparer.OrdinalIgnoreCase);
        var remoteLookup = remoteSaves.ToDictionary(save => save.Name, StringComparer.OrdinalIgnoreCase);
        var names = localLookup.Keys.Union(remoteLookup.Keys, StringComparer.OrdinalIgnoreCase).ToHashSet();

        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine("[yellow]Starting synchronization...[/]");
        AnsiConsole.WriteLine();
        await AnsiConsole
            .Status()
            .Spinner(Spinner.Known.Dots)
            .StartAsync($"Synchronizing saves for {Markup.Escape(instance.Name)}...", async _ =>
            {
                foreach (var name in names)
                {
                    localLookup.TryGetValue(name, out var localSave);
                    remoteLookup.TryGetValue(name, out var remoteSave);

                    if (localSave is null && remoteSave is null)
                        continue;

                    if ((localSave is not null && remoteSave is null) || (localSave is not null &&
                                                                          remoteSave is not null &&
                                                                          DateTimeUtc.IsGreaterWithTolerance(
                                                                              localSave.LastModified,
                                                                              remoteSave.LastModified, Tolerance)))
                    {
                        using (var stream = await localDrive.PackAsync(localSave))
                        {
                            await googleDrive.UploadAsync(instance, localSave, stream);
                        }

                        AnsiConsole.MarkupLine(
                            $" - [blue]{Markup.Escape(localSave.Name)}[/] [green]{Markup.Escape("==>")}[/] Uploaded newer local save to Google Drive.");
                    }
                    else if ((localSave is null && remoteSave is not null) || (localSave is not null &&
                                                                               remoteSave is not null &&
                                                                               DateTimeUtc.IsLessWithTolerance(
                                                                                   localSave.LastModified,
                                                                                   remoteSave.LastModified, Tolerance)))
                    {
                        using (var stream = await googleDrive.DownloadAsync(remoteSave))
                        {
                            await localDrive.UnpackAsync(instance, remoteSave, stream);
                        }

                        AnsiConsole.MarkupLine(
                            $" - [blue]{Markup.Escape(remoteSave.Name)}[/] [green]{Markup.Escape("<==")}[/] Downloaded newer Google Drive save to the local instance.");
                    }
                    else
                    {
                        AnsiConsole.MarkupLine(
                            $" - [blue]{Markup.Escape(localSave!.Name)}[/] [green]{Markup.Escape("---")}[/] Local and Google Drive copies are already in sync.");
                    }
                }
            });

        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine("[yellow]Synchronization complete.[/]");
    }
}

public abstract record ExitCode
{
    private readonly int _code;

    protected ExitCode(int code)
    {
        _code = code;
    }

    public static implicit operator int(ExitCode exitCode) => exitCode._code;

    public record Success() : ExitCode(0);

    public record Failure() : ExitCode(1);
}