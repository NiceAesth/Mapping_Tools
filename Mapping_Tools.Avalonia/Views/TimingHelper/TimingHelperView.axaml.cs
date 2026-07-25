using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Mapping_Tools.Classes.BeatmapHelper;
using Mapping_Tools.Classes.BeatmapHelper.Enums;
using Mapping_Tools.Classes.MathUtil;
using Mapping_Tools.Classes.SystemTools;
using Mapping_Tools.Classes.SystemTools.QuickRun;
using Mapping_Tools.Classes.ToolHelpers;
using Mapping_Tools.Viewmodels;

namespace Mapping_Tools.Views.TimingHelper {
    [SmartQuickRunUsage(SmartQuickRunTargets.Always)]
    [VerticalContentScroll]
    [HorizontalContentScroll]
    public partial class TimingHelperView : SingleRunMappingTool, IQuickRun, ISavable<TimingHelperVm> {
        public static readonly string ToolName = "Timing Helper";

        public static readonly string ToolDescription = $@"Timing Helper is meant to speed up your timing job by placing the redlines for you. You only have to tell it exactly where all the sounds are.{Environment.NewLine}What you do is place 'markers' exactly on the correct timing of sounds. These markers can be hit objects, bookmarks, greenlines and redlines.{Environment.NewLine}Timing Helper will then adjust BPM and/or add redlines to make every marker be snapped.";

        public TimingHelperView() {
            InitializeComponent();
            DataContext = new TimingHelperVm();
            ProjectManager.LoadProject(this, message: false);
        }

        public TimingHelperVm ViewModel => (TimingHelperVm) DataContext;

        protected override void BackgroundWorker_DoWork(object sender, DoWorkEventArgs e) {
            e.Result = Adjust_Timing((TimingHelperVm) e.Argument, sender as BackgroundWorker);
        }

        private void Start_Click(object sender, RoutedEventArgs e) {
            RunTool(MainWindow.AppWindow.GetCurrentMaps(), SettingsManager.Settings.AlwaysQuickRun);
        }

        public void QuickRun() {
            RunTool(new[] { IOHelper.GetCurrentBeatmapOrCurrentBeatmap() }, true);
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

        private string Adjust_Timing(TimingHelperVm arg, BackgroundWorker worker) {
            int redlinesAdded = 0;

            var reader = EditorReaderStuff.GetFullEditorReaderOrNot();

            foreach (string path in arg.Paths) {
                var editor = EditorReaderStuff.GetNewestVersionOrNot(path, reader);
                Beatmap beatmap = editor.Beatmap;
                Timing timing = beatmap.BeatmapTiming;

                List<Marker> markers = new List<Marker>();
                if (arg.Objects) {
                    markers.AddRange(beatmap.HitObjects.Select(ho => new Marker(ho.Time)));
                }
                if (arg.Bookmarks) {
                    markers.AddRange(beatmap.GetBookmarks().Select(time => new Marker(time)));
                }
                if (arg.Greenlines) {
                    markers.AddRange(from tp in timing.TimingPoints where !tp.Uninherited select new Marker(tp.Offset));
                }
                if (arg.Redlines) {
                    markers.AddRange(from tp in timing.TimingPoints where tp.Uninherited select new Marker(tp.Offset));
                }

                UpdateProgressBar(worker, 20);

                markers = markers.OrderBy(o => o.Time).ToList();

                if (!timing.TimingPoints.Any(tp => tp.Uninherited)) {
                    timing.Add(new TimingPoint(0, 1000, 4, SampleSet.Soft, 0, 100, true, false, false));
                }

                var newMarkers = new List<Marker>(markers.Count);
                newMarkers.AddRange(markers.Where((t, i) => i == 0 || Math.Abs(t.Time - markers[i - 1].Time) >= arg.Leniency + Precision.DoubleEpsilon));
                markers = newMarkers;

                foreach (var marker in markers) {
                    double time = marker.Time;

                    TimingPoint redline = timing.GetRedlineAtTime(time - 1);

                    double resnappedTime = timing.Resnap(time, arg.BeatDivisors, false, tp: redline);

                    double beatsFromRedline = (resnappedTime - redline.Offset) / redline.MpB;

                    if (MathHelper.ApproximatelyEquivalent(beatsFromRedline, 0, 0.0001)) {
                        beatsFromRedline = arg.BeatDivisors.Min(o => o.GetValue());
                    }
                    if (time == redline.Offset) {
                        beatsFromRedline = 0;
                    }

                    double beatsFromLastMarker = beatsFromRedline;

                    List<Marker> timesBefore = markers.Where(o => o.Time < time && o.Time > redline.Offset).ToList();

                    if (timesBefore.Count > 0) {
                        double lastTime = timesBefore.Last().Time;
                        double resnappedTimeL = timing.Resnap(lastTime, arg.BeatDivisors, false);

                        beatsFromLastMarker = (resnappedTime - resnappedTimeL) / redline.MpB;

                        if (MathHelper.ApproximatelyEquivalent(beatsFromLastMarker, 0, 0.0001)) {
                            beatsFromLastMarker = arg.BeatDivisors.Min(o => o.GetValue());
                        }
                        if (lastTime == time) {
                            beatsFromLastMarker = 0;
                        }
                    }

                    marker.BeatsFromLastMarker = beatsFromLastMarker;

                    if (arg.BeatsBetween != -1) {
                        marker.BeatsFromLastMarker = arg.BeatsBetween;
                    }
                }

                if (!arg.Redlines) {
                    var first = timing.TimingPoints.FirstOrDefault(o => o.Uninherited);
                    timing.RemoveAll(o => o.Uninherited && o != first);
                }

                UpdateProgressBar(worker, 40);

                for (int i = 0; i < markers.Count; i++) {
                    Marker marker = markers[i];
                    double time = marker.Time;

                    TimingPoint redline = timing.GetRedlineAtTime(time - 1);

                    double beatsFromLastMarker = marker.BeatsFromLastMarker;

                    if (beatsFromLastMarker == 0) {
                        continue;
                    }

                    List<Marker> markersBefore = markers.Where(o => o.Time < time && o.Time > redline.Offset).ToList();
                    markersBefore.Add(marker);

                    double mpb = 0;
                    double beatsFromRedline = 0;
                    foreach (Marker markerB in markersBefore) {
                        beatsFromRedline += markerB.BeatsFromLastMarker;
                        mpb += GetMpB(markerB.Time - redline.Offset, beatsFromRedline, 0);
                    }
                    mpb /= markersBefore.Count;

                    bool canChangeRedline = CheckMpB(mpb, markersBefore, redline, arg);

                    if (canChangeRedline) {
                        mpb = HumanRoundMpB(mpb, markersBefore, redline, arg);

                        redline.MpB = mpb;
                    } else {
                        markersBefore.Remove(marker);
                        double lastTime = markersBefore.Last().Time;

                        TimingPoint newRedline = redline.Copy();
                        TimingPoint lastHitsounds = timing.GetTimingPointAtTime(lastTime + 5);
                        newRedline.Offset = lastTime;
                        newRedline.OmitFirstBarLine = arg.OmitBarline;
                        newRedline.Kiai = lastHitsounds.Kiai;
                        newRedline.SampleIndex = lastHitsounds.SampleIndex;
                        newRedline.SampleSet = lastHitsounds.SampleSet;
                        newRedline.Volume = lastHitsounds.Volume;
                        timing.Add(newRedline);

                        newRedline.MpB = GetMpB(time - lastTime, beatsFromLastMarker, arg.Leniency);

                        redlinesAdded++;
                    }

                    UpdateProgressBar(worker, i * 60 / markers.Count + 40);
                }

                editor.SaveFile();
            }

            UpdateProgressBar(worker, 100);

            RunFinished?.Invoke(this, new RunToolCompletedEventArgs(true, reader != null, arg.Quick));

            string message = $"Successfully added {redlinesAdded} redlines!";

            return arg.Quick ? string.Empty : message;
        }

        private static bool CheckMpB(double mpbNew, IEnumerable<Marker> markers, TimingPoint redline, TimingHelperVm arg) {
            double mpbOld = redline.MpB;
            double beatsFromRedline = 0;
            bool canChangeRedline = true;
            foreach (Marker markerB in markers) {
                double timeB = markerB.Time;
                beatsFromRedline += markerB.BeatsFromLastMarker;

                redline.MpB = mpbNew;
                double resnappedTimeBa = redline.Offset + redline.MpB * beatsFromRedline;
                double beatsFromRedlineBa = (resnappedTimeBa - redline.Offset) / redline.MpB;

                redline.MpB = mpbOld;

                if (MathHelper.ApproximatelyEquivalent(beatsFromRedlineBa, beatsFromRedline, 0.1) && IsSnapped(timeB, resnappedTimeBa, arg.Leniency)) {
                    continue;
                }
                canChangeRedline = false;
            }
            return canChangeRedline;
        }

        private static double HumanRoundMpB(double mpb, IReadOnlyCollection<Marker> markers, TimingPoint redline, TimingHelperVm arg) {
            double bpm = 60000 / mpb;

            double mpbInteger = 60000 / Math.Round(bpm);
            if (CheckMpB(mpbInteger, markers, redline, arg)) {
                return mpbInteger;
            }

            double mpbHalves = 60000 / (Math.Round(bpm * 2) / 2);
            if (CheckMpB(mpbHalves, markers, redline, arg)) {
                return mpbHalves;
            }

            double mpbTenths = 60000 / (Math.Round(bpm * 10) / 10);
            if (CheckMpB(mpbTenths, markers, redline, arg)) {
                return mpbTenths;
            }

            double mpbHundredths = 60000 / (Math.Round(bpm * 100) / 100);
            if (CheckMpB(mpbHundredths, markers, redline, arg)) {
                return mpbHundredths;
            }

            double mpbThousandths = 60000 / (Math.Round(bpm * 1000) / 1000);
            if (CheckMpB(mpbThousandths, markers, redline, arg)) {
                return mpbThousandths;
            }

            return mpb;
        }

        private static double GetMpB(double timeFromRedline, double beatsFromRedline, double leniency) {
            double mpb = timeFromRedline / beatsFromRedline;
            double bpm = 60000 / mpb;

            double mpbInteger = 60000 / Math.Round(bpm);
            if (IsSnapped(timeFromRedline, mpbInteger * beatsFromRedline, leniency)) {
                return mpbInteger;
            }

            double mpbHalves = 60000 / (Math.Round(bpm * 2) / 2);
            if (IsSnapped(timeFromRedline, mpbHalves * beatsFromRedline, leniency)) {
                return mpbHalves;
            }

            double mpbTenths = 60000 / (Math.Round(bpm * 10) / 10);
            if (IsSnapped(timeFromRedline, mpbTenths * beatsFromRedline, leniency)) {
                return mpbTenths;
            }

            double mpbHundredths = 60000 / (Math.Round(bpm * 100) / 100);
            if (IsSnapped(timeFromRedline, mpbHundredths * beatsFromRedline, leniency)) {
                return mpbHundredths;
            }

            double mpbThousandths = 60000 / (Math.Round(bpm * 1000) / 1000);
            if (IsSnapped(timeFromRedline, mpbThousandths * beatsFromRedline, leniency)) {
                return mpbThousandths;
            }

            return mpb;
        }

        private static bool IsSnapped(double time, double resnappedTime, double leniency = 3) {
            return Math.Abs(resnappedTime - time) <= leniency;
        }

        private class Marker {
            public double Time { get; }
            public double BeatsFromLastMarker { get; set; }

            public Marker(double time) {
                Time = time;
                BeatsFromLastMarker = 0;
            }
        }

        public event EventHandler RunFinished;

        public TimingHelperVm GetSaveData() {
            return ViewModel;
        }

        public void SetSaveData(TimingHelperVm saveData) {
            DataContext = saveData;
        }

        public string AutoSavePath => Path.Combine(MainWindow.AppDataPath, "timinghelperproject.json");

        public string DefaultSaveFolder => Path.Combine(MainWindow.AppDataPath, "Timing Helper Projects");
    }
}
