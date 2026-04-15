namespace GDLauncherSync.Commands;

public record VersionCommand(string VersionMessage) : Command
{
    public override Task<ExitCode> InvokeAsync()
    {
        AnsiConsole.WriteLine(VersionMessage);

        return Task.FromResult<ExitCode>(new ExitCode.Success());
    }
}
