using DocoptNet;

namespace GDLauncherSync.ConsoleUi;
public enum CommandKind
{
    Interactive,
    Help,
    ListInstances,
    Sync,
    ListRemote,
    Download
}
public sealed class CommandLineOptions
{
    private const string Usage = """
GDLauncherSync

Usage:
  GDLauncherSync [--help]
  GDLauncherSync list-instances [--root=<path>] [--config=<path>]
  GDLauncherSync sync --instance=<selector> [--root=<path>] [--config=<path>]
  GDLauncherSync list-remote --instance=<selector> [--config=<path>]
  GDLauncherSync download --instance=<selector> --save=<saveName> [--config=<path>]

Options:
  -h --help                Show this screen.
  --config=<path>          Path to appsettings.json.
  --root=<path>            Override GDLauncher root path.
  --instance=<selector>    Instance name, instance ID, or list number.
  --save=<saveName>        Save name when using download.
""";

    public CommandKind Command { get; init; } = CommandKind.Interactive;
    public string? ConfigPath { get; init; }
    public string? GdLauncherRootPathOverride { get; init; }
    public string? InstanceSelector { get; init; }
    public string? SaveName { get; init; }
    public static CommandLineOptions Parse(string[] args)
    {
        IDictionary<string, ValueObject> parsed;
        try
        {
            parsed = new Docopt().Apply(Usage, args, exit: false, help: false, version: "GDLauncherSync", optionsFirst: false)
                ?? throw new ArgumentException("DocOpt did not return parsed arguments.");
        }
        catch (Exception exception)
        {
            throw new ArgumentException($"Invalid arguments. Use --help to see supported commands. {exception.Message}");
        }

        var command = ResolveCommand(parsed);

        return new CommandLineOptions
        {
            Command = command,
            ConfigPath = GetString(parsed, "--config"),
            GdLauncherRootPathOverride = GetString(parsed, "--root"),
            InstanceSelector = GetString(parsed, "--instance"),
            SaveName = GetString(parsed, "--save")
        };
    }

    public static void PrintHelp()
    {
        Console.WriteLine(Usage);
        Console.WriteLine();
        Console.WriteLine("Interactive mode is synchronization-focused. Use CLI commands for remote save listing and named downloads.");
    }

    private static CommandKind ResolveCommand(IDictionary<string, ValueObject> parsed)
    {
        if (IsTrue(parsed, "--help"))
        {
            return CommandKind.Help;
        }

        if (IsTrue(parsed, "list-instances"))
        {
            return CommandKind.ListInstances;
        }

        if (IsTrue(parsed, "sync"))
        {
            return CommandKind.Sync;
        }

        if (IsTrue(parsed, "list-remote"))
        {
            return CommandKind.ListRemote;
        }

        return IsTrue(parsed, "download") ? CommandKind.Download : CommandKind.Interactive;
    }

    private static bool IsTrue(IDictionary<string, ValueObject> parsed, string key) =>
        parsed.TryGetValue(key, out var value) && value.IsTrue;

    private static string? GetString(IDictionary<string, ValueObject> parsed, string key)
    {
        if (!parsed.TryGetValue(key, out var value) || value.IsNullOrEmpty)
        {
            return null;
        }

        var parsedValue = value.Value?.ToString();
        return string.IsNullOrWhiteSpace(parsedValue) ? null : parsedValue;
    }
}
