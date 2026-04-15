using DocoptNet;
using GDLauncherSync.Commands;
using GDLauncherSync.Extensions;
using GDLauncherSync.Resources;

namespace GDLauncherSync;

public sealed record CommandLineParser(string Version)
{
    public async Task<Command> ParseAsync(string[] args)
    {
        var usage = await ResourceLoader.ReadDocOpt();
        return Docopt.CreateParser(usage)
            .WithVersion($"GDLauncher sync {Version}")
            .Parse(args)
            .Match(Resolve,
                result => new HelpCommand(result.Help),
                result => new VersionCommand(result.Version),
                result => new ErrorCommand(result.Usage)
            );
    }

    private static Command Resolve(IDictionary<string, ArgValue> args)
    {
        if (args["sync"].IsTrue)
            return new SyncCommand(args["<instance>"].ToString());

        if (args["list"].IsTrue)
        {
            if (args["remote"].IsTrue)
                return new ListRemoteCommand();

            return new ListLocalCommand();
        }

        return new InteractiveSyncCommand();
    }
}
