using System;
using System.Collections.Generic;
using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Mapping_Tools.Classes.BeatmapHelper;
using Mapping_Tools.Classes.SystemTools;
using Mapping_Tools.Classes.SystemTools.QuickRun;
using Mapping_Tools.Classes.ToolHelpers;
using Mapping_Tools.Viewmodels;

namespace Mapping_Tools.Views.AutoFailDetector {
    [SmartQuickRunUsage(SmartQuickRunTargets.Always)]
    [VerticalContentScroll]
    public partial class AutoFailDetectorView : SingleRunMappingTool, IQuickRun {
        private List<double> unloadingObjects;
        private List<double> potentialUnloadingObjects;
        private List<double> potentialDisruptors;
        private double endTimeMonitor;

        public event EventHandler RunFinished;

        public static readonly string ToolName = "Auto-fail Detector";

        public static readonly string ToolDescription = $"Detects cases of incorrect object loading in a beatmap which makes osu! unable to calculate scores correctly.{Environment.NewLine} Auto-fail is most often caused by placing other hit objects during sliders, so there are multiple hit objects going on at the same time also known as \"2B\" patterns.{Environment.NewLine} Use the AR and OD override options to see what would happen when you use hardrock mod on the map.";

        public AutoFailDetectorView() {
            InitializeComponent();
            DataContext = new AutoFailDetectorVm();

            Verbose = true;
        }

        public AutoFailDetectorVm ViewModel => (AutoFailDetectorVm) DataContext;

        private void Start_Click(object sender, RoutedEventArgs e) {
            RunTool(MainWindow.AppWindow.GetCurrentMaps(), quick: SettingsManager.Settings.AlwaysQuickRun);
        }

        public void QuickRun() {
            RunTool(new[] { IOHelper.GetCurrentBeatmapOrCurrentBeatmap() }, quick: true);
        }

        private void RunTool(string[] paths, bool quick = false) {
            if (!CanRun) return;

            TopLevel.GetTopLevel(this)?.FocusManager?.ClearFocus();

            ViewModel.Paths = paths;
            ViewModel.Quick = quick;

            BackgroundWorker.RunWorkerAsync(ViewModel);
            CanRun = false;
        }

        protected override void BackgroundWorker_DoWork(object sender, DoWorkEventArgs e) {
            var bgw = sender as BackgroundWorker;
            e.Result = Run_Program((AutoFailDetectorVm) e.Argument, bgw);
        }

        protected override void BackgroundWorker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e) {
            if (e.Error == null) {
                FillTimeLine();
            }
            base.BackgroundWorker_RunWorkerCompleted(sender, e);
        }

        private string Run_Program(AutoFailDetectorVm args, BackgroundWorker worker) {
            var reader = EditorReaderStuff.GetFullEditorReaderOrNot();
            var editor = EditorReaderStuff.GetNewestVersionOrNot(args.Paths[0], reader);
            var beatmap = editor.Beatmap;

            var ar = args.ApproachRateOverride == -1
                ? editor.Beatmap.Difficulty["ApproachRate"].DoubleValue
                : args.ApproachRateOverride;
            var approachTime = (int) Beatmap.GetApproachTime(ar);

            var od = args.OverallDifficultyOverride == -1
                ? editor.Beatmap.Difficulty["OverallDifficulty"].DoubleValue
                : args.OverallDifficultyOverride;
            var window50 = (int) Math.Ceiling(200 - 10 * od);

            var mapStartTime = (int) beatmap.GetMapStartTime();
            var mapEndTime = (int) beatmap.GetMapEndTime();
            var autoFailTime = (int) beatmap.GetAutoFailCheckTime();

            var autoFailDetector = new Classes.Tools.AutoFailDetector(beatmap.HitObjects,
                mapStartTime, mapEndTime, autoFailTime,
                approachTime, window50, args.PhysicsUpdateLeniency);

            var autoFail = autoFailDetector.DetectAutoFail();

            UpdateProgressBar(worker, 33);

            if (args.GetAutoFailFix) {
                var placedFix = autoFailDetector.AutoFailFixDialogue(args.AutoPlaceFix);

                if (placedFix) {
                    editor.SaveFile();
                }
            }

            UpdateProgressBar(worker, 67);

            unloadingObjects = args.ShowUnloadingObjects ? autoFailDetector.UnloadingObjects : new List<double>();
            potentialUnloadingObjects = args.ShowPotentialUnloadingObjects ? autoFailDetector.PotentialUnloadingObjects : new List<double>();
            potentialDisruptors = args.ShowPotentialDisruptors ? autoFailDetector.Disruptors : new List<double>();

            endTimeMonitor = mapEndTime;

            UpdateProgressBar(worker, 100);

            RunFinished?.Invoke(this, new RunToolCompletedEventArgs(true, false, args.Quick));

            return autoFail ? $"{autoFailDetector.UnloadingObjects.Count} unloading objects detected and {autoFailDetector.PotentialUnloadingObjects.Count} potential unloading objects detected!" :
                autoFailDetector.PotentialUnloadingObjects.Count > 0 ? $"No auto-fail, but {autoFailDetector.PotentialUnloadingObjects.Count} potential unloading objects detected." :
                "No auto-fail detected.";
        }

        private void FillTimeLine() {
            try {
                var markers = new List<(double, int)>();
                if (potentialUnloadingObjects != null) {
                    foreach (double time in potentialUnloadingObjects) {
                        markers.Add((time, 1));
                    }
                }
                if (potentialDisruptors != null) {
                    foreach (double time in potentialDisruptors) {
                        markers.Add((time, 4));
                    }
                }
                if (unloadingObjects != null) {
                    foreach (double time in unloadingObjects) {
                        markers.Add((time, 3));
                    }
                }

                Timeline.EndTime = endTimeMonitor;
                Timeline.SetMarkers(markers);
                Timeline.IsVisible = true;
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
            }
        }
    }
}
