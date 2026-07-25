using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using Mapping_Tools.Classes.BeatmapHelper;
using Mapping_Tools.Classes.ToolHelpers;

namespace Mapping_Tools.Classes.SystemTools {
    public class IOHelper {
        private static IStorageProvider StorageProvider => MainWindow.AppWindow.StorageProvider;

        private static readonly FilePickerFileType beatmapFileType = new("osu! files") {
            Patterns = new[] { "*.osu", "*.osb" }
        };

        private static readonly FilePickerFileType jsonFileType = new("JSON File") {
            Patterns = new[] { "*.json" }
        };

        private static readonly FilePickerFileType configFileType = new("Config files") {
            Patterns = new[] { "*.cfg" }
        };

        private static readonly FilePickerFileType zipFileType = new("Zip files") {
            Patterns = new[] { "*.zip" }
        };

        public static string ZipFileDialog(string initialDirectory = "") {
            var paths = OpenFileDialog(initialDirectory, false, zipFileType);
            return paths.Length != 0 ? paths[0] : "";
        }

        private static async Task<IStorageFolder> GetFolder(string path) {
            return string.IsNullOrWhiteSpace(path) ? null : await StorageProvider.TryGetFolderFromPathAsync(path);
        }

        private static string[] OpenFileDialog(string initialDirectory, bool multiselect, params FilePickerFileType[] filter) {
            return UiThreadHelper.RunSync(async () => {
                var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions {
                    AllowMultiple = multiselect,
                    FileTypeFilter = filter,
                    SuggestedStartLocation = await GetFolder(initialDirectory)
                });
                return files.Select(o => o.TryGetLocalPath()).Where(o => o != null).ToArray();
            });
        }

        public static string FolderDialog(string initialDirectory = "") {
            return UiThreadHelper.RunSync(async () => {
                var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions {
                    AllowMultiple = false,
                    SuggestedStartLocation = await GetFolder(initialDirectory)
                });
                return folders.Count > 0 ? folders[0].TryGetLocalPath() ?? string.Empty : string.Empty;
            });
        }

        public static string SaveProjectDialog(string initialDirectory = "") {
            return UiThreadHelper.RunSync(async () => {
                var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions {
                    Title = "Save a project",
                    DefaultExtension = "json",
                    FileTypeChoices = new List<FilePickerFileType> { jsonFileType },
                    SuggestedStartLocation = await GetFolder(initialDirectory)
                });
                return file?.TryGetLocalPath() ?? string.Empty;
            });
        }

        public static string LoadProjectDialog(string initialDirectory = "") {
            var paths = OpenFileDialog(initialDirectory, false, jsonFileType);
            return paths.Length > 0 ? paths[0] : string.Empty;
        }

        public static string FileDialog() {
            var paths = OpenFileDialog("", false, FilePickerFileTypes.All);
            return paths.Length > 0 ? paths[0] : string.Empty;
        }

        public static string ConfigFileDialog(string initialDirectory = "") {
            var paths = OpenFileDialog(initialDirectory, false, configFileType);
            return paths.Length > 0 ? paths[0] : string.Empty;
        }

        public static string[] BeatmapFileDialog(bool multiselect = false, bool restore = false) {
            string path = MainWindow.AppWindow.GetCurrentMaps()[0];
            string initialDirectory = restore ? "" : path != "" ? Editor.GetParentFolder(path) : SettingsManager.GetSongsPath();
            return BeatmapFileDialog(initialDirectory, multiselect);
        }

        public static string[] BeatmapFileDialog(string initialDirectory, bool multiselect = false) {
            return OpenFileDialog(initialDirectory, multiselect, beatmapFileType);
        }

        public static string GetCurrentBeatmap() {
            string path;
            try {
                lock (EditorReaderStuff.EditorReaderLock) {
                    var reader = EditorReaderStuff.GetEditorReader();
                    reader.SetProcess(EditorReaderStuff.GetOsuProcess());
                    reader.FetchHOM();
                    reader.FetchBeatmap();
                    path = EditorReaderStuff.GetCurrentBeatmap(reader);
                }
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
                Console.WriteLine(ex.StackTrace);
                throw;
            }

            return path;
        }

        public static string GetCurrentBeatmapOrCurrentBeatmap(bool updateCurrentBeatmap = true) {
            try {
                string path = GetCurrentBeatmap();

                if (File.Exists(path)) {
                    if (updateCurrentBeatmap) {
                        MainWindow.AppWindow.SetCurrentMapsString(path);
                    }

                    return path;
                }
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
                Console.WriteLine(ex.StackTrace);
            }

            return MainWindow.AppWindow.GetCurrentMaps()[0];
        }

        public static void ReplaceSettingTypePaths(string path, Tuple<string, string>[] replacements) {
            if (replacements.Length == 0) return;

            var contents = File.ReadAllText(path);

            foreach (var (oldPath, newPath) in replacements) {
                contents = contents.Replace(oldPath, newPath);
            }

            File.WriteAllText(path, contents);
        }
    }
}
