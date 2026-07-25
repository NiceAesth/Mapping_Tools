using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Mapping_Tools.Classes;
using Mapping_Tools.Classes.BeatmapHelper;
using Mapping_Tools.Classes.MathUtil;
using Mapping_Tools.Classes.SystemTools;
using Mapping_Tools.Classes.ToolHelpers;
using Mapping_Tools.Classes.Tools.ComboColourStudio;
using Mapping_Tools.Viewmodels;

namespace Mapping_Tools.Views.ComboColourStudio {
    public partial class ComboColourStudioView : SingleRunMappingTool, ISavable<ComboColourProject> {
        public string AutoSavePath => Path.Combine(MainWindow.AppDataPath, "combocolourproject.json");

        public string DefaultSaveFolder => Path.Combine(MainWindow.AppDataPath, "Combo Colour Studio Projects");

        public static readonly string ToolName = "Combo Colour Studio";

        public static readonly string ToolDescription = $@"With Combo Colour Studio you can easily customize the combo colours of your beatmap. AKA colour haxing.{Environment.NewLine}You define colored sections much like how you use timing points in the osu! editor. Just add a new colour point and define the sequence of combo colours.{Environment.NewLine}You can also define colour points which only work for one combo, so you can emphasize specific patterns using colour.{Environment.NewLine}You can get started by adding a combo colour using the plus on the bottom left or by importing combo colours from an existing map. The combo colours can be edited using the HEX value boxes.{Environment.NewLine}Add a colour point by clicking on the plus on the bottom right. Edit the colour sequence with the plus and minus buttons in each row.";

        private ComboColourStudioVm ViewModel => (ComboColourStudioVm) DataContext;

        public ComboColourStudioView() {
            InitializeComponent();
            DataContext = new ComboColourStudioVm();
            ProjectManager.LoadProject(this, message: false);
        }

        private async void ImportColoursButton_OnClick(object sender, RoutedEventArgs e) {
            try {
                var path = await GetImportBeatmapPath();
                if (!string.IsNullOrEmpty(path)) {
                    ViewModel.Project.ImportComboColoursFromBeatmap(path);
                }
            } catch (Exception ex) {
                ex.Show();
            }
        }

        private async void ImportColourHaxButton_OnClick(object sender, RoutedEventArgs e) {
            try {
                var path = await GetImportBeatmapPath();
                if (!string.IsNullOrEmpty(path)) {
                    ViewModel.Project.ImportColourHaxFromBeatmap(path);
                }
            } catch (Exception ex) {
                ex.Show();
            }
        }

        private async System.Threading.Tasks.Task<string> GetImportBeatmapPath() {
            var current = MainWindow.AppWindow.GetCurrentMaps().FirstOrDefault();
            if (!string.IsNullOrEmpty(current)) {
                return current;
            }

            var dialog = new Components.Dialogs.BeatmapImportDialog();
            return await dialog.ShowDialog<string>(MainWindow.AppWindow);
        }

        protected override void BackgroundWorker_DoWork(object sender, DoWorkEventArgs e) {
            var bgw = sender as BackgroundWorker;
            e.Result = Export_ComboColours((ComboColourStudioVm) e.Argument, bgw);
        }

        private void Start_Click(object sender, RoutedEventArgs e) {
            TopLevel.GetTopLevel(this)?.FocusManager?.ClearFocus();

            ViewModel.ExportPath = MainWindow.AppWindow.GetCurrentMapsString();

            var filesToCopy = ViewModel.ExportPath.Split('|');
            foreach (var fileToCopy in filesToCopy) {
                BackupManager.SaveMapBackup(fileToCopy);
            }

            BackgroundWorker.RunWorkerAsync(ViewModel);
            CanRun = false;
        }

        private static string Export_ComboColours(ComboColourStudioVm arg, BackgroundWorker worker) {
            var paths = arg.ExportPath.Split('|');
            var mapsDone = 0;

            var orderedColourPoints = arg.Project.ColourPoints.OrderBy(o => o.Time).ToList();
            var orderedComboColours = arg.Project.ComboColours.OrderBy(o => o.Name).ToList();

            var reader = EditorReaderStuff.GetFullEditorReaderOrNot();

            foreach (var path in paths) {
                var editor = EditorReaderStuff.GetNewestVersionOrNot(path, reader);
                var beatmap = editor.Beatmap;

                beatmap.ComboColours = new List<ComboColour>(arg.Project.ComboColours);

                if (beatmap.HitObjects.Count > 0 && orderedColourPoints.Count > 0) {
                    int lastColourPointColourIndex = -1;
                    var lastColourPoint = orderedColourPoints[0];
                    int lastColourIndex = 0;
                    var exceptions = new List<ColourPoint>();
                    foreach (var newCombo in beatmap.HitObjects.Where(o => o.ActualNewCombo && !o.IsSpinner)) {
                        int comboLength = GetComboLength(newCombo, beatmap.HitObjects);

                        var colourPoint = GetColourPoint(orderedColourPoints, newCombo.Time, exceptions, comboLength <= arg.Project.MaxBurstLength);
                        var colourSequence = colourPoint.ColourSequence.ToList();

                        if (colourPoint.Mode == ColourPointMode.Burst) {
                            exceptions.Add(colourPoint);
                        }

                        lastColourPointColourIndex = lastColourPointColourIndex == -1 || lastColourPoint.Equals(colourPoint) ?
                            lastColourPointColourIndex :
                            colourSequence.FindIndex(o => o.Name == orderedComboColours[lastColourIndex].Name);

                        var colourPointColourIndex = lastColourPointColourIndex == -1 || colourSequence.Count == 0
                            ? 0
                            : lastColourPoint.Equals(colourPoint) ?
                            MathHelper.Mod(lastColourPointColourIndex + 1, colourSequence.Count) :
                            lastColourPointColourIndex == 0 && colourSequence.Count > 1 ? 1 : 0;

                        var colourIndex = colourSequence.Count == 0 ? MathHelper.Mod(lastColourIndex + 1, orderedComboColours.Count) :
                            orderedComboColours.FindIndex(o => o.Name == colourSequence[colourPointColourIndex].Name);

                        if (colourIndex == -1) {
                            throw new ArgumentException($"Can not use colour {colourSequence[colourPointColourIndex].Name} of colour point at offset {colourPoint.Time} because it does not exist in the combo colours.");
                        }

                        var comboIncrease = MathHelper.Mod(colourIndex - lastColourIndex, arg.Project.ComboColours.Count);

                        newCombo.ComboSkip = MathHelper.Mod(comboIncrease - 1, arg.Project.ComboColours.Count);

                        if (!newCombo.NewCombo && newCombo.ComboSkip != 0) {
                            newCombo.NewCombo = true;
                        }

                        lastColourPointColourIndex = colourPointColourIndex;
                        lastColourPoint = colourPoint;
                        lastColourIndex = colourIndex;
                    }
                }

                editor.SaveFile();

                if (worker != null && worker.WorkerReportsProgress) {
                    worker.ReportProgress(++mapsDone * 100 / paths.Length);
                }
            }

            var message = $"Successfully exported colours to {mapsDone} {(mapsDone == 1 ? "beatmap" : "beatmaps")}!";
            return message;
        }

        private static int GetComboLength(HitObject newCombo, List<HitObject> hitObjects) {
            int count = 1;
            var index = hitObjects.IndexOf(newCombo);

            if (index == -1) {
                return 0;
            }

            while (++index < hitObjects.Count) {
                var hitObject = hitObjects[index];
                if (hitObject.NewCombo) {
                    return count;
                }

                count++;
            }

            return count;
        }

        private static ColourPoint GetColourPoint(IReadOnlyList<ColourPoint> colourPoints, double time, IReadOnlyCollection<ColourPoint> exceptions, bool includeBurst) {
            return colourPoints.Except(exceptions).LastOrDefault(o => o.Time <= time + 5 && (o.Mode != ColourPointMode.Burst || o.Time >= time - 5 && includeBurst)) ??
                                                                      colourPoints.Except(exceptions).FirstOrDefault(o => o.Mode != ColourPointMode.Burst) ??
                                                                      colourPoints[0];
        }

        public ComboColourProject GetSaveData() {
            return ViewModel.Project;
        }

        public void SetSaveData(ComboColourProject saveData) {
            ViewModel.Project = saveData;
        }
    }
}
