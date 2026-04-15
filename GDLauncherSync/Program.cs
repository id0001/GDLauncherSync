using GDLauncherSync;

const string Version = "0.3.0";

try
{
    var parser = new CommandLineParser(Version);
    var command = await parser.ParseAsync(args);
    return await command.InvokeAsync();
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