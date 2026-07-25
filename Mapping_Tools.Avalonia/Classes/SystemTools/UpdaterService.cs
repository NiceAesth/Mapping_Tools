using System;
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;

namespace Mapping_Tools.Classes.SystemTools {
    public static class UpdaterService {
        private const string LatestReleaseApi = "https://api.github.com/repos/khang06/Mapping_Tools/releases/latest";

        public static async Task CheckForUpdates() {
            try {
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
            } catch (Exception ex) {
                Console.Error.WriteLine($"Update check failed: {ex.Message}");
            }
        }

        private static Version normalize(Version v) =>
            new(v.Major, v.Minor, Math.Max(0, v.Build));
    }
}
