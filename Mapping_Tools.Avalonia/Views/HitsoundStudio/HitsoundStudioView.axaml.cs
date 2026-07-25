using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using DialogHostAvalonia;
using Mapping_Tools.Classes;
using Mapping_Tools.Classes.Audio;
using Mapping_Tools.Classes.BeatmapHelper.Enums;
using Mapping_Tools.Classes.HitsoundStuff;
using Mapping_Tools.Classes.MathUtil;
using Mapping_Tools.Classes.SystemTools;
using Mapping_Tools.Classes.ToolHelpers;
using Mapping_Tools.Dialogs;
using Mapping_Tools.Viewmodels;

namespace Mapping_Tools.Views.HitsoundStudio {
    public partial class HitsoundStudioView : SingleRunMappingTool, ISavable<HitsoundStudioVm> {
        private HitsoundStudioVm settings;

        private bool suppressEvents;

        private List<HitsoundLayer> selectedLayers;
        private HitsoundLayer selectedLayer;

        private Avalonia.Input.KeyModifiers lastKeyModifiers;

        public string AutoSavePath => Path.Combine(MainWindow.AppDataPath, "hsstudioproject.json");

        public string DefaultSaveFolder => Path.Combine(MainWindow.AppDataPath, "Hitsound Studio Projects");

        public static readonly string ToolName = "Hitsound Studio";

        public static readonly string ToolDescription = $@"Hitsound Studio is the tool that lets you import data from multiple outside sources and convert them to osu! standard hitsounds in the form of a hitsounding difficulty that can you copy to other beatmaps.{Environment.NewLine}It represents hitsounds as a list of layers (hitsound layers). One layer contains a unique sound, the sampleset and hitsound that accompany that sound and a list of times that sound has to be played.";

        public HitsoundStudioView() {
            InitializeComponent();
            settings = new HitsoundStudioVm();
            DataContext = settings;
            LayersList.SelectedIndex = 0;
            Num_Layers_Changed();
            GetSelectedLayers();
            UpdateDefaultSampleFields();
            ProjectManager.LoadProject(this, message: false);

            AddHandler(PointerPressedEvent, (_, e) => lastKeyModifiers = e.KeyModifiers, RoutingStrategies.Tunnel, true);

            Verbose = true;
        }

        protected override void BackgroundWorker_DoWork(object sender, DoWorkEventArgs e) {
            var bgw = sender as BackgroundWorker;
            e.Result = Make_Hitsounds((HitsoundStudioVm) e.Argument, bgw);
        }

        private string Make_Hitsounds(HitsoundStudioVm arg, BackgroundWorker worker) {
            string result = string.Empty;

            bool validateSampleFile =
                !(arg.SingleSampleExportFormat == HitsoundExporter.SampleExportFormat.MidiChords ||
                  arg.MixedSampleExportFormat == HitsoundExporter.SampleExportFormat.MidiChords);

            var comparer = new SampleGeneratingArgsComparer(validateSampleFile);

            if (arg.HitsoundExportModeSetting == HitsoundStudioVm.HitsoundExportMode.Standard) {
                List<SamplePackage> samplePackages = HitsoundConverter.ZipLayers(arg.HitsoundLayers, arg.DefaultSample, arg.ZipLayersLeniency, validateSampleFile);
                UpdateProgressBar(worker, 10);

                HitsoundConverter.BalanceVolumes(samplePackages, 0, false);
                UpdateProgressBar(worker, 20);

                HashSet<SampleGeneratingArgs> allSampleArgs = new HashSet<SampleGeneratingArgs>(comparer);
                foreach (SamplePackage sp in samplePackages) {
                    allSampleArgs.UnionWith(sp.Samples.Select(o => o.SampleArgs));
                }

                var loadedSamples = SampleImporter.ImportSamples(allSampleArgs, comparer);
                UpdateProgressBar(worker, 30);

                CompleteHitsounds completeHitsounds =
                    HitsoundConverter.GetCompleteHitsounds(samplePackages, loadedSamples,
                        arg.UsePreviousSampleSchema ? arg.PreviousSampleSchema.GetCustomIndices() : null,
                        arg.AllowGrowthPreviousSampleSchema, arg.FirstCustomIndex, validateSampleFile, comparer);
                UpdateProgressBar(worker, 60);

                if (!arg.UsePreviousSampleSchema) {
                    arg.PreviousSampleSchema = new SampleSchema(completeHitsounds.CustomIndices);
                } else if (arg.AllowGrowthPreviousSampleSchema) {
                    arg.PreviousSampleSchema.MergeWith(new SampleSchema(completeHitsounds.CustomIndices));
                }

                if (arg.ShowResults) {
                    int samples = completeHitsounds.CustomIndices.SelectMany(ci => ci.Samples.Values)
                        .Count(h => h.Any(o =>
                            SampleImporter.ValidateSampleArgs(o, loadedSamples, validateSampleFile)));

                    int greenlines = 0;
                    int lastIndex = -1;
                    foreach (var hit in completeHitsounds.Hitsounds.Where(hit => hit.CustomIndex != lastIndex)) {
                        lastIndex = hit.CustomIndex;
                        greenlines++;
                    }

                    result = $"Number of sample indices: {completeHitsounds.CustomIndices.Count}, " +
                             $"Number of samples: {samples}, Number of greenlines: {greenlines}";
                }

                if (arg.DeleteAllInExportFirst && (arg.ExportSamples || arg.ExportMap)) {
                    DirectoryInfo di = new DirectoryInfo(arg.ExportFolder);
                    foreach (FileInfo file in di.GetFiles()) {
                        file.Delete();
                    }
                }

                UpdateProgressBar(worker, 70);

                if (arg.ExportMap) {
                    HitsoundExporter.ExportHitsounds(completeHitsounds.Hitsounds,
                        arg.BaseBeatmap, arg.ExportFolder, arg.HitsoundDiffName, arg.HitsoundExportGameMode, true, false);
                }

                UpdateProgressBar(worker, 80);

                if (arg.ExportSamples) {
                    HitsoundExporter.ExportCustomIndices(completeHitsounds.CustomIndices, arg.ExportFolder,
                        loadedSamples, arg.SingleSampleExportFormat, arg.MixedSampleExportFormat, comparer);
                }

                UpdateProgressBar(worker, 99);
            } else if (arg.HitsoundExportModeSetting == HitsoundStudioVm.HitsoundExportMode.Coinciding) {
                List<SamplePackage> samplePackages = HitsoundConverter.ZipLayers(arg.HitsoundLayers, arg.DefaultSample, 0, false);

                HitsoundConverter.BalanceVolumes(samplePackages, 0, false, true);
                UpdateProgressBar(worker, 20);

                Dictionary<SampleGeneratingArgs, SampleSoundGenerator> loadedSamples = null;
                Dictionary<SampleGeneratingArgs, string> sampleNames = arg.UsePreviousSampleSchema ? arg.PreviousSampleSchema?.GetSampleNames(comparer) : null;
                Dictionary<SampleGeneratingArgs, Vector2> samplePositions = null;
                var hitsounds = HitsoundConverter.GetHitsounds(samplePackages, ref loadedSamples, ref sampleNames, ref samplePositions,
                    arg.HitsoundExportGameMode == GameMode.Mania, arg.AddCoincidingRegularHitsounds, arg.AllowGrowthPreviousSampleSchema,
                    validateSampleFile, comparer);

                if (!arg.UsePreviousSampleSchema || arg.PreviousSampleSchema == null) {
                    arg.PreviousSampleSchema = new SampleSchema(sampleNames);
                } else if (arg.AllowGrowthPreviousSampleSchema) {
                    arg.PreviousSampleSchema.MergeWith(new SampleSchema(sampleNames));
                }

                UpdateProgressBar(worker, 50);

                if (arg.ShowResults) {
                    result = "Number of sample indices: 0, " +
                             $"Number of samples: {loadedSamples.Count}, Number of greenlines: 0";
                }

                if (arg.DeleteAllInExportFirst && (arg.ExportSamples || arg.ExportMap)) {
                    DirectoryInfo di = new DirectoryInfo(arg.ExportFolder);
                    foreach (FileInfo file in di.GetFiles()) {
                        file.Delete();
                    }
                }
                UpdateProgressBar(worker, 60);

                if (arg.ExportMap) {
                    HitsoundExporter.ExportHitsounds(hitsounds,
                        arg.BaseBeatmap, arg.ExportFolder, arg.HitsoundDiffName, arg.HitsoundExportGameMode, false, false);
                }
                UpdateProgressBar(worker, 70);

                if (arg.ExportSamples) {
                    HitsoundExporter.ExportLoadedSamples(loadedSamples, arg.ExportFolder, sampleNames, arg.SingleSampleExportFormat, comparer);
                }
            } else if (arg.HitsoundExportModeSetting == HitsoundStudioVm.HitsoundExportMode.Storyboard) {
                List<SamplePackage> samplePackages = HitsoundConverter.ZipLayers(arg.HitsoundLayers, arg.DefaultSample, 0, false);

                HitsoundConverter.BalanceVolumes(samplePackages, 0, false, true);
                UpdateProgressBar(worker, 20);

                Dictionary<SampleGeneratingArgs, SampleSoundGenerator> loadedSamples = null;
                Dictionary<SampleGeneratingArgs, string> sampleNames = arg.UsePreviousSampleSchema ? arg.PreviousSampleSchema?.GetSampleNames(comparer) : null;
                Dictionary<SampleGeneratingArgs, Vector2> samplePositions = null;
                var hitsounds = HitsoundConverter.GetHitsounds(samplePackages, ref loadedSamples, ref sampleNames, ref samplePositions,
                    false, false, arg.AllowGrowthPreviousSampleSchema, validateSampleFile, comparer);

                if (!arg.UsePreviousSampleSchema || arg.PreviousSampleSchema == null) {
                    arg.PreviousSampleSchema = new SampleSchema(sampleNames);
                } else if (arg.AllowGrowthPreviousSampleSchema) {
                    arg.PreviousSampleSchema.MergeWith(new SampleSchema(sampleNames));
                }

                UpdateProgressBar(worker, 50);

                if (arg.ShowResults) {
                    result = "Number of sample indices: 0, " +
                             $"Number of samples: {loadedSamples.Count}, Number of greenlines: 0";
                }

                if (arg.DeleteAllInExportFirst && (arg.ExportSamples || arg.ExportMap)) {
                    DirectoryInfo di = new DirectoryInfo(arg.ExportFolder);
                    foreach (FileInfo file in di.GetFiles()) {
                        file.Delete();
                    }
                }
                UpdateProgressBar(worker, 60);

                if (arg.ExportMap) {
                    HitsoundExporter.ExportHitsounds(hitsounds,
                        arg.BaseBeatmap, arg.ExportFolder, arg.HitsoundDiffName, arg.HitsoundExportGameMode, false, true);
                }
                UpdateProgressBar(worker, 70);

                if (arg.ExportSamples) {
                    HitsoundExporter.ExportLoadedSamples(loadedSamples, arg.ExportFolder, sampleNames, arg.SingleSampleExportFormat, comparer);
                }
            } else if (arg.HitsoundExportModeSetting == HitsoundStudioVm.HitsoundExportMode.Midi) {
                List<SamplePackage> samplePackages = HitsoundConverter.ZipLayers(arg.HitsoundLayers, arg.DefaultSample, 0, false);
                var beatmap = EditorReaderStuff.GetNewestVersionOrNot(arg.BaseBeatmap).Beatmap;

                if (arg.ShowResults) {
                    result = $"Number of notes: {samplePackages.SelectMany(o => o.Samples).Count()}, " +
                             $"Number of volume changes: {(arg.AddGreenLineVolumeToMidi ? beatmap.BeatmapTiming.TimingPoints.Count : 0)}";
                }

                UpdateProgressBar(worker, 20);

                if (arg.DeleteAllInExportFirst && arg.ExportMap) {
                    DirectoryInfo di = new DirectoryInfo(arg.ExportFolder);
                    foreach (FileInfo file in di.GetFiles()) {
                        file.Delete();
                    }
                }

                UpdateProgressBar(worker, 40);

                if (arg.ExportMap) {
                    MidiExporter.ExportAsMidi(samplePackages, beatmap, Path.Combine(arg.ExportFolder, arg.HitsoundDiffName + ".mid"), arg.AddGreenLineVolumeToMidi);
                }
            }

            if (arg.ExportSamples || arg.ExportMap) {
                HitsoundUiHelper.OpenInShell(arg.ExportFolder);
            }

            GC.Collect();

            UpdateProgressBar(worker, 100);

            return result;
        }

        private async void Start_Click(object sender, RoutedEventArgs e) {
            try {
                var dialog = new HitsoundStudioExportDialog(settings);
                var result = await DialogHost.Show(dialog, "RootDialog");

                if (result is not true) return;

                TopLevel.GetTopLevel(this)?.FocusManager?.ClearFocus();

                if (string.IsNullOrWhiteSpace(settings.BaseBeatmap)) {
                    await MessageDialog.ShowAsync("Please select a base beatmap first.", "Error");
                    return;
                }

                if (settings.UsePreviousSampleSchema && settings.PreviousSampleSchema == null) {
                    await MessageDialog.ShowAsync("Can not use previous sample schema, because it has not been set by a previous run. Please run the tool first without 'Use previous sample schema' enabled.", "Error");
                    return;
                }

                if (!Directory.Exists(settings.ExportFolder)) {
                    var folderResult = await MessageDialog.ShowAsync(
                        $"Folder at path \"{settings.ExportFolder}\" does not exist.\nCreate a new folder?",
                        "Export path not found.", MessageDialogButtons.YesNo);

                    if (folderResult == CoreMessageResult.Yes) {
                        try {
                            Directory.CreateDirectory(settings.ExportFolder);
                        } catch (Exception ex) {
                            ex.Show();
                            return;
                        }
                    } else {
                        return;
                    }
                }

                BackgroundWorker.RunWorkerAsync(settings);
                CanRun = false;
            } catch (Exception ex) {
                ex.Show();
            }
        }

        private void GetSelectedLayers() {
            selectedLayers = new List<HitsoundLayer>();

            if (LayersList.SelectedItems == null || LayersList.SelectedItems.Count == 0) {
                selectedLayer = null;
                return;
            }

            foreach (var item in LayersList.SelectedItems) {
                if (item is HitsoundLayer hsl) {
                    selectedLayers.Add(hsl);
                }
            }

            selectedLayer = selectedLayers.Count > 0 ? selectedLayers[0] : null;
        }

        private void SelectedSamplePathBrowse_Click(object sender, RoutedEventArgs e) {
            try {
                string path = HitsoundUiHelper.SampleFileDialog();
                if (path != "") {
                    SelectedSamplePathBox.Text = path;
                }
            } catch (Exception ex) { ex.Show(); }
        }

        private void SelectedImportSamplePathBrowse_Click(object sender, RoutedEventArgs e) {
            try {
                string path = HitsoundUiHelper.SampleFileDialog();
                if (path != "") {
                    SelectedImportSamplePathBox.Text = path;
                    SelectedStoryboardImportSamplePathBox.Text = path;
                }
            } catch (Exception ex) { ex.Show(); }
        }

        private void SelectedImportPathBrowse_Click(object sender, RoutedEventArgs e) {
            try {
                string path = IOHelper.FileDialog();
                if (!string.IsNullOrEmpty(path)) {
                    SelectedImportPathBox.Text = path;
                }
            } catch (Exception ex) { ex.Show(); }
        }

        private void SelectedImportPathLoad_Click(object sender, RoutedEventArgs e) {
            try {
                string path = IOHelper.GetCurrentBeatmap();
                if (path != "") {
                    SelectedImportPathBox.Text = path;
                }
            } catch (Exception ex) { ex.Show(); }
        }

        private void DefaultSampleBrowse_Click(object sender, RoutedEventArgs e) {
            try {
                string path = HitsoundUiHelper.SampleFileDialog();
                if (path != "") {
                    settings.DefaultSample.SampleArgs.Path = path;
                    DefaultSamplePathBox.Text = path;
                }
            } catch (Exception ex) { ex.Show(); }
        }

        private void DefaultSampleSetBox_SelectionChanged(object sender, SelectionChangedEventArgs e) {
            if (suppressEvents) return;
            if (settings?.DefaultSample == null) return;

            settings.DefaultSample.SampleSet = (SampleSet) DefaultSampleSetBox.SelectedIndex;
        }

        private void UpdateDefaultSampleFields() {
            suppressEvents = true;
            DefaultSampleSetBox.SelectedIndex = (int) settings.DefaultSample.SampleSet;
            suppressEvents = false;
        }

        private void BaseBeatmapBrowse_Click(object sender, RoutedEventArgs e) {
            try {
                string[] paths = IOHelper.BeatmapFileDialog(restore: !SettingsManager.Settings.CurrentBeatmapDefaultFolder);
                if (paths.Length != 0) {
                    settings.BaseBeatmap = paths[0];
                }
            } catch (Exception ex) { ex.Show(); }
        }

        private void BaseBeatmapLoad_Click(object sender, RoutedEventArgs e) {
            try {
                string path = IOHelper.GetCurrentBeatmap();
                if (path != "") {
                    settings.BaseBeatmap = path;
                }
            } catch (Exception ex) { ex.Show(); }
        }

        private void ReloadFromSource_Click(object sender, RoutedEventArgs e) {
            try {
                var seperatedByImportArgsForReloading = new Dictionary<ImportReloadingArgs, List<HitsoundLayer>>(new ImportReloadingArgsComparer());

                foreach (var layer in selectedLayers) {
                    var reloadingArgs = layer.ImportArgs.GetImportReloadingArgs();
                    if (seperatedByImportArgsForReloading.TryGetValue(reloadingArgs, out List<HitsoundLayer> value)) {
                        value.Add(layer);
                    } else {
                        seperatedByImportArgsForReloading.Add(reloadingArgs, new List<HitsoundLayer> { layer });
                    }
                }

                foreach (var pair in seperatedByImportArgsForReloading) {
                    var reloadingArgs = pair.Key;
                    var layers = pair.Value;

                    var importedLayers = HitsoundImporter.ImportReloading(reloadingArgs);

                    layers.ForEach(o => o.Reload(importedLayers));
                }

                UpdateEditingField();
            } catch (Exception ex) { ex.Show(); }
        }

        private void LayersList_SelectionChanged(object sender, SelectionChangedEventArgs e) {
            if (suppressEvents) return;

            GetSelectedLayers();
            UpdateEditingField();
        }

        private void UpdateEditingField() {
            if (selectedLayers.Count == 0) { return; }

            suppressEvents = true;

            SelectedNameBox.Text = selectedLayers.AllToStringOrDefault(o => o.Name);
            SetComboBoxByContent(SelectedSampleSetBox, selectedLayers.AllToStringOrDefault(o => o.SampleSetString));
            SetComboBoxByContent(SelectedHitsoundBox, selectedLayers.AllToStringOrDefault(o => o.HitsoundString));
            TimesBox.Text = selectedLayers.AllToStringOrDefault(o => o.Times, HitsoundLayerExtension.DoubleListToStringConverter);
            settings.EditTimes = TimesBox.Text;

            SelectedSamplePathBox.Text = selectedLayers.AllToStringOrDefault(o => o.SampleArgs.Path);
            SelectedSampleVolumeBox.Text = selectedLayers.AllToStringOrDefault(o => o.SampleArgs.Volume * 100, CultureInfo.InvariantCulture);
            SelectedSamplePanningBox.Text = selectedLayers.AllToStringOrDefault(o => o.SampleArgs.Panning, CultureInfo.InvariantCulture);
            SelectedSamplePitchShiftBox.Text = selectedLayers.AllToStringOrDefault(o => o.SampleArgs.PitchShift, CultureInfo.InvariantCulture);
            SelectedSampleBankBox.Text = selectedLayers.AllToStringOrDefault(o => o.SampleArgs.Bank);
            SelectedSamplePatchBox.Text = selectedLayers.AllToStringOrDefault(o => o.SampleArgs.Patch);
            SelectedSampleInstrumentBox.Text = selectedLayers.AllToStringOrDefault(o => o.SampleArgs.Instrument);
            SelectedSampleKeyBox.Text = selectedLayers.AllToStringOrDefault(o => o.SampleArgs.Key);
            SelectedSampleLengthBox.Text = selectedLayers.AllToStringOrDefault(o => o.SampleArgs.Length, CultureInfo.InvariantCulture);
            SelectedSampleVelocityBox.Text = selectedLayers.AllToStringOrDefault(o => o.SampleArgs.Velocity);

            SetComboBoxByContent(SelectedImportTypeBox, selectedLayers.AllToStringOrDefault(o => o.ImportArgs.ImportType));
            SelectedImportPathBox.Text = selectedLayers.AllToStringOrDefault(o => o.ImportArgs.Path);
            SelectedImportXCoordBox.Text = selectedLayers.AllToStringOrDefault(o => o.ImportArgs.X, CultureInfo.InvariantCulture);
            SelectedImportYCoordBox.Text = selectedLayers.AllToStringOrDefault(o => o.ImportArgs.Y, CultureInfo.InvariantCulture);
            SelectedImportSamplePathBox.Text = selectedLayers.AllToStringOrDefault(o => o.ImportArgs.SamplePath);
            SelectedHitsoundImportDiscriminateVolumesBox.IsChecked = selectedLayers.All(o => o.ImportArgs.DiscriminateVolumes);
            SelectedHitsoundImportDetectDuplicateSamplesBox.IsChecked = selectedLayers.All(o => o.ImportArgs.DetectDuplicateSamples);
            SelectedHitsoundImportRemoveDuplicatesBox.IsChecked = selectedLayers.All(o => o.ImportArgs.RemoveDuplicates);
            SelectedStoryboardImportSamplePathBox.Text = selectedLayers.AllToStringOrDefault(o => o.ImportArgs.SamplePath);
            SelectedStoryboardImportDiscriminateVolumesBox.IsChecked = selectedLayers.All(o => o.ImportArgs.DiscriminateVolumes);
            SelectedStoryboardImportRemoveDuplicatesBox.IsChecked = selectedLayers.All(o => o.ImportArgs.RemoveDuplicates);
            SelectedImportBankBox.Text = selectedLayers.AllToStringOrDefault(o => o.ImportArgs.Bank);
            SelectedImportPatchBox.Text = selectedLayers.AllToStringOrDefault(o => o.ImportArgs.Patch);
            SelectedImportKeyBox.Text = selectedLayers.AllToStringOrDefault(o => o.ImportArgs.Key);
            SelectedImportLengthBox.Text = selectedLayers.AllToStringOrDefault(o => o.ImportArgs.Length, CultureInfo.InvariantCulture);
            SelectedImportLengthRoughnessBox.Text = selectedLayers.AllToStringOrDefault(o => o.ImportArgs.LengthRoughness, CultureInfo.InvariantCulture);
            SelectedImportVelocityBox.Text = selectedLayers.AllToStringOrDefault(o => o.ImportArgs.Velocity);
            SelectedImportVelocityRoughnessBox.Text = selectedLayers.AllToStringOrDefault(o => o.ImportArgs.VelocityRoughness, CultureInfo.InvariantCulture);
            SelectedImportOffsetBox.Text = selectedLayers.AllToStringOrDefault(o => o.ImportArgs.Offset, CultureInfo.InvariantCulture);

            SoundFontArgsPanel.IsVisible = selectedLayers.Any(o => o.SampleArgs.UsesSoundFont || string.IsNullOrEmpty(o.SampleArgs.GetExtension()));
            SelectedStackPanel.IsVisible = selectedLayers.Any(o => o.ImportArgs.ImportType == ImportType.Stack);
            SelectedHitsoundsPanel.IsVisible = selectedLayers.Any(o => o.ImportArgs.ImportType == ImportType.Hitsounds);
            SelectedStoryboardPanel.IsVisible = selectedLayers.Any(o => o.ImportArgs.ImportType == ImportType.Storyboard);
            SelectedMidiPanel.IsVisible = selectedLayers.Any(o => o.ImportArgs.ImportType == ImportType.MIDI);
            ImportArgsPanel.IsVisible = selectedLayers.Any(o => o.ImportArgs.CanImport);

            suppressEvents = false;
        }

        private static void SetComboBoxByContent(ComboBox comboBox, string content) {
            comboBox.SelectedIndex = comboBox.Items.OfType<ComboBoxItem>().ToList()
                .FindIndex(o => o.Content?.ToString() == content);
        }

        private async void LayersList_DoubleTapped(object sender, TappedEventArgs e) {
            if (selectedLayer == null) return;

            try {
                await ProcessSamplePlayer.Instance.PlayAsync(selectedLayer.SampleArgs);
            }
            catch (FileNotFoundException) { await MessageDialog.ShowAsync("Could not find the specified sample.", "Error"); }
            catch (DirectoryNotFoundException) { await MessageDialog.ShowAsync("Could not find the specified sample's directory.", "Error"); }
            catch (InvalidDataException) { await MessageDialog.ShowAsync("Could not load the specified sample.", "Error"); }
            catch (Exception ex) { ex.Show(); }
        }

        private void Num_Layers_Changed() {
            if (settings.HitsoundLayers.Count == 0) {
                FirstGrid.ColumnDefinitions[0].Width = new GridLength(0);
                EditPanel.IsEnabled = false;
            } else if (FirstGrid.ColumnDefinitions[0].Width.Value < 100) {
                FirstGrid.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star);
                FirstGrid.ColumnDefinitions[2].Width = new GridLength(2, GridUnitType.Star);
                EditPanel.IsEnabled = true;
            }
        }

        private async void Add_Click(object sender, RoutedEventArgs e) {
            try {
                HitsoundLayerImportWindow importWindow = new HitsoundLayerImportWindow(settings.HitsoundLayers.Count);
                await importWindow.ShowDialog(MainWindow.AppWindow);

                LayersList.SelectedItems?.Clear();
                foreach (HitsoundLayer layer in importWindow.HitsoundLayers) {
                    if (layer != null) {
                        settings.HitsoundLayers.Add(layer);
                        LayersList.SelectedItems?.Add(layer);
                    }
                }

                RecalculatePriorities();
                Num_Layers_Changed();
                GetSelectedLayers();
            } catch (Exception ex) {
                ex.Show();
            }
        }

        private async void Delete_Click(object sender, RoutedEventArgs e) {
            try {
                var messageBoxResult = await MessageDialog.ShowAsync("Are you sure?", "Confirm deletion", MessageDialogButtons.YesNo);
                if (messageBoxResult != CoreMessageResult.Yes) { return; }

                if (selectedLayers == null || selectedLayers.Count == 0) { return; }

                suppressEvents = true;

                int index = settings.HitsoundLayers.IndexOf(selectedLayer);

                foreach (HitsoundLayer hsl in selectedLayers) {
                    settings.HitsoundLayers.Remove(hsl);
                }
                suppressEvents = false;

                LayersList.SelectedIndex = Math.Max(Math.Min(index - 1, settings.HitsoundLayers.Count - 1), 0);
                GetSelectedLayers();
                UpdateEditingField();

                RecalculatePriorities();
                Num_Layers_Changed();
            } catch (Exception ex) { ex.Show(); }
        }

        private void Raise_Click(object sender, RoutedEventArgs e) {
            try {
                int repeats = lastKeyModifiers.HasFlag(Avalonia.Input.KeyModifiers.Shift) ? 10 : 1;
                for (int n = 0; n < repeats; n++) {
                    suppressEvents = true;

                    List<HitsoundLayer> moveList = new List<HitsoundLayer>();
                    foreach (HitsoundLayer hsl in selectedLayers) {
                        moveList.Add(hsl);
                    }

                    foreach (HitsoundLayer hsl in settings.HitsoundLayers) {
                        if (moveList.Contains(hsl)) {
                            moveList.Remove(hsl);
                        } else
                            break;
                    }

                    foreach (HitsoundLayer hsl in moveList) {
                        int index = settings.HitsoundLayers.IndexOf(hsl);

                        if (index <= 0)
                            continue;

                        settings.HitsoundLayers.Remove(hsl);
                        settings.HitsoundLayers.Insert(index - 1, hsl);
                    }

                    LayersList.SelectedItems?.Clear();
                    foreach (HitsoundLayer hsl in selectedLayers) {
                        LayersList.SelectedItems?.Add(hsl);
                    }

                    suppressEvents = false;

                    RecalculatePriorities();
                    GetSelectedLayers();
                }
            } catch (Exception ex) { ex.Show(); }
        }

        private void Lower_Click(object sender, RoutedEventArgs e) {
            try {
                int repeats = lastKeyModifiers.HasFlag(Avalonia.Input.KeyModifiers.Shift) ? 10 : 1;
                for (int n = 0; n < repeats; n++) {
                    suppressEvents = true;

                    List<HitsoundLayer> moveList = new List<HitsoundLayer>();
                    foreach (HitsoundLayer hsl in selectedLayers) {
                        moveList.Add(hsl);
                    }

                    for (int i = settings.HitsoundLayers.Count - 1; i >= 0; i--) {
                        HitsoundLayer hsl = settings.HitsoundLayers[i];
                        if (moveList.Contains(hsl)) {
                            moveList.Remove(hsl);
                        } else
                            break;
                    }

                    for (int i = moveList.Count - 1; i >= 0; i--) {
                        HitsoundLayer hsl = moveList[i];
                        int index = settings.HitsoundLayers.IndexOf(hsl);

                        if (index >= settings.HitsoundLayers.Count - 1)
                            continue;

                        settings.HitsoundLayers.Remove(hsl);
                        settings.HitsoundLayers.Insert(index + 1, hsl);
                    }

                    LayersList.SelectedItems?.Clear();
                    foreach (HitsoundLayer hsl in selectedLayers) {
                        LayersList.SelectedItems?.Add(hsl);
                    }

                    suppressEvents = false;

                    RecalculatePriorities();
                    GetSelectedLayers();
                }
            } catch (Exception ex) { ex.Show(); }
        }

        private void RecalculatePriorities() {
            for (int i = 0; i < settings.HitsoundLayers.Count; i++) {
                settings.HitsoundLayers[i].Priority = i;
            }
        }

        private async void ValidateSamples_Click(object sender, RoutedEventArgs e) {
            try {
                var couldNotFind = new List<HitsoundLayer>();
                var invalidExtension = new List<HitsoundLayer>();
                var couldNotLoad = new List<(HitsoundLayer, Exception)>();

                var allSampleArgs = settings.HitsoundLayers.Select(o => o.SampleArgs).ToList();
                var sampleExceptions = SampleImporter.ValidateSamples(allSampleArgs);

                foreach (HitsoundLayer hitsoundLayer in settings.HitsoundLayers) {
                    if (string.IsNullOrEmpty(hitsoundLayer.SampleArgs.Path))
                        continue;

                    if (!sampleExceptions.TryGetValue(hitsoundLayer.SampleArgs, out var exception) || exception == null)
                        continue;

                    switch (exception) {
                        case FileNotFoundException:
                            couldNotFind.Add(hitsoundLayer);
                            break;
                        case InvalidDataException:
                            invalidExtension.Add(hitsoundLayer);
                            break;
                        default:
                            couldNotLoad.Add((hitsoundLayer, exception));
                            break;
                    }
                }

                if (couldNotFind.Count == 0 && invalidExtension.Count == 0 && couldNotLoad.Count == 0) {
                    await MessageDialog.ShowAsync("All samples are valid!", "Info");
                    return;
                }

                var message = new StringBuilder();

                if (couldNotFind.Count > 0) {
                    message.AppendLine("Could not find the following samples:");
                    message.AppendLine(string.Join(Environment.NewLine, couldNotFind.Select(o => o.Name)));
                    message.AppendLine();
                }

                if (invalidExtension.Count > 0) {
                    message.AppendLine("The following samples have an invalid extension:");
                    message.AppendLine(string.Join(Environment.NewLine, invalidExtension.Select(o => o.Name)));
                    message.AppendLine();
                }

                if (couldNotLoad.Count > 0) {
                    message.AppendLine("Could not load the following samples because of an exception:");
                    message.AppendLine(string.Join(Environment.NewLine, couldNotLoad.Select(o => $"{o.Item1.Name}: {o.Item2.Message}")));
                    message.AppendLine();
                }

                await MessageDialog.ShowAsync(message.ToString(), "Info");
            } catch (Exception ex) { ex.Show(); }
        }

        private void SelectedNameBox_TextChanged(object sender, TextChangedEventArgs e) {
            if (suppressEvents) return;

            string t = (sender as TextBox)?.Text;
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.Name = t;
            }
        }

        private void SelectedSampleSetBox_SelectionChanged(object sender, SelectionChangedEventArgs e) {
            if (suppressEvents) return;

            string t = ((sender as ComboBox)?.SelectedItem as ComboBoxItem)?.Content?.ToString();
            if (t == null) return;
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.SampleSetString = t;
            }
        }

        private void SelectedHitsoundBox_SelectionChanged(object sender, SelectionChangedEventArgs e) {
            if (suppressEvents) return;

            string t = ((sender as ComboBox)?.SelectedItem as ComboBoxItem)?.Content?.ToString();
            if (t == null) return;
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.HitsoundString = t;
            }
        }

        private void TimesBox_TextChanged(object sender, TextChangedEventArgs e) {
            if (suppressEvents) return;

            try {
                var text = (sender as TextBox)?.Text ?? "";
                settings.EditTimes = text;

                List<double> t = text.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(o => double.Parse(o, CultureInfo.InvariantCulture)).OrderBy(o => o).ToList();

                foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                    hitsoundLayer.Times = t;
                }
            } catch (Exception ex) { Console.WriteLine(ex.Message); Console.WriteLine(ex.StackTrace); }
        }

        private void SelectedSamplePathBox_TextChanged(object sender, TextChangedEventArgs e) {
            if (suppressEvents) return;

            string t = (sender as TextBox)?.Text;
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.SampleArgs.Path = t;
            }
            UpdateEditingField();
        }

        private void SelectedSampleVolumeBox_TextChanged(object sender, RoutedEventArgs e) {
            if (suppressEvents) return;

            double t = (sender as TextBox).GetDouble(100);
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.SampleArgs.Volume = t / 100;
            }
            UpdateEditingField();
        }

        private void SelectedSamplePanningBox_TextChanged(object sender, RoutedEventArgs e) {
            if (suppressEvents) return;

            double t = (sender as TextBox).GetDouble(0);
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.SampleArgs.Panning = t;
            }
            UpdateEditingField();
        }

        private void SelectedSamplePitchShiftBox_TextChanged(object sender, RoutedEventArgs e) {
            if (suppressEvents) return;

            double t = (sender as TextBox).GetDouble(0);
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.SampleArgs.PitchShift = t;
            }
            UpdateEditingField();
        }

        private void SelectedSampleBankBox_TextChanged(object sender, TextChangedEventArgs e) {
            if (suppressEvents) return;

            int t = (sender as TextBox).GetInt(-1);
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.SampleArgs.Bank = t;
            }
        }

        private void SelectedSamplePatchBox_TextChanged(object sender, TextChangedEventArgs e) {
            if (suppressEvents) return;

            int t = (sender as TextBox).GetInt(-1);
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.SampleArgs.Patch = t;
            }
        }

        private void SelectedSampleInstrumentBox_TextChanged(object sender, TextChangedEventArgs e) {
            if (suppressEvents) return;

            int t = (sender as TextBox).GetInt(-1);
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.SampleArgs.Instrument = t;
            }
        }

        private void SelectedSampleKeyBox_TextChanged(object sender, TextChangedEventArgs e) {
            if (suppressEvents) return;

            int t = (sender as TextBox).GetInt(-1);
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.SampleArgs.Key = t;
            }
        }

        private void SelectedSampleLengthBox_TextChanged(object sender, TextChangedEventArgs e) {
            if (suppressEvents) return;

            double t = (sender as TextBox).GetDouble(-1);
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.SampleArgs.Length = t;
            }
        }

        private void SelectedSampleVelocityBox_TextChanged(object sender, RoutedEventArgs e) {
            if (suppressEvents) return;

            int t = (sender as TextBox).GetInt(127);
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.SampleArgs.Velocity = t;
            }
            UpdateEditingField();
        }

        private void SelectedImportTypeBox_SelectionChanged(object sender, SelectionChangedEventArgs e) {
            if (suppressEvents) return;

            string t = ((sender as ComboBox)?.SelectedItem as ComboBoxItem)?.Content?.ToString();
            if (t == null) return;
            ImportType type = (ImportType) Enum.Parse(typeof(ImportType), t);
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.ImportArgs.ImportType = type;
            }
            UpdateEditingField();
        }

        private void SelectedImportPathBox_TextChanged(object sender, TextChangedEventArgs e) {
            if (suppressEvents) return;

            string t = (sender as TextBox)?.Text;
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.ImportArgs.Path = t;
            }
        }

        private void SelectedImportXCoordBox_TextChanged(object sender, TextChangedEventArgs e) {
            if (suppressEvents) return;

            double t = (sender as TextBox).GetDouble(-1);
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.ImportArgs.X = t;
            }
        }

        private void SelectedImportYCoordBox_TextChanged(object sender, TextChangedEventArgs e) {
            if (suppressEvents) return;

            double t = (sender as TextBox).GetDouble(-1);
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.ImportArgs.Y = t;
            }
        }

        private void SelectedImportSamplePathBox_TextChanged(object sender, TextChangedEventArgs e) {
            if (suppressEvents) return;

            string t = (sender as TextBox)?.Text;
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.ImportArgs.SamplePath = t;
            }
        }

        private void SelectedImportBankBox_TextChanged(object sender, TextChangedEventArgs e) {
            if (suppressEvents) return;

            int t = (sender as TextBox).GetInt(-1);
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.ImportArgs.Bank = t;
            }
        }

        private void SelectedImportPatchBox_TextChanged(object sender, TextChangedEventArgs e) {
            if (suppressEvents) return;

            int t = (sender as TextBox).GetInt(-1);
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.ImportArgs.Patch = t;
            }
        }

        private void SelectedImportKeyBox_TextChanged(object sender, TextChangedEventArgs e) {
            if (suppressEvents) return;

            int t = (sender as TextBox).GetInt(-1);
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.ImportArgs.Key = t;
            }
        }

        private void SelectedImportLengthBox_TextChanged(object sender, TextChangedEventArgs e) {
            if (suppressEvents) return;

            int t = (sender as TextBox).GetInt(-1);
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.ImportArgs.Length = t;
            }
        }

        private void SelectedImportVelocityBox_TextChanged(object sender, TextChangedEventArgs e) {
            if (suppressEvents) return;

            int t = (sender as TextBox).GetInt(-1);
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.ImportArgs.Velocity = t;
            }
        }

        private void SelectedImportLengthRoughnessBox_TextChanged(object sender, TextChangedEventArgs e) {
            if (suppressEvents) return;

            double t = (sender as TextBox).GetDouble(1);
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.ImportArgs.LengthRoughness = t;
            }
        }

        private void SelectedImportVelocityRoughnessBox_TextChanged(object sender, TextChangedEventArgs e) {
            if (suppressEvents) return;

            double t = (sender as TextBox).GetDouble(1);
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.ImportArgs.VelocityRoughness = t;
            }
        }

        private void SelectedImportOffsetBox_TextChanged(object sender, TextChangedEventArgs e) {
            if (suppressEvents) return;

            double t = (sender as TextBox).GetDouble(0);
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.ImportArgs.Offset = t;
            }
        }

        private void SelectedHitsoundImportDiscriminateVolumesBox_OnIsCheckedChanged(object sender, RoutedEventArgs e) {
            if (suppressEvents) return;

            bool isChecked = (sender as CheckBox)?.IsChecked == true;
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.ImportArgs.DiscriminateVolumes = isChecked;
            }
        }

        private void SelectedStoryboardImportDiscriminateVolumesBox_OnIsCheckedChanged(object sender, RoutedEventArgs e) {
            if (suppressEvents) return;

            bool isChecked = (sender as CheckBox)?.IsChecked == true;
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.ImportArgs.DiscriminateVolumes = isChecked;
            }
        }

        private void SelectedHitsoundImportRemoveDuplicatesBox_OnIsCheckedChanged(object sender, RoutedEventArgs e) {
            if (suppressEvents) return;

            bool isChecked = (sender as CheckBox)?.IsChecked == true;
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.ImportArgs.RemoveDuplicates = isChecked;
            }
        }

        private void SelectedStoryboardImportRemoveDuplicatesBox_OnIsCheckedChanged(object sender, RoutedEventArgs e) {
            if (suppressEvents) return;

            bool isChecked = (sender as CheckBox)?.IsChecked == true;
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.ImportArgs.RemoveDuplicates = isChecked;
            }
        }

        private void SelectedHitsoundImportDetectDuplicateSamplesBox_OnIsCheckedChanged(object sender, RoutedEventArgs e) {
            if (suppressEvents) return;

            bool isChecked = (sender as CheckBox)?.IsChecked == true;
            foreach (HitsoundLayer hitsoundLayer in selectedLayers) {
                hitsoundLayer.ImportArgs.DetectDuplicateSamples = isChecked;
            }
        }

        public HitsoundStudioVm GetSaveData() {
            return settings;
        }

        public void SetSaveData(HitsoundStudioVm saveData) {
            suppressEvents = true;

            settings = saveData;
            DataContext = settings;

            suppressEvents = false;

            LayersList.SelectedIndex = 0;
            GetSelectedLayers();
            UpdateDefaultSampleFields();
            Num_Layers_Changed();
        }

        private void LoadSampleSchemaFromFile(object sender, RoutedEventArgs e) {
            try {
                var project = ProjectManager.GetProject(this, true);
                settings.PreviousSampleSchema = project.PreviousSampleSchema;

                CoreMessages.QueueMessage("Successfully loaded sample schema!");
            } catch (ArgumentException) { }
            catch (Exception ex) {
                ex.Show();
            }
        }

        private void BulkAssignSamples(object sender, RoutedEventArgs e) {
            try {
                var result = HitsoundUiHelper.AudioFileDialog(true);

                foreach (string path in result) {
                    var fileName = Path.GetFileNameWithoutExtension(path);
                    var split = fileName.Split('_');
                    int? bank = split.Length > 0 && int.TryParse(split[0], out var bankParsed) ? bankParsed : null;
                    int? patch = split.Length > 1 && int.TryParse(split[1], out var patchParsed) ? patchParsed : null;
                    int? key = split.Length > 2 && int.TryParse(split[2], out var keyParsed) ? keyParsed : null;
                    int? length = split.Length > 3 && int.TryParse(split[3], out var lengthParsed) ? lengthParsed : null;
                    int? velocity = split.Length > 4 && int.TryParse(split[4], out var velocityParsed) ? velocityParsed : null;

                    foreach (var layer in selectedLayers) {
                        if (bank.HasValue && bank.Value != layer.ImportArgs.Bank) continue;
                        if (patch.HasValue && patch.Value != layer.ImportArgs.Patch) continue;
                        if (key.HasValue && key.Value != layer.ImportArgs.Key) continue;
                        if (length.HasValue && length.Value != (int)Math.Round(layer.ImportArgs.Length)) continue;
                        if (velocity.HasValue && velocity.Value != layer.ImportArgs.Velocity) continue;

                        layer.SampleArgs.Path = path;
                    }
                }
            } catch (Exception ex) {
                ex.Show();
            }
        }

        public override void Dispose() {
            ProcessSamplePlayer.Instance.Stop();
            base.Dispose();
        }
    }
}
