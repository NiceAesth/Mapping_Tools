using System.Linq;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Mapping_Tools.Classes.SystemTools;

namespace Mapping_Tools.Views.HitsoundStudio {
    public static class HitsoundUiHelper {
        private static readonly FilePickerFileType sampleFileType = new("Sample files") {
            Patterns = new[] { "*.wav", "*.ogg", "*.sf2" }
        };

        private static readonly FilePickerFileType midiFileType = new("MIDI files") {
            Patterns = new[] { "*.mid" }
        };

        private static readonly FilePickerFileType audioFileType = new("Audio files") {
            Patterns = new[] { "*.wav", "*.ogg" }
        };

        private static string[] OpenFileDialog(bool multiselect, params FilePickerFileType[] filter) {
            return UiThreadHelper.RunSync(async () => {
                var files = await MainWindow.AppWindow.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions {
                    AllowMultiple = multiselect,
                    FileTypeFilter = filter
                });
                return files.Select(o => o.TryGetLocalPath()).Where(o => o != null).ToArray();
            });
        }

        public static string SampleFileDialog() {
            var paths = OpenFileDialog(false, sampleFileType);
            return paths.Length > 0 ? paths[0] : string.Empty;
        }

        public static string MidiFileDialog() {
            var paths = OpenFileDialog(false, midiFileType);
            return paths.Length > 0 ? paths[0] : string.Empty;
        }

        public static string[] AudioFileDialog(bool multiselect = false) {
            return OpenFileDialog(multiselect, audioFileType);
        }

        public static double GetDouble(this TextBox textBox, double defaultValue = -1) {
            try {
                return TypeConverters.ParseDouble(textBox.Text);
            } catch {
                return defaultValue;
            }
        }

        public static int GetInt(this TextBox textBox, int defaultValue = -1) {
            try {
                return TypeConverters.ParseInt(textBox.Text);
            } catch {
                return defaultValue;
            }
        }

        public static void OpenInShell(string path) {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) {
                UseShellExecute = true
            });
        }
    }
}
