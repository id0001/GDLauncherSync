namespace GDLauncherSync.Models;

public abstract record Instance(string Name)
{
    public override string ToString() => Name;
}

public sealed record LocalInstance(string Name, string Path) : Instance(Name)
{
    public override string ToString() => Name;
}

public sealed record RemoteInstance(string Name, string FolderId) : Instance(Name)
{
    public override string ToString() => Name;
}
