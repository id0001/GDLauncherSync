using DocoptNet;
using GDLauncherSync.Commands;
using GDLauncherSync.Extensions;
using GDLauncherSync.Resources;

namespace GDLauncherSync;

public sealed record CommandLineParser
{
    public async Task<ParsedCommand> ParseAsync(string[] args)
    {
        var usage = await ResourceLoader.ReadDocOpt();
        return Docopt.CreateParser(usage)
            .DisableHelp()
            .Parse(args)
            .Match(
                parsedArgs => new ParsedCommand(
                    Resolve(parsedArgs, usage),
                    parsedArgs["--log"].IsTrue),
                result => new ParsedCommand(new ErrorCommand(result.Usage), false)
            );
    }

    private static Command Resolve(IDictionary<string, ArgValue> args, string usage)
    {
        if (args["--help"].IsTrue)
            return new HelpCommand(usage);

        if (args["--version"].IsTrue)
            return new VersionCommand($"GDLauncher sync {AppVersion.Current}");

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

public sealed record ParsedCommand(Command Command, bool LogEnabled);