using Mapping_Tools.Classes.SystemTools;
using Mapping_Tools.Viewmodels;
using System;
using System.ComponentModel;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Mapping_Tools.Views.RhythmGuide {
    [VerticalContentScroll]
    public partial class RhythmGuideView : SingleRunMappingTool, ISavable<RhythmGuideVm> {
        public static readonly string ToolName = "Rhythm Guide";

        public static readonly string ToolDescription =
            $@"Make a beatmap with circles from the rhythm of multiple maps, so you have a reference for hitsounding." +
            $@"{Environment.NewLine}You can add the circles to an existing map or make a new map with the circles." +
            $@"{Environment.NewLine}Use the browse button to choose multiple maps at the same time.";

        public RhythmGuideView() {
            InitializeComponent();
            DataContext = new RhythmGuideVm();
            ProjectManager.LoadProject(this, message: false);
        }

        public RhythmGuideVm ViewModel => (RhythmGuideVm) DataContext;

        protected override void BackgroundWorker_DoWork(object sender, DoWorkEventArgs e) {
            var bgw = sender as BackgroundWorker;
            e.Result = GenerateRhythmGuide((Classes.Tools.RhythmGuide.RhythmGuideGeneratorArgs) e.Argument, bgw);
        }

        private void Start_Click(object sender, RoutedEventArgs e) {
            if (!CanRun) return;

            TopLevel.GetTopLevel(this)?.FocusManager?.ClearFocus();

            foreach (var fileToCopy in ViewModel.GuideGeneratorArgs.Paths) {
                BackupManager.SaveMapBackup(fileToCopy);
            }

            BackgroundWorker.RunWorkerAsync(ViewModel.GuideGeneratorArgs);
            CanRun = false;
        }

        private static string GenerateRhythmGuide(Classes.Tools.RhythmGuide.RhythmGuideGeneratorArgs args, BackgroundWorker worker) {
            Mapping_Tools.Classes.Tools.RhythmGuide.GenerateRhythmGuide(args);

            UpdateProgressBar(worker, 100);

            return args.ExportMode == Mapping_Tools.Classes.Tools.RhythmGuide.ExportMode.NewMap ? "" : "Done!";
        }

        public RhythmGuideVm GetSaveData() {
            return ViewModel;
        }

        public void SetSaveData(RhythmGuideVm saveData) {
            DataContext = saveData;
        }

        public string AutoSavePath => Path.Combine(MainWindow.AppDataPath, "rhythmguideproject.json");

        public string DefaultSaveFolder => Path.Combine(MainWindow.AppDataPath, "Rhythm Guide Projects");
    }
}
