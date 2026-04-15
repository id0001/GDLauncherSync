using GDLauncherSync.Resources;

namespace GDLauncherSync.Extensions;

public static class ResourceLoaderExtensions
{
    extension(ResourceLoader)
    {
        public static async Task<string> ReadDocOpt() =>
            await ResourceLoader.ReadStringAsync("GDLauncherSync.Resources.docopt.txt");
    }
}