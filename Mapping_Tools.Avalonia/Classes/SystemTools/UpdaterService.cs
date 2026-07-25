using System;
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using Velopack;
using Velopack.Sources;

namespace Mapping_Tools.Classes.SystemTools {
    public static class UpdaterService {
        private const string RepositoryUrl = "https://github.com/khang06/Mapping_Tools";
        private const string LatestReleaseApi = "https://api.github.com/repos/khang06/Mapping_Tools/releases/latest";

        public static string VersionLabel {
            get {
                try {
                    var manager = CreateUpdateManager();
                    if (manager.IsInstalled) {
                        return manager.CurrentVersion?.ToFullString() ?? localVersion();
                    }
                } catch (Exception) {
                }

                return localVersion();
            }
        }

        public static async Task CheckForUpdates() {
            try {
                var manager = CreateUpdateManager();

                if (!manager.IsInstalled) {
                    await CheckForUpdatesPortable();
                    return;
                }

                var update = await manager.CheckForUpdatesAsync();
                if (update == null) return;

                var version = update.TargetFullRelease.Version.ToFullString();
                var result = CoreMessages.ShowYesNo(
                    $"Mapping Tools {version} is available (you have {VersionLabel}). Download and install it now?",
                    "Update available");

                if (result != CoreMessageResult.Yes) return;

                await manager.DownloadUpdatesAsync(update);

                var restart = CoreMessages.ShowYesNo(
                    "The update is ready. Restart Mapping Tools to apply it?",
                    "Update downloaded");

                if (restart == CoreMessageResult.Yes) {
                    manager.ApplyUpdatesAndRestart(update);
                } else {
                    manager.WaitExitThenApplyUpdates(update);
                }
            } catch (Exception ex) {
                Console.Error.WriteLine($"Update check failed: {ex.Message}");
            }
        }

        private static async Task CheckForUpdatesPortable() {
            string response = await MainWindow.HttpClient.GetStringAsync(LatestReleaseApi);
            using var json = JsonDocument.Parse(response);

            string tag = json.RootElement.GetProperty("tag_name").GetString();
            string url = json.RootElement.GetProperty("html_url").GetString();
            if (string.IsNullOrEmpty(tag) || string.IsNullOrEmpty(url))
                return;

            if (!Version.TryParse(tag.TrimStart('v', 'V'), out var latest))
                return;

            var current = Assembly.GetExecutingAssembly().GetName().Version;
            if (current == null || normalize(latest) <= normalize(current))
                return;

            var result = CoreMessages.ShowYesNo(
                $"Mapping Tools {tag} is available (you have {current.ToString(3)}). Open the download page?",
                "Update available");

            if (result == CoreMessageResult.Yes) {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
        }

        private static UpdateManager CreateUpdateManager() {
            return new UpdateManager(new GithubSource(RepositoryUrl, null, false));
        }

        private static string localVersion() {
            var current = Assembly.GetExecutingAssembly().GetName().Version;
            return current == null ? "unknown" : current.ToString(3);
        }

        private static Version normalize(Version v) =>
            new(v.Major, v.Minor, Math.Max(0, v.Build));
    }
}
