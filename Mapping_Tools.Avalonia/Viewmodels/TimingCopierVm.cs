using System;
using System.IO;
using Mapping_Tools.Classes;
using Mapping_Tools.Classes.BeatmapHelper.BeatDivisors;
using Mapping_Tools.Classes.SystemTools;
using Mapping_Tools.Components.Domain;
using Newtonsoft.Json;

namespace Mapping_Tools.Viewmodels {
    public class TimingCopierVm : BindableBase {
        private string importPath;
        private string exportPath;
        private string resnapMode;
        private IBeatDivisor[] beatDivisors;

        public TimingCopierVm() {
            importPath = "";
            exportPath = "";
            resnapMode = "Number of beats between objects stays the same";
            beatDivisors = RationalBeatDivisor.GetDefaultBeatDivisors();

            ImportLoadCommand = new CommandImplementation(
                _ => {
                    try {
                        string path = IOHelper.GetCurrentBeatmap();
                        if (path != "") {
                            ImportPath = path;
                        }
                    } catch (Exception ex) {
                        ex.Show();
                    }
                });

            ImportBrowseCommand = new CommandImplementation(
                _ => {
                    try {
                        string[] paths = IOHelper.BeatmapFileDialog(restore: !SettingsManager.Settings.CurrentBeatmapDefaultFolder);
                        if (paths.Length != 0) {
                            ImportPath = paths[0];
                        }
                    } catch (Exception ex) {
                        ex.Show();
                    }
                });

            ExportLoadCommand = new CommandImplementation(
                _ => {
                    try {
                        string path = IOHelper.GetCurrentBeatmap();
                        if (path != "") {
                            ExportPath = path;
                        }
                    } catch (Exception ex) {
                        ex.Show();
                    }
                });

            ExportBrowseCommand = new CommandImplementation(
                _ => {
                    try {
                        string importPathDirectory = Directory.GetParent(ImportPath)?.FullName ?? "";
                        string[] paths = IOHelper.BeatmapFileDialog(importPathDirectory, true);
                        if (paths.Length != 0) {
                            ExportPath = string.Join("|", paths);
                        }
                    } catch (Exception ex) {
                        ex.Show();
                    }
                });
        }

        public string ImportPath {
            get => importPath;
            set => Set(ref importPath, value);
        }

        public string ExportPath {
            get => exportPath;
            set {
                if (Set(ref exportPath, value)) {
                    RaisePropertyChanged(nameof(ExportPathCountString));
                }
            }
        }

        public string ResnapMode {
            get => resnapMode;
            set => Set(ref resnapMode, value);
        }

        public IBeatDivisor[] BeatDivisors {
            get => beatDivisors;
            set {
                if (Set(ref beatDivisors, value)) {
                    RaisePropertyChanged(nameof(BeatDivisorsString));
                }
            }
        }

        [JsonIgnore]
        public string BeatDivisorsString {
            get => TimingHelperVm.FormatBeatDivisors(beatDivisors);
            set {
                var parsed = TimingHelperVm.ParseBeatDivisors(value);
                if (parsed != null) {
                    BeatDivisors = parsed;
                }
            }
        }

        [JsonIgnore]
        public string ExportPathCountString {
            get {
                int c = string.IsNullOrEmpty(exportPath) ? 0 : exportPath.Split('|').Length;
                return c == 1 ? $"({c}) map total" : $"({c}) maps total";
            }
        }

        [JsonIgnore]
        public string[] ResnapModes { get; } = {
            "Number of beats between objects stays the same",
            "Just resnap",
            "Don't move objects"
        };

        [JsonIgnore]
        public CommandImplementation ImportLoadCommand { get; }

        [JsonIgnore]
        public CommandImplementation ImportBrowseCommand { get; }

        [JsonIgnore]
        public CommandImplementation ExportLoadCommand { get; }

        [JsonIgnore]
        public CommandImplementation ExportBrowseCommand { get; }
    }
}
