using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using Mapping_Tools.Classes;
using Mapping_Tools.Classes.BeatmapHelper;
using Mapping_Tools.Classes.MathUtil;
using Mapping_Tools.Classes.SystemTools;
using Mapping_Tools.Components.Domain;
using Newtonsoft.Json;

namespace Mapping_Tools.Viewmodels {
    public class MetadataManagerVm : BindableBase {
        private bool beatmapFileNameOverflowError;
        private bool tagsOverflowError;

        private string importPath;
        private string exportPath;

        private string artist;
        private string romanisedArtist;
        private string title;
        private string romanisedTitle;
        private string beatmapCreator;
        private string source;
        private string tags;
        private bool removeDuplicateTags;
        private bool resetIds;

        private double previewTime;
        private bool useComboColours;
        private ObservableCollection<ComboColour> comboColours;
        private ObservableCollection<SpecialColour> specialColours;

        public MetadataManagerVm() {
            importPath = "";
            exportPath = "";
            removeDuplicateTags = true;

            useComboColours = true;
            ComboColours = new ObservableCollection<ComboColour>();
            SpecialColours = new ObservableCollection<SpecialColour>();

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
                    var paths = IOHelper.BeatmapFileDialog(restore: !SettingsManager.Settings.CurrentBeatmapDefaultFolder);
                    if (paths.Length != 0) {
                        ImportPath = paths[0];
                    }
                });

            ImportCommand = new CommandImplementation(
                _ => {
                    ImportFromBeatmap(ImportPath);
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
                        var importPathDirectory = string.IsNullOrWhiteSpace(ImportPath)
                            ? string.Empty
                            : Directory.GetParent(ImportPath)?.FullName ?? string.Empty;

                        var paths = IOHelper.BeatmapFileDialog(importPathDirectory, true);
                        if (paths.Length != 0) {
                            ExportPath = string.Join("|", paths);
                        }
                    } catch (Exception ex) {
                        ex.Show();
                    }
                });

            AddCommand = new CommandImplementation(_ => {
                if (ComboColours.Count >= 8) return;
                ComboColours.Add(ComboColours.Count > 0
                    ? new ComboColour(ComboColours[ComboColours.Count - 1].Color)
                    : new ComboColour(Colour.White));
            });

            RemoveCommand = new CommandImplementation(_ => {
                if (ComboColours.Count > 0) {
                    ComboColours.RemoveAt(ComboColours.Count - 1);
                }
            });

            AddSpecialCommand = new CommandImplementation(_ => {
                SpecialColours.Add(SpecialColours.Count > 0
                    ? new SpecialColour(SpecialColours[SpecialColours.Count - 1].Color)
                    : new SpecialColour(Colour.White));
            });

            RemoveSpecialCommand = new CommandImplementation(_ => {
                if (SpecialColours.Count > 0) {
                    SpecialColours.RemoveAt(SpecialColours.Count - 1);
                }
            });

            PropertyChanged += OnPropertyChanged;
        }

        private void OnPropertyChanged(object sender, PropertyChangedEventArgs e) {
            if (e.PropertyName == nameof(RomanisedArtist) || e.PropertyName == nameof(RomanisedTitle) || e.PropertyName == nameof(BeatmapCreator)) {
                var length = 13 + (RomanisedArtist?.Length ?? 0) + (RomanisedTitle?.Length ?? 0) + (BeatmapCreator?.Length ?? 0);
                BeatmapFileNameOverflowError = length > 255;
            }
        }

        private void ImportFromBeatmap(string beatmapPath) {
            try {
                var editor = new BeatmapEditor(beatmapPath);
                var beatmap = editor.Beatmap;

                Artist = beatmap.Metadata.TryGetValue("ArtistUnicode", out TValue artistUnicodeValue) ? artistUnicodeValue.Value : string.Empty;
                RomanisedArtist = beatmap.Metadata.TryGetValue("Artist", out TValue artistValue) ? artistValue.Value : string.Empty;
                Title = beatmap.Metadata.TryGetValue("TitleUnicode", out TValue titleUnicodeValue) ? titleUnicodeValue.Value : string.Empty;
                RomanisedTitle = beatmap.Metadata.TryGetValue("Title", out TValue titleValue) ? titleValue.Value : string.Empty;
                BeatmapCreator = beatmap.Metadata.TryGetValue("Creator", out TValue creatorValue) ? creatorValue.Value : string.Empty;
                Source = beatmap.Metadata.TryGetValue("Source", out TValue sourceValue) ? sourceValue.Value : string.Empty;
                Tags = beatmap.Metadata.TryGetValue("Tags", out TValue tagsValue) ? tagsValue.Value : string.Empty;

                PreviewTime = beatmap.General.TryGetValue("PreviewTime", out TValue previewTimeValue) ? previewTimeValue.DoubleValue : -1;
                ComboColours = new ObservableCollection<ComboColour>(beatmap.ComboColours);
                SpecialColours.Clear();
                foreach (var specialColour in beatmap.SpecialColours) {
                    SpecialColours.Add(new SpecialColour(specialColour.Value.Color, specialColour.Key));
                }
            }
            catch (Exception ex) {
                ex.Show();
            }
        }

        private static string RemoveDuplicateTags(string tagsString) {
            if (tagsString == null) return null;
            string[] tagsArray = tagsString.Split(' ');
            return string.Join(" ", new HashSet<string>(tagsArray));
        }

        public string ImportPath {
            get => importPath;
            set => Set(ref importPath, value);
        }

        public string ExportPath {
            get => exportPath;
            set => Set(ref exportPath, value);
        }

        public string Artist {
            get => artist;
            set => Set(ref artist, value);
        }

        public string RomanisedArtist {
            get => romanisedArtist;
            set => Set(ref romanisedArtist, value);
        }

        public string Title {
            get => title;
            set => Set(ref title, value);
        }

        public string RomanisedTitle {
            get => romanisedTitle;
            set => Set(ref romanisedTitle, value);
        }

        public string BeatmapCreator {
            get => beatmapCreator;
            set => Set(ref beatmapCreator, value);
        }

        public string Source {
            get => source;
            set => Set(ref source, value);
        }

        public string Tags {
            get => tags;
            set {
                if (tags == value)
                    return;
                tags = value;
                if (removeDuplicateTags)
                    tags = RemoveDuplicateTags(value);
                TagsOverflowError = tags != null && (tags.Length > 1024 || tags.Split(' ').Length > 100);
                RaisePropertyChanged();
            }
        }

        public bool DoRemoveDuplicateTags {
            get => removeDuplicateTags;
            set {
                if (removeDuplicateTags == value)
                    return;
                removeDuplicateTags = value;
                if (removeDuplicateTags)
                    Tags = RemoveDuplicateTags(Tags);
                RaisePropertyChanged();
            }
        }

        public bool ResetIds {
            get => resetIds;
            set => Set(ref resetIds, value);
        }

        public double PreviewTime {
            get => previewTime;
            set => Set(ref previewTime, value);
        }

        public bool UseComboColours {
            get => useComboColours;
            set => Set(ref useComboColours, value);
        }

        public ObservableCollection<ComboColour> ComboColours {
            get => comboColours;
            set => Set(ref comboColours, value);
        }

        public ObservableCollection<SpecialColour> SpecialColours {
            get => specialColours;
            set => Set(ref specialColours, value);
        }

        [JsonIgnore]
        public bool BeatmapFileNameOverflowError {
            get => beatmapFileNameOverflowError;
            set => Set(ref beatmapFileNameOverflowError, value);
        }

        [JsonIgnore]
        public bool TagsOverflowError {
            get => tagsOverflowError;
            set => Set(ref tagsOverflowError, value);
        }

        [JsonIgnore]
        public CommandImplementation ImportLoadCommand { get; }
        [JsonIgnore]
        public CommandImplementation ImportBrowseCommand { get; }
        [JsonIgnore]
        public CommandImplementation ImportCommand { get; }
        [JsonIgnore]
        public CommandImplementation ExportLoadCommand { get; }
        [JsonIgnore]
        public CommandImplementation ExportBrowseCommand { get; }

        [JsonIgnore]
        public CommandImplementation AddCommand { get; }
        [JsonIgnore]
        public CommandImplementation RemoveCommand { get; }
        [JsonIgnore]
        public CommandImplementation AddSpecialCommand { get; }
        [JsonIgnore]
        public CommandImplementation RemoveSpecialCommand { get; }
    }
}
