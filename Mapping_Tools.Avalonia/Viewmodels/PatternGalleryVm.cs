using Mapping_Tools.Classes;
using Mapping_Tools.Classes.BeatmapHelper;
using Mapping_Tools.Classes.BeatmapHelper.BeatDivisors;
using Mapping_Tools.Classes.MathUtil;
using Mapping_Tools.Classes.SystemTools;
using Mapping_Tools.Classes.ToolHelpers;
using Mapping_Tools.Classes.Tools.PatternGallery;
using Mapping_Tools.Components.Dialogs;
using Mapping_Tools.Components.Domain;
using Mapping_Tools.Dialogs;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Mapping_Tools.Viewmodels {
    public class PatternGalleryVm : BindableBase {
        private string collectionName;
        public string CollectionName {
            get => collectionName;
            set => Set(ref collectionName, value);
        }

        private ObservableCollection<OsuPattern> patterns;
        public ObservableCollection<OsuPattern> Patterns {
            get => patterns;
            set {
                if (Set(ref patterns, value)) {
                    if (patterns != null) {
                        patterns.CollectionChanged += (_, _) => RefreshPatternsView();
                    }
                    RefreshPatternsView();
                }
            }
        }

        public OsuPatternFileHandler FileHandler { get; set; }

        [JsonIgnore]
        public OsuPatternMaker OsuPatternMaker { get; set; }

        [JsonIgnore]
        public OsuPatternPlacer OsuPatternPlacer { get; set; }

        [JsonIgnore]
        public ObservableCollection<OsuPattern> FilteredPatterns { get; } = new();

        [JsonIgnore]
        public ObservableCollection<PatternGalleryGroup> FilteredPatternGroups { get; } = new();

        private readonly Dictionary<string, bool> groupExpansionStates = new();

        private string searchFilter = string.Empty;
        [JsonIgnore]
        public string SearchFilter {
            get => searchFilter;
            set {
                if (Set(ref searchFilter, value)) {
                    RefreshPatternsView();
                }
            }
        }

        [JsonIgnore]
        public string[] SortableProperties { get; } = { "Name", "Creation time", "Last used time", "Usage count", "Object count", "Duration", "Beat length" };

        private string sortProperty = "Creation time";
        [JsonIgnore]
        public string SortProperty {
            get => sortProperty;
            set {
                if (Set(ref sortProperty, value)) {
                    RefreshPatternsView();
                }
            }
        }

        private int sortDirection;
        [JsonIgnore]
        public int SortDirection {
            get => sortDirection;
            set {
                if (Set(ref sortDirection, value)) {
                    RefreshPatternsView();
                }
            }
        }

        #region Options

        private ExportTimeMode exportTimeMode;
        public ExportTimeMode ExportTimeMode {
            get => exportTimeMode;
            set {
                if (Set(ref exportTimeMode, value)) {
                    RaisePropertyChanged(nameof(CustomExportTimeVisible));
                }
            }
        }

        [JsonIgnore]
        public IEnumerable<ExportTimeMode> ExportTimeModes =>
            Enum.GetValues(typeof(ExportTimeMode)).Cast<ExportTimeMode>();

        private double customExportTime;
        public double CustomExportTime {
            get => customExportTime;
            set => Set(ref customExportTime, value);
        }

        [JsonIgnore]
        public bool CustomExportTimeVisible => ExportTimeMode == ExportTimeMode.Custom;

        public double Padding {
            get => OsuPatternPlacer.Padding;
            set {
                if (Set(ref OsuPatternPlacer.Padding, value)) {
                    OsuPatternMaker.Padding = value;
                }
            }
        }

        public double PartingDistance {
            get => OsuPatternPlacer.PartingDistance;
            set => Set(ref OsuPatternPlacer.PartingDistance, value);
        }

        public PatternOverwriteMode PatternOverwriteMode {
            get => OsuPatternPlacer.PatternOverwriteMode;
            set => Set(ref OsuPatternPlacer.PatternOverwriteMode, value);
        }

        [JsonIgnore]
        public IEnumerable<PatternOverwriteMode> PatternOverwriteModes =>
            Enum.GetValues(typeof(PatternOverwriteMode)).Cast<PatternOverwriteMode>();

        public TimingOverwriteMode TimingOverwriteMode {
            get => OsuPatternPlacer.TimingOverwriteMode;
            set => Set(ref OsuPatternPlacer.TimingOverwriteMode, value);
        }

        [JsonIgnore]
        public IEnumerable<TimingOverwriteMode> TimingOverwriteModes =>
            Enum.GetValues(typeof(TimingOverwriteMode)).Cast<TimingOverwriteMode>();

        public bool IncludeHitsounds {
            get => OsuPatternPlacer.IncludeHitsounds;
            set => Set(ref OsuPatternPlacer.IncludeHitsounds, value);
        }

        public bool IncludeKiai {
            get => OsuPatternPlacer.IncludeKiai;
            set => Set(ref OsuPatternPlacer.IncludeKiai, value);
        }

        public bool ScaleToNewCircleSize {
            get => OsuPatternPlacer.ScaleToNewCircleSize;
            set => Set(ref OsuPatternPlacer.ScaleToNewCircleSize, value);
        }

        public bool ScaleToNewTiming {
            get => OsuPatternPlacer.ScaleToNewTiming;
            set => Set(ref OsuPatternPlacer.ScaleToNewTiming, value);
        }

        public bool SnapToNewTiming {
            get => OsuPatternPlacer.SnapToNewTiming;
            set => Set(ref OsuPatternPlacer.SnapToNewTiming, value);
        }

        public IBeatDivisor[] BeatDivisors {
            get => OsuPatternPlacer.BeatDivisors;
            set => Set(ref OsuPatternPlacer.BeatDivisors, value);
        }

        public bool FixGlobalSv {
            get => OsuPatternPlacer.FixGlobalSv;
            set => Set(ref OsuPatternPlacer.FixGlobalSv, value);
        }

        public bool FixBpmSv {
            get => OsuPatternPlacer.FixBpmSv;
            set => Set(ref OsuPatternPlacer.FixBpmSv, value);
        }

        public bool FixColourHax {
            get => OsuPatternPlacer.FixColourHax;
            set => Set(ref OsuPatternPlacer.FixColourHax, value);
        }

        public bool FixStackLeniency {
            get => OsuPatternPlacer.FixStackLeniency;
            set => Set(ref OsuPatternPlacer.FixStackLeniency, value);
        }

        public bool FixTickRate {
            get => OsuPatternPlacer.FixTickRate;
            set => Set(ref OsuPatternPlacer.FixTickRate, value);
        }

        public double CustomScale {
            get => OsuPatternPlacer.CustomScale;
            set => Set(ref OsuPatternPlacer.CustomScale, value);
        }

        public double CustomRotate {
            get => MathHelper.RadiansToDegrees(OsuPatternPlacer.CustomRotate);
            set => Set(ref OsuPatternPlacer.CustomRotate, MathHelper.DegreesToRadians(value));
        }

        #endregion

        [JsonIgnore]
        public CommandImplementation AddCodeCommand { get; }
        [JsonIgnore]
        public CommandImplementation AddFileCommand { get; }
        [JsonIgnore]
        public CommandImplementation AddSelectedCommand { get; }
        [JsonIgnore]
        public CommandImplementation RemoveCommand { get; }
        [JsonIgnore]
        public CommandImplementation OpenExplorerSelectedCommand { get; }
        [JsonIgnore]
        public CommandImplementation ShowDetailsCommand { get; }
        [JsonIgnore]
        public CommandImplementation SetGroupCommand { get; }

        [JsonIgnore]
        public string[] Paths { get; set; }
        [JsonIgnore]
        public bool Quick { get; set; }

        public PatternGalleryVm() {
            CollectionName = @"My Pattern Collection";
            Patterns = new ObservableCollection<OsuPattern>();
            FileHandler = new OsuPatternFileHandler();
            OsuPatternMaker = new OsuPatternMaker();
            OsuPatternPlacer = new OsuPatternPlacer();

            ExportTimeMode = ExportTimeMode.Current;
            CustomExportTime = 0;

            AddCodeCommand = new CommandImplementation(
                async _ => {
                    try {
                        var viewModel = new PatternCodeImportVm {
                            Name = $"Pattern {Patterns.Count + 1}"
                        };

                        var dialog = new PatternGalleryCodeImportDialog(viewModel);
                        var result = await dialog.ShowDialog<bool>(MainWindow.AppWindow);

                        if (!result) return;

                        var hitObjects = new List<HitObject>();
                        foreach (string o in Regex.Split(viewModel.HitObjects ?? string.Empty, "\r\n|\r|\n")) {
                            try {
                                if (string.IsNullOrWhiteSpace(o)) continue;
                                hitObjects.Add(new HitObject(o.Trim()));
                            } catch (Exception ex) { Console.WriteLine(ex); }
                        }
                        var timingPoints = new List<TimingPoint>();
                        foreach (string o in Regex.Split(viewModel.TimingPoints ?? string.Empty, "\r\n|\r|\n")) {
                            try {
                                if (string.IsNullOrWhiteSpace(o)) continue;
                                timingPoints.Add(new TimingPoint(o.Trim()));
                            } catch (Exception ex) { Console.WriteLine(ex); }
                        }

                        if (hitObjects.Count == 0) {
                            await MessageDialog.ShowAsync("At least one valid hit object is required.", "Pattern Gallery");
                            return;
                        }

                        var pattern = OsuPatternMaker.FromObjectsWithSave(
                            hitObjects, timingPoints, FileHandler, viewModel.Name ?? string.Empty, null, viewModel.GlobalSv, viewModel.GameMode);
                        Patterns.Add(pattern);
                    } catch (Exception ex) {
                        ex.Show();
                    }
                });
            AddFileCommand = new CommandImplementation(
                async _ => {
                    try {
                        var viewModel = new PatternFileImportVm {
                            Name = $"Pattern {Patterns.Count + 1}"
                        };

                        var dialog = new PatternGalleryFileImportDialog(viewModel);
                        var result = await dialog.ShowDialog<bool>(MainWindow.AppWindow);

                        if (!result) return;

                        var pattern = OsuPatternMaker.FromFileWithSave(
                            viewModel.FilePath ?? string.Empty, FileHandler, viewModel.Name ?? string.Empty,
                            viewModel.Filter ?? string.Empty, viewModel.StartTime, viewModel.EndTime);
                        Patterns.Add(pattern);
                    } catch (Exception ex) {
                        ex.Show();
                    }
                });
            AddSelectedCommand = new CommandImplementation(
                async _ => {
                    try {
                        var dialog = new PatternGalleryNameDialog("Add pattern from selection", "Name",
                            $"Pattern {Patterns.Count + 1}");
                        var name = await dialog.ShowDialog<string>(MainWindow.AppWindow);

                        if (name is null) return;

                        var reader = EditorReaderStuff.GetFullEditorReader();
                        var editor = EditorReaderStuff.GetNewestVersion(IOHelper.GetCurrentBeatmap(), reader);
                        var pattern = OsuPatternMaker.FromSelectedWithSave(editor.Beatmap, FileHandler, name);
                        Patterns.Add(pattern);
                    } catch (Exception ex) { ex.Show(); }
                });
            RemoveCommand = new CommandImplementation(
                async _ => {
                    try {
                        var selected = Patterns.Where(o => o.IsSelected).ToList();
                        if (selected.Count == 0) return;

                        string message = selected.Count == 1 ? $"Are you sure you want to delete \"{selected[0].Name}\"?" :
                            selected.Count == 2 ? $"Are you sure you want to delete \"{selected[0].Name}\" and \"{selected[1].Name}\"?" :
                            $"Are you sure you want to delete \"{selected[0].Name}\" and {selected.Count - 1} others?";
                        var messageBoxResult = await MessageDialog.ShowAsync(message, "Confirm deletion", MessageDialogButtons.YesNo);
                        if (messageBoxResult != CoreMessageResult.Yes) return;

                        foreach (var pattern in selected) {
                            var path = FileHandler.GetPatternPath(pattern.FileName);
                            if (File.Exists(path)) {
                                File.Delete(path);
                            }
                        }
                        Patterns.RemoveAll(o => o.IsSelected);
                    } catch (Exception ex) { ex.Show(); }
                });
            OpenExplorerSelectedCommand = new CommandImplementation(
                _ => {
                    try {
                        var pattern = Patterns.FirstOrDefault(o => o.IsSelected);
                        var folder = pattern is null
                            ? FileHandler.GetPatternFilesFolderPath()
                            : Path.GetDirectoryName(FileHandler.GetPatternPath(pattern.FileName));

                        if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return;

                        Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true });
                    } catch (Exception ex) { ex.Show(); }
                });
            ShowDetailsCommand = new CommandImplementation(
                async _ => {
                    try {
                        var pattern = Patterns.FirstOrDefault(o => o.IsSelected);
                        if (pattern is null) return;

                        var viewModel = new OsuPatternDetailsVm(pattern);
                        var dialog = new PatternGalleryDetailsDialog(viewModel);
                        var result = await dialog.ShowDialog<bool>(MainWindow.AppWindow);

                        if (!result) return;

                        pattern.Name = viewModel.Name;
                        RefreshPatternsView();
                    } catch (Exception ex) { ex.Show(); }
                });
            SetGroupCommand = new CommandImplementation(
                async _ => {
                    try {
                        var selected = Patterns.Where(o => o.IsSelected).ToList();
                        if (selected.Count == 0) return;

                        var groupCount = Patterns.Select(o => o.Group).Where(o => !string.IsNullOrEmpty(o)).Distinct().Count();
                        var dialog = new PatternGalleryNameDialog("Set group", "Group name",
                            string.IsNullOrEmpty(selected[0].Group) ? $"Group {groupCount + 1}" : selected[0].Group);
                        var groupName = await dialog.ShowDialog<string>(MainWindow.AppWindow);

                        if (groupName is null) return;

                        foreach (var pattern in selected) {
                            pattern.Group = groupName;
                        }

                        RefreshPatternsView();
                    } catch (Exception ex) { ex.Show(); }
                });
        }

        public void SetSelectAll(bool select) {
            foreach (var model in Patterns) {
                model.IsSelected = select;
            }
        }

        public void RefreshPatternsView() {
            if (FilteredPatterns is null || Patterns is null) return;

            var view = Patterns.Where(PatternNameFilter).ToList();
            view.Sort(new CustomPatternSorter { Parent = this });

            FilteredPatterns.Clear();
            foreach (var pattern in view) {
                FilteredPatterns.Add(pattern);
            }

            FilteredPatternGroups.Clear();
            foreach (var grouping in view.GroupBy(o => o.Group ?? string.Empty)) {
                if (!groupExpansionStates.TryGetValue(grouping.Key, out var expanded)) {
                    expanded = true;
                }

                FilteredPatternGroups.Add(new PatternGalleryGroup(grouping.Key, grouping, expanded,
                    (key, value) => groupExpansionStates[key] = value));
            }
        }

        private bool PatternNameFilter(OsuPattern item) {
            return string.IsNullOrEmpty(SearchFilter) || (item.Name?.Contains(SearchFilter, StringComparison.OrdinalIgnoreCase) ?? false);
        }

        private class CustomPatternSorter : IComparer<OsuPattern> {
            public PatternGalleryVm Parent { get; init; }

            public int Compare(OsuPattern p1, OsuPattern p2) {
                if (p1 is null || p2 is null) return -1;

                int groupResult = string.Compare(p1.Group ?? string.Empty, p2.Group ?? string.Empty, StringComparison.Ordinal);
                if (groupResult != 0) return groupResult;

                int result = Parent.SortProperty switch {
                    "Name" => string.Compare(p1.Name, p2.Name, StringComparison.Ordinal),
                    "Creation time" => DateTime.Compare(p1.CreationTime, p2.CreationTime),
                    "Last used time" => DateTime.Compare(p1.LastUsedTime, p2.LastUsedTime),
                    "Usage count" => p1.UseCount.CompareTo(p2.UseCount),
                    "Object count" => p1.ObjectCount.CompareTo(p2.ObjectCount),
                    "Duration" => TimeSpan.Compare(p1.Duration, p2.Duration),
                    "Beat length" => p1.BeatLength.CompareTo(p2.BeatLength),
                    _ => -1
                };

                return Parent.SortDirection == 0 ? result : -result;
            }
        }
    }

    public class PatternGalleryGroup : BindableBase {
        private readonly Action<string, bool> expansionChanged;

        public string Key { get; }

        public string Name { get; }

        public ObservableCollection<OsuPattern> Patterns { get; }

        public int ItemCount => Patterns.Count;

        public string ItemCountText => $"{Patterns.Count} item(s)";

        private bool isExpanded;
        public bool IsExpanded {
            get => isExpanded;
            set {
                if (Set(ref isExpanded, value)) {
                    expansionChanged?.Invoke(Key, value);
                }
            }
        }

        public PatternGalleryGroup(string key, IEnumerable<OsuPattern> patterns, bool isExpanded,
            Action<string, bool> expansionChanged) {
            Key = key ?? string.Empty;
            Name = string.IsNullOrEmpty(Key) ? "Ungrouped" : Key;
            Patterns = new ObservableCollection<OsuPattern>(patterns);
            this.isExpanded = isExpanded;
            this.expansionChanged = expansionChanged;
        }
    }
}
