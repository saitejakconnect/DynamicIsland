using Velopack;
using Velopack.Sources;

namespace DynamicIsland;

/// <summary>Checks GitHub Releases for a newer version, downloads it silently and applies it on next restart.</summary>
public static class Updater
{
    // TODO: set this to the GitHub repo that hosts the Velopack releases.
    public const string RepoUrl = "https://github.com/saitejakconnect/DynamicIsland";

    public static async Task CheckAndDownloadAsync()
    {
        try
        {
            var mgr = new UpdateManager(new GithubSource(RepoUrl, null, false));
            if (!mgr.IsInstalled) return; // running from IDE / unpackaged

            var update = await mgr.CheckForUpdatesAsync();
            if (update == null) return;

            await mgr.DownloadUpdatesAsync(update);
            mgr.ApplyUpdatesAndRestart(update);
        }
        catch
        {
            // Offline or repo unreachable: try again at next interval.
        }
    }
}
