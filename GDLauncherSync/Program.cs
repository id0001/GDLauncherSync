using GDLauncherSync;

try
{
    var parser = new CommandLineParser();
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