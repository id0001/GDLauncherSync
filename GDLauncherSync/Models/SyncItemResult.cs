namespace GDLauncherSync.Models;
public sealed record SyncItemResult(
    string SaveName,
    SyncOutcome Outcome,
    string Details);
