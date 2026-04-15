namespace GDLauncherSync.Commands;

public record ErrorCommand(string Usage) : Command
{
    public override Task<ExitCode> InvokeAsync()
    {
        AnsiConsole.WriteLine(Usage);

        return Task.FromResult<ExitCode>(new ExitCode.Failure());
    }
}
