using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Mapping_Tools.Classes.BeatmapHelper;
using Mapping_Tools.Classes.SystemTools;
using Mapping_Tools.Classes.ToolHelpers;
using Mapping_Tools.Viewmodels;

namespace Mapping_Tools.Views.MetadataManager {
    public partial class MetadataManagerView : SingleRunMappingTool, ISavable<MetadataManagerVm> {
        public string AutoSavePath => Path.Combine(MainWindow.AppDataPath, "metadataproject.json");

        public string DefaultSaveFolder => Path.Combine(MainWindow.AppDataPath, "Metadata Manager Projects");

        public static readonly string ToolName = "Metadata Manager";

        public static readonly string ToolDescription = $@"To save you the time of editing metadata on every individual difficulty, edit metadata in this tool and copy it to multiple diffs anytime.{Environment.NewLine}You can also import metadata from beatmaps, so you can copy metadata from A to B.{Environment.NewLine}Save and load metadata configurations, so you can work on multiple mapsets without hassle.";

        public MetadataManagerView() {
            InitializeComponent();
            DataContext = new MetadataManagerVm();
            ProjectManager.LoadProject(this, message: false);
        }

        protected override void BackgroundWorker_DoWork(object sender, DoWorkEventArgs e) {
            var bgw = sender as BackgroundWorker;
            e.Result = Copy_Metadata((MetadataManagerVm) e.Argument, bgw);
        }

        private void Start_Click(object sender, RoutedEventArgs e) {
            TopLevel.GetTopLevel(this)?.FocusManager?.ClearFocus();

            var filesToCopy = ((MetadataManagerVm) DataContext).ExportPath.Split('|');
            foreach (var fileToCopy in filesToCopy) {
                BackupManager.SaveMapBackup(fileToCopy);
            }

            BackgroundWorker.RunWorkerAsync((MetadataManagerVm) DataContext);
            CanRun = false;
        }

        private static string Copy_Metadata(MetadataManagerVm arg, BackgroundWorker worker) {
            var paths = arg.ExportPath.Split('|');
            var mapsDone = 0;

            var reader = EditorReaderStuff.GetFullEditorReaderOrNot();

            foreach (var path in paths) {
                var editor = EditorReaderStuff.GetNewestVersionOrNot(path, reader);
                var beatmap = editor.Beatmap;

                beatmap.Metadata["ArtistUnicode"] = new TValue(arg.Artist);
                beatmap.Metadata["Artist"] = new TValue(arg.RomanisedArtist);
                beatmap.Metadata["TitleUnicode"] = new TValue(arg.Title);
                beatmap.Metadata["Title"] = new TValue(arg.RomanisedTitle);
                beatmap.Metadata["Creator"] = new TValue(arg.BeatmapCreator);
                beatmap.Metadata["Source"] = new TValue(arg.Source);
                beatmap.Metadata["Tags"] = new TValue(arg.Tags);

                beatmap.General["PreviewTime"] = new TValue(arg.PreviewTime.ToRoundInvariant());
                if (arg.UseComboColours) {
                    beatmap.ComboColours = new List<ComboColour>(arg.ComboColours);
                    beatmap.SpecialColours.Clear();
                    foreach (var specialColour in arg.SpecialColours) {
                        beatmap.SpecialColours.Add(specialColour.Name, specialColour);
                    }
                }

                if (arg.ResetIds) {
                    beatmap.Metadata["BeatmapID"] = new TValue(@"0");
                    beatmap.Metadata["BeatmapSetID"] = new TValue(@"-1");
                }

                editor.SaveFileWithNameUpdate();

                if (worker != null && worker.WorkerReportsProgress) {
                    worker.ReportProgress(++mapsDone * 100 / paths.Length);
                }
            }

            var message = $"Successfully exported metadata to {mapsDone} {(mapsDone == 1 ? "beatmap" : "beatmaps")}!";
            return message;
        }

        public MetadataManagerVm GetSaveData() {
            return (MetadataManagerVm) DataContext;
        }

        public void SetSaveData(MetadataManagerVm saveData) {
            DataContext = saveData;
        }
    }
}
