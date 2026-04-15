namespace GDLauncherSync.Commands;

public sealed record HelpCommand(string HelpMessage) : Command
{
    public override Task<ExitCode> InvokeAsync()
    {
        AnsiConsole.WriteLine(HelpMessage);

        return Task.FromResult<ExitCode>(new ExitCode.Success());
    }
}