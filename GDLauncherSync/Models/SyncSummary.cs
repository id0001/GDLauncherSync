namespace GDLauncherSync.Models;
public sealed class SyncSummary
{
    public SyncSummary(IReadOnlyList<SyncItemResult> items)
    {
        Items = items;
    }
    public IReadOnlyList<SyncItemResult> Items { get; }
    public int UploadedCount => Items.Count(item => item.Outcome == SyncOutcome.Uploaded);
    public int DownloadedCount => Items.Count(item => item.Outcome == SyncOutcome.Downloaded);
    public int SkippedCount => Items.Count(item => item.Outcome == SyncOutcome.Skipped);
}
