using Editor_Reader;
using Mapping_Tools.Classes;
using Mapping_Tools.Classes.SystemTools;
using Mapping_Tools.Classes.SystemTools.QuickRun;
using Mapping_Tools.Classes.ToolHelpers;
using Mapping_Tools.Classes.Tools.PatternGallery;
using Mapping_Tools.Components.Dialogs;
using Mapping_Tools.Components.Domain;
using Mapping_Tools.Components.ObjectVisualiser;
using Mapping_Tools.Dialogs;
using Mapping_Tools.Viewmodels;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Material.Icons;
using Material.Icons.Avalonia;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace Mapping_Tools.Views.PatternGallery {
    [SmartQuickRunUsage(SmartQuickRunTargets.Always)]
    public partial class PatternGalleryView : SingleRunMappingTool, ISavable<PatternGalleryVm>, IHasExtraAutoSaveTarget, IQuickRun, IHaveExtraProjectMenuItems {
        public string AutoSavePath => Path.Combine(MainWindow.AppDataPath, "patterngalleryproject.json");

        public string DefaultSaveFolder => Path.Combine(MainWindow.AppDataPath, "Pattern Gallery Projects");

        public string ExtraAutoSavePath => Path.Combine(ViewModel.FileHandler.GetCollectionFolderPath(), "project.json");

        public static readonly string ToolName = "Pattern Gallery";

        public static readonly string ToolDescription =
            $@"Import and export patterns from osu! beatmaps and create pattern collections which you can share with your friends." + Environment.NewLine +
            @"You can add or remove patterns by using the buttons at the bottom." + Environment.NewLine +
            @"To export a pattern to the current beatmap simply select one or more patterns and click the run button. You can also double-click a pattern to instantly export it." + Environment.NewLine +
            @"On the right there are export options which allow for additional processing on the pattern during export." + Environment.NewLine +
            @"With the collection buttons you can rename/import/export/restore your pattern collections.";

        private bool updatingSelection;

        public event EventHandler RunFinished;

        public PatternGalleryView() {
            InitializeComponent();
            DataContext = new PatternGalleryVm();
            ProjectManager.LoadProject(this, message: false);
            InitializeOsuPatternFileHandler();
        }

        public PatternGalleryVm ViewModel => (PatternGalleryVm) DataContext;

        protected override void BackgroundWorker_DoWork(object sender, DoWorkEventArgs e) {
            var bgw = sender as BackgroundWorker;
            e.Result = ExportPattern((PatternGalleryVm) e.Argument, bgw);
        }

        public MenuItem[] GetMenuItems() {
            return new[] {
                CreateMenuItem("Rename collection", MaterialIconKind.Rename, () => RenameCollection_Click(null, null)),
                CreateMenuItem("Import collection", MaterialIconKind.Import, () => ImportCollection_Click(null, null)),
                CreateMenuItem("Export collection", MaterialIconKind.Export, () => ExportCollection_Click(null, null)),
                CreateMenuItem("Restore collection", MaterialIconKind.Restore, () => RestoreCollection_Click(null, null))
            };
        }

        private static MenuItem CreateMenuItem(string header, MaterialIconKind kind, Action action) {
            return new MenuItem {
                Header = header,
                Icon = new MaterialIcon { Kind = kind },
                Command = new CommandImplementation(_ => action())
            };
        }

        private void Start_Click(object sender, RoutedEventArgs e) {
            RunTool(ViewModel.ExportTimeMode == ExportTimeMode.Current
                ? new[] { IOHelper.GetCurrentBeatmapOrCurrentBeatmap() }
                : MainWindow.AppWindow.GetCurrentMaps(), quick: SettingsManager.Settings.AlwaysQuickRun);
        }

        public void QuickRun() {
            RunTool(new[] { IOHelper.GetCurrentBeatmapOrCurrentBeatmap() }, quick: true);
        }

        private void RunTool(string[] paths, bool quick = false) {
            if (!CanRun) return;

            TopLevel.GetTopLevel(this)?.FocusManager?.ClearFocus();

            BackupManager.SaveMapBackup(paths);

            ViewModel.Paths = paths;
            ViewModel.Quick = quick;

            BackgroundWorker.RunWorkerAsync(ViewModel);

            CanRun = false;
        }

        private string ExportPattern(PatternGalleryVm args, BackgroundWorker worker) {
            EditorReader reader;
            double exportTime = 0;
            bool usePatternOffset = false;
            switch (args.ExportTimeMode) {
                case ExportTimeMode.Current:
                    try {
                        reader = EditorReaderStuff.GetFullEditorReader();
                        exportTime = reader.EditorTime();
                    }
                    catch (Exception e) {
                        throw new Exception("Could not fetch the current editor time.", e);
                    }
                    break;
                case ExportTimeMode.Pattern:
                    reader = EditorReaderStuff.GetFullEditorReaderOrNot();
                    usePatternOffset = true;
                    break;
                case ExportTimeMode.Custom:
                    reader = EditorReaderStuff.GetFullEditorReaderOrNot();
                    exportTime = args.CustomExportTime;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(ExportTimeMode), "Invalid value encountered");
            }

            var editor = EditorReaderStuff.GetNewestVersionOrNot(args.Paths[0], reader);

            var patternCount = args.Patterns.Count(o => o.IsSelected);

            if (patternCount == 0)
                throw new Exception("No pattern has been selected to export.");

            var patternPlacer = args.OsuPatternPlacer;
            foreach (var pattern in args.Patterns.Where(o => o.IsSelected)) {
                var patternBeatmap = args.FileHandler.GetPatternBeatmap(pattern.FileName);

                if (usePatternOffset) {
                    patternPlacer.PlaceOsuPattern(patternBeatmap, editor.Beatmap, protectBeatmapPattern: false);
                } else {
                    patternPlacer.PlaceOsuPatternAtTime(patternBeatmap, editor.Beatmap, exportTime, false);
                }

                pattern.UseCount++;
                pattern.LastUsedTime = DateTime.Now;
            }

            editor.SaveFile();

            UpdateProgressBar(worker, 100);

            RunFinished?.Invoke(this, new RunToolCompletedEventArgs(true, reader != null, args.Quick));

            return "Successfully exported pattern!";
        }

        private void InitializeOsuPatternFileHandler() {
            if (ViewModel.FileHandler != null) {
                ViewModel.FileHandler.BasePath = DefaultSaveFolder;
                ViewModel.FileHandler.EnsureCollectionFolderExists();
            }
        }

        public PatternGalleryVm GetSaveData() {
            return (PatternGalleryVm) DataContext;
        }

        public void SetSaveData(PatternGalleryVm saveData) {
            if (ViewModel != null && ViewModel.Patterns.Count > 0) {
                ProjectManager.SaveProject(this, ExtraAutoSavePath);
            }

            DataContext = saveData;
            InitializeOsuPatternFileHandler();
            OsuPatternToThumbnailConverter.InvalidateCache();
            ViewModel.RefreshPatternsView();
        }

        private void PatternCard_PointerPressed(object sender, PointerPressedEventArgs e) {
            if (updatingSelection) return;

            try {
                if (sender is not Control { DataContext: OsuPattern pattern }) return;

                var properties = e.GetCurrentPoint(this).Properties;
                if (!properties.IsLeftButtonPressed && !properties.IsRightButtonPressed) return;

                updatingSelection = true;

                var additive = e.KeyModifiers.HasFlag(Avalonia.Input.KeyModifiers.Control) ||
                               e.KeyModifiers.HasFlag(Avalonia.Input.KeyModifiers.Shift) ||
                               e.KeyModifiers.HasFlag(Avalonia.Input.KeyModifiers.Meta);

                if (additive) {
                    pattern.IsSelected = !pattern.IsSelected;
                } else if (!(properties.IsRightButtonPressed && pattern.IsSelected)) {
                    // Select only this pattern
                    ViewModel.SetSelectAll(false);
                    pattern.IsSelected = true;
                }
            } catch (Exception ex) {
                ex.Show();
            } finally {
                updatingSelection = false;
            }
        }

        private void PatternCard_DoubleTapped(object sender, TappedEventArgs e) {
            try {
                if (sender is Control { DataContext: OsuPattern pattern }) {
                    // Select only this pattern
                    ViewModel.SetSelectAll(false);
                    pattern.IsSelected = true;
                }

                RunTool(new[] { IOHelper.GetCurrentBeatmapOrCurrentBeatmap() }, quick: true);
            } catch (Exception ex) { ex.Show(); }
        }

        private async void RestoreCollection_Click(object sender, RoutedEventArgs e) {
            try {
                var result = await MessageDialog.ShowAsync(
                    "This will restore the collection from the pattern files directory. " +
                    "This will remove any patterns that have missing files, and add any patterns that have not been indexed. " +
                    "Make sure to back-up your collection before restoring it.",
                    "Restore collection", MessageDialogButtons.YesNo);

                if (result != CoreMessageResult.Yes) return;

                var indexedPatternFiles = ViewModel.Patterns.Select(o => o.FileName).ToHashSet();

                var actualPatternFiles = Directory.GetFiles(ViewModel.FileHandler.GetPatternFilesFolderPath()).Select(Path.GetFileName).ToHashSet();

                foreach (var pattern in ViewModel.Patterns.Where(o => !actualPatternFiles.Contains(o.FileName)).ToList()) {
                    ViewModel.Patterns.Remove(pattern);
                }

                actualPatternFiles.ExceptWith(indexedPatternFiles);
                foreach (var patternFileName in actualPatternFiles) {
                    var patternPath = ViewModel.FileHandler.GetPatternPath(patternFileName);
                    var patternName = Path.GetFileNameWithoutExtension(patternFileName).Split("__")[^1];
                    var pattern = ViewModel.OsuPatternMaker.FromFile(patternPath, patternName, retainFilename: true);
                    ViewModel.Patterns.Add(pattern);
                }

                CoreMessages.QueueMessage("Successfully restored the collection!");
            }
            catch (Exception exception) {
                exception.Show();
            }
        }

        private async void RenameCollection_Click(object sender, RoutedEventArgs e) {
            try {
                var dialog = new PatternGalleryCollectionRenameDialog {
                    NewName = ViewModel.CollectionName,
                    NewFolderName = ViewModel.FileHandler.CollectionFolderName
                };

                var result = await dialog.ShowDialog<bool>(MainWindow.AppWindow);

                if (!result) return;

                ViewModel.CollectionName = dialog.NewName ?? string.Empty;
                ViewModel.FileHandler.RenameCollectionFolder(dialog.NewFolderName ?? string.Empty);

                CoreMessages.QueueMessage("Successfully renamed this collection!");
            } catch (ArgumentException) { } catch (Exception ex) {
                ex.Show();
            }
        }

        private async void ImportCollection_Click(object sender, RoutedEventArgs e) {
            try {
                var path = IOHelper.ZipFileDialog();
                if (string.IsNullOrEmpty(path)) return;

                var result1 = await MessageDialog.ShowAsync(
                    "Do you want to merge the imported collection into your current collection?",
                    "Load new collection",
                    MessageDialogButtons.YesNo);

                if (result1 == CoreMessageResult.Yes) {
                    using ZipArchive archive = ZipFile.Open(path, ZipArchiveMode.Read);
                    foreach (var patternEntry in archive.Entries.Where(o => o.FullName.EndsWith(".osu"))) {
                        patternEntry.ExtractToFile(ViewModel.FileHandler.GetPatternPath(patternEntry.Name));
                    }

                    var projectEntry = archive.Entries.Single(o => o.FullName.EndsWith(".json"));
                    var project = ProjectManager.LoadJson<PatternGalleryVm>(projectEntry.Open());

                    foreach (var pattern in project.Patterns) {
                        ViewModel.Patterns.Add(pattern);
                    }
                } else {
                    string archiveFolderName;
                    using (ZipArchive archive = ZipFile.Open(path, ZipArchiveMode.Read)) {
                        archiveFolderName = archive.Entries[0].FullName.Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries)[0];

                        if (ViewModel.FileHandler.CollectionFolderExists(archiveFolderName)) {
                            throw new DuplicateNameException($"A collection with the name \"{archiveFolderName}\" already exists in {ViewModel.FileHandler.BasePath}.");
                        }

                        archive.ExtractToDirectory(ViewModel.FileHandler.BasePath);
                    }

                    CoreMessages.QueueMessage("Successfully imported the collection!");

                    var result2 = await MessageDialog.ShowAsync(
                        "Do you want to load the newly imported collection right now?\n Warning: Unsaved changes will be lost.",
                        "Load new collection",
                        MessageDialogButtons.YesNo);

                    if (result2 != CoreMessageResult.Yes) {
                        return;
                    }

                    string collectionFolderPath = Path.Combine(ViewModel.FileHandler.BasePath, archiveFolderName);
                    string savePath = Directory.GetFiles(collectionFolderPath).First(o => Path.GetExtension(o).ToLower() == ".json");
                    var project = ProjectManager.LoadJson<PatternGalleryVm>(savePath);

                    SetSaveData(project);
                }
            } catch (ArgumentException) { } catch (Exception ex) {
                ex.Show();
            }
        }

        private void ExportCollection_Click(object sender, RoutedEventArgs e) {
            try {
                string exportFolder = MainWindow.ExportPath;
                string saveName = ViewModel.CollectionName;
                string savePath = Path.Combine(exportFolder, saveName + ".zip");

                using (FileStream zipToOpen = new FileStream(savePath, FileMode.OpenOrCreate)) {
                    using (ZipArchive archive = new ZipArchive(zipToOpen, ZipArchiveMode.Create)) {
                        var saveEntryName = Path.Combine(ViewModel.FileHandler.CollectionFolderName, saveName + ".json");
                        ZipArchiveEntry saveEntry = archive.CreateEntry(saveEntryName);
                        using (StreamWriter writer = new StreamWriter(saveEntry.Open())) {
                            ProjectManager.WriteJson(writer, GetSaveData());
                        }

                        foreach (var pattern in ViewModel.Patterns) {
                            var patternFilePath = ViewModel.FileHandler.GetPatternPath(pattern.FileName);
                            var entryName = ViewModel.FileHandler.GetPatternRelativePath(pattern.FileName);
                            archive.CreateEntryFromFile(patternFilePath, entryName);
                        }
                    }
                }

                CoreMessages.QueueMessage("Successfully exported this collection!");

                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exportFolder) { UseShellExecute = true });
            } catch (ArgumentException) { } catch (Exception ex) {
                ex.Show();
            }
        }
    }
}
