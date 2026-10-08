using GDLauncherSync;
using GDLauncherSync.Logging;

LogCapture? logCapture = null;

try
{
    var parser = new CommandLineParser();
    var parsedCommand = await parser.ParseAsync(args);
    logCapture = parsedCommand.LogEnabled ? LogCapture.Start() : null;
    return await parsedCommand.Command.InvokeAsync();
}
catch (Exception ex)
{
#if DEBUG
    AnsiConsole.WriteException(ex);
#else
    AnsiConsole.MarkupLine($"[red]{Markup.Escape(ex.Message)}[/]");
#endif
    return 1;
}
finally
{
    logCapture?.Dispose();
}