using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Mapping_Tools.Classes.BeatmapHelper;
using Mapping_Tools.Classes.BeatmapHelper.Enums;
using Mapping_Tools.Classes.BeatmapHelper.Events;
using Mapping_Tools.Classes.HitsoundStuff;
using Mapping_Tools.Classes.MathUtil;
using Mapping_Tools.Classes.SystemTools;
using Mapping_Tools.Classes.ToolHelpers;
using Mapping_Tools.Viewmodels;

namespace Mapping_Tools.Views.HitsoundCopier {
    [VerticalContentScroll]
    public partial class HitsoundCopierView : SingleRunMappingTool, ISavable<HitsoundCopierVm> {
        public static readonly string ToolName = "Hitsound Copier";

        public static readonly string ToolDescription =
            $@"Copies hitsounds from A to B.{Environment.NewLine}There are 2 modes. " +
            $@"First mode is overwrite everything. " +
            $@"This will basically first remove the hitsounds from the map you’re copying to and then copy the hitsounds." +
            $@"{Environment.NewLine}Second mode is copying only the defined hitsounds." +
            $@" A defined hitsound is when there is something there in the map you’re copying from." +
            $@" This mode will copy over all the hitsounds from the map you’re copying from. " +
            $@"Anything in the map you’re copying to that has not been defined in the map you’re copying from will not change. " +
            $@"For instance muted sliderends will remain there.";

        public HitsoundCopierView() {
            InitializeComponent();
            DataContext = new HitsoundCopierVm();
            ProjectManager.LoadProject(this, message: false);
        }

        public HitsoundCopierVm ViewModel => (HitsoundCopierVm) DataContext;

        protected override void BackgroundWorker_DoWork(object sender, DoWorkEventArgs e) {
            var bgw = sender as BackgroundWorker;
            e.Result = Copy_Hitsounds((HitsoundCopierVm) e.Argument, bgw);
        }

        private void Start_Click(object sender, RoutedEventArgs e) {
            TopLevel.GetTopLevel(this)?.FocusManager?.ClearFocus();

            foreach (string fileToCopy in BeatmapToBox.Text.Split('|')) {
                BackupManager.SaveMapBackup(fileToCopy);
            }

            BackgroundWorker.RunWorkerAsync(ViewModel);
            CanRun = false;
        }

        private string Copy_Hitsounds(HitsoundCopierVm arg, BackgroundWorker worker) {
            var doMutedIndex = arg.MutedIndex >= 0;

            var paths = arg.PathTo.Split('|');
            var mapsDone = 0;
            var sampleSchema = new SampleSchema();

            var reader = EditorReaderStuff.GetFullEditorReaderOrNot();

            foreach (var pathTo in paths) {
                BeatmapEditor editorTo = EditorReaderStuff.GetNewestVersionOrNot(pathTo, reader);
                Beatmap beatmapTo = editorTo.Beatmap;
                Beatmap beatmapFrom;

                if (!string.IsNullOrEmpty(arg.PathFrom)) {
                    var editorFrom = EditorReaderStuff.GetNewestVersionOrNot(arg.PathFrom, reader);
                    beatmapFrom = editorFrom.Beatmap;
                } else {
                    beatmapFrom = beatmapTo.DeepCopy();
                    beatmapFrom.HitObjects.Clear();
                    beatmapFrom.BeatmapTiming.Clear();
                }

                Timeline processedTimeline;

                double firstTime = Math.Min(beatmapFrom.BeatmapTiming.TimingPoints.Count > 0 ?
                    beatmapTo.BeatmapTiming.TimingPoints[0].Offset :
                    double.PositiveInfinity, beatmapTo.BeatmapTiming.TimingPoints.Count > 0 ?
                    beatmapTo.BeatmapTiming.TimingPoints[0].Offset :
                    double.PositiveInfinity);

                List<double> getMuteTimes(Timeline tl) {
                    return arg.CopyVolumes && arg.AlwaysPreserve5Volume ? (from tloTo in tl.TimelineObjects
                        where Math.Abs(tloTo.SampleVolume) < Precision.DoubleEpsilon
                              && Math.Abs(tloTo.FenoSampleVolume - 5) < Precision.DoubleEpsilon
                        select tloTo.Time).ToList() : null;
                }

                void applyMuteTimes(List<double> muteTimes, Timeline tl, Beatmap beatmap) {
                    var timingPointsChangesMute = new List<TimingPointsChange>();
                    processedTimeline.GiveTimingPoints(beatmap.BeatmapTiming);

                    foreach (var tloTo in tl.TimelineObjects.Where(o =>
                                 Math.Abs(o.SampleVolume) < Precision.DoubleEpsilon && Precision.AlmostBigger(o.Time, firstTime))) {
                        if (muteTimes.Contains(tloTo.Time)) {
                            var tp = tloTo.HitsoundTimingPoint.Copy();
                            tp.Offset = tloTo.Time;
                            tp.Volume = 5;
                            timingPointsChangesMute.Add(new TimingPointsChange(tp, volume: true));
                        } else {
                            var tp = tloTo.HitsoundTimingPoint.Copy();
                            tp.Offset = tloTo.Time;
                            tp.Volume = tloTo.FenoSampleVolume;
                            timingPointsChangesMute.Add(new TimingPointsChange(tp, volume: true));
                        }
                    }

                    TimingPointsChange.ApplyChanges(beatmap.BeatmapTiming, timingPointsChangesMute);
                }

                if (arg.CopyMode == 0) {
                    var tlTo = beatmapTo.GetTimeline();
                    var tlFrom = beatmapFrom.GetTimeline();

                    var volumeMuteTimes = getMuteTimes(tlTo);

                    if (arg.CopyHitsounds) {
                        ResetHitObjectHitsounds(beatmapTo);
                        CopyHitsounds(arg, tlFrom, tlTo);
                    }

                    var timingPointsChanges = beatmapFrom.BeatmapTiming.TimingPoints.Select(tp =>
                        new TimingPointsChange(tp, sampleset: arg.CopySampleSets, index: arg.CopySampleSets,
                            volume: arg.CopyVolumes)).ToList();

                    var firstTimingPoint = beatmapFrom.BeatmapTiming.GetTimingPointAtTime(firstTime).Copy();
                    firstTimingPoint.Offset = firstTime;
                    timingPointsChanges.Add(new TimingPointsChange(firstTimingPoint, sampleset: arg.CopySampleSets, index: arg.CopySampleSets, volume: arg.CopyVolumes));

                    TimingPointsChange.ApplyChanges(beatmapTo.BeatmapTiming, timingPointsChanges, true);

                    processedTimeline = tlTo;

                    if (volumeMuteTimes != null) {
                        applyMuteTimes(volumeMuteTimes, processedTimeline, beatmapTo);
                    }
                } else {
                    var tlTo = beatmapTo.GetTimeline();
                    var tlFrom = beatmapFrom.GetTimeline();

                    var volumeMuteTimes = getMuteTimes(tlTo);

                    var timingPointsChanges = new List<TimingPointsChange>();
                    var mode = (GameMode) beatmapTo.General["Mode"].IntValue;
                    var mapDir = editorTo.GetParentFolder();
                    var firstSamples = HitsoundImporter.AnalyzeSamples(mapDir);

                    if (arg.CopyHitsounds) {
                        CopyHitsounds(arg, firstTime, beatmapTo, tlFrom, tlTo, timingPointsChanges, mode, mapDir, firstSamples, ref sampleSchema);
                    }

                    if (arg.CopyBodyHitsounds) {
                        foreach (var tp in from ho in beatmapTo.HitObjects
                            from tp in ho.BodyHitsounds
                            where beatmapFrom.HitObjects.Any(o => o.Time < tp.Offset && o.EndTime > tp.Offset)
                            where !tp.Uninherited
                            select tp) {
                            beatmapTo.BeatmapTiming.Remove(tp);
                        }

                        timingPointsChanges.AddRange(from ho in beatmapFrom.HitObjects
                            from tp in ho.BodyHitsounds
                            where beatmapTo.HitObjects.Any(o => o.Time < tp.Offset && o.EndTime > tp.Offset)
                            select new TimingPointsChange(tp.Copy(), sampleset: arg.CopySampleSets, index: arg.CopySampleSets,
                                volume: arg.CopyVolumes));
                    }

                    TimingPointsChange.ApplyChanges(beatmapTo.BeatmapTiming, timingPointsChanges);

                    processedTimeline = tlTo;

                    if (volumeMuteTimes != null) {
                        applyMuteTimes(volumeMuteTimes, processedTimeline, beatmapTo);
                    }
                }

                if (arg.CopyStoryboardedSamples) {
                    if (arg.CopyMode == 0) {
                        beatmapTo.StoryboardSoundSamples.Clear();
                    }

                    beatmapTo.GiveObjectsGreenlines();
                    processedTimeline.GiveTimingPoints(beatmapTo.BeatmapTiming);

                    var mapDir = editorTo.GetParentFolder();
                    var firstSamples = HitsoundImporter.AnalyzeSamples(mapDir, true);

                    var samplesTo = new HashSet<StoryboardSoundSample>(beatmapTo.StoryboardSoundSamples);
                    var mode = (GameMode) beatmapTo.General["Mode"].IntValue;

                    foreach (var sampleFrom in beatmapFrom.StoryboardSoundSamples) {
                        if (arg.IgnoreHitsoundSatisfiedSamples) {
                            var tloHere = processedTimeline.TimelineObjects.FindAll(o =>
                                Math.Abs(o.Time - sampleFrom.StartTime) <= arg.TemporalLeniency);
                            var samplesHere = new HashSet<string>();
                            foreach (var tlo in tloHere) {
                                foreach (var filename in tlo.GetPlayingFilenames(mode)) {
                                    var samplePath = Path.Combine(mapDir, filename);
                                    var fullPathExtLess = Path.Combine(Path.GetDirectoryName(samplePath),
                                        Path.GetFileNameWithoutExtension(samplePath));

                                    if (firstSamples.Keys.Contains(fullPathExtLess)) {
                                        samplePath = firstSamples[fullPathExtLess];
                                    }

                                    samplesHere.Add(samplePath);
                                }
                            }

                            var sbSamplePath = Path.Combine(mapDir, sampleFrom.FilePath);
                            var sbFullPathExtLess = Path.Combine(Path.GetDirectoryName(sbSamplePath),
                                Path.GetFileNameWithoutExtension(sbSamplePath));

                            if (firstSamples.Keys.Contains(sbFullPathExtLess)) {
                                sbSamplePath = firstSamples[sbFullPathExtLess];
                            }

                            if (samplesHere.Contains(sbSamplePath))
                                continue;
                        }

                        if (arg.IgnoreWheneverHitsound) {
                            if (processedTimeline.TimelineObjects.Any(o => Math.Abs(o.Time - sampleFrom.StartTime) <= arg.TemporalLeniency)) {
                                continue;
                            }
                        }

                        if (!samplesTo.Contains(sampleFrom)) {
                            beatmapTo.StoryboardSoundSamples.Add(sampleFrom);
                        }
                    }

                    beatmapTo.StoryboardSoundSamples.Sort();
                }

                if (arg.MuteSliderends) {
                    var timingPointsChanges = new List<TimingPointsChange>();
                    beatmapTo.GiveObjectsGreenlines();
                    processedTimeline.GiveTimingPoints(beatmapTo.BeatmapTiming);

                    foreach (var tloTo in processedTimeline.TimelineObjects.Where(o => Precision.AlmostBigger(o.Time, firstTime))) {
                        if (FilterMuteTlo(tloTo, beatmapTo, arg)) {
                            tloTo.SampleSet = arg.MutedSampleSet;
                            tloTo.AdditionSet = 0;
                            tloTo.Normal = false;
                            tloTo.Whistle = false;
                            tloTo.Finish = false;
                            tloTo.Clap = false;

                            tloTo.HitsoundsToOrigin();

                            var tp = tloTo.HitsoundTimingPoint.Copy();
                            tp.Offset = tloTo.Time;
                            tp.SampleSet = arg.MutedSampleSet;
                            tp.SampleIndex = arg.MutedIndex;
                            tp.Volume = 5;
                            timingPointsChanges.Add(new TimingPointsChange(tp, sampleset: true, index: doMutedIndex,
                                volume: true));
                        } else {
                            var tp = tloTo.HitsoundTimingPoint.Copy();
                            tp.Offset = tloTo.Time;
                            timingPointsChanges.Add(new TimingPointsChange(tp, sampleset: true, index: doMutedIndex,
                                volume: true));
                        }
                    }

                    TimingPointsChange.ApplyChanges(beatmapTo.BeatmapTiming, timingPointsChanges);
                }

                editorTo.SaveFile();

                if (worker != null && worker.WorkerReportsProgress) {
                    worker.ReportProgress(++mapsDone * 100 / paths.Length);
                }
            }

            if (sampleSchema.Count > 0) {
                string exportFolder = MainWindow.ExportPath;

                DirectoryInfo di = new DirectoryInfo(exportFolder);
                foreach (FileInfo file in di.GetFiles()) {
                    file.Delete();
                }

                HitsoundExporter.ExportSampleSchema(sampleSchema, exportFolder);

                OpenInShell(exportFolder);
            }

            return "Done!";
        }

        private static void OpenInShell(string path) {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) {
                UseShellExecute = true
            });
        }

        private static void CopyHitsounds(HitsoundCopierVm arg, Timeline tlFrom, Timeline tlTo) {
            foreach (var tloFrom in tlFrom.TimelineObjects.Where(o => o.HasHitsound)) {
                var tloTo = tlTo.GetNearestTlo(tloFrom.Time, true);

                if (tloTo != null &&
                    Math.Abs(Math.Round(tloFrom.Time) - Math.Round(tloTo.Time)) <= arg.TemporalLeniency) {
                    CopyHitsounds(arg, tloFrom, tloTo);
                }

                tloFrom.CanCopy = false;
            }
        }

        private void CopyHitsounds(HitsoundCopierVm arg, double firstTime, Beatmap beatmapTo,
            Timeline tlFrom, Timeline tlTo,
            List<TimingPointsChange> timingPointsChanges, GameMode mode, string mapDir,
            Dictionary<string, string> firstSamples, ref SampleSchema sampleSchema) {

            var customSampledTimes = new HashSet<int>();
            var tloToSliderSlide = new List<TimelineObject>();

            foreach (var tloFrom in tlFrom.TimelineObjects.Where(o => o.HasHitsound)) {
                var tloTo = tlTo.GetNearestTlo(tloFrom.Time, true);

                if (tloTo != null &&
                    Math.Abs(Math.Round(tloFrom.Time) - Math.Round(tloTo.Time)) <= arg.TemporalLeniency) {
                    CopyHitsounds(arg, tloFrom, tloTo);

                    if (Precision.AlmostBigger(tloTo.Time, firstTime)) {
                        var tp = tloFrom.HitsoundTimingPoint.Copy();
                        tp.Offset = tloTo.Time;
                        timingPointsChanges.Add(new TimingPointsChange(tp, sampleset: arg.CopySampleSets,
                            index: arg.CopySampleSets, volume: arg.CopyVolumes));
                    }
                }
                else
                if (arg.CopyToSliderTicks &&
                           FindSliderTickInRange(beatmapTo, tloFrom.Time - arg.TemporalLeniency, tloFrom.Time + arg.TemporalLeniency, out var sliderTickTime, out var tickSlider) &&
                           !customSampledTimes.Contains((int) sliderTickTime)) {
                    List<string> sampleFilenames = tloFrom.GetFirstPlayingFilenames(mode, mapDir, firstSamples, false);
                    List<SampleGeneratingArgs> samples = sampleFilenames
                        .Select(o => new SampleGeneratingArgs(Path.Combine(mapDir, o)))
                        .Where(o => SampleImporter.ValidateSampleArgs(o, true))
                        .ToList();

                    if (samples.Count > 0) {
                        if (sampleSchema.AddHitsound(samples, "slidertick", tloFrom.FenoSampleSet,
                            out int index, out var sampleSet, arg.StartIndex)) {
                            var oldIndex = tloFrom.HitsoundTimingPoint.SampleIndex;
                            var oldSampleSet = tloFrom.HitsoundTimingPoint.SampleSet;
                            var oldSlideFilename =
                                $"{oldSampleSet.ToString().ToLower()}-sliderslide{(oldIndex == 1 ? string.Empty : oldIndex.ToInvariant())}";
                            var oldSlidePath = Path.Combine(mapDir, oldSlideFilename);

                            if (firstSamples.ContainsKey(oldSlidePath)) {
                                oldSlidePath = firstSamples[oldSlidePath];
                                var slideGeneratingArgs = new SampleGeneratingArgs(oldSlidePath);
                                var newSlideFilename =
                                    $"{sampleSet.ToString().ToLower()}-sliderslide{index.ToInvariant()}";

                                sampleSchema.Add(newSlideFilename,
                                    new List<SampleGeneratingArgs> {slideGeneratingArgs});
                            }
                        }

                        tickSlider.SampleSet = SampleSet.None;

                        var tp = tloFrom.HitsoundTimingPoint.Copy();
                        tp.Offset = sliderTickTime;
                        tp.SampleIndex = index;
                        tp.SampleSet = sampleSet;
                        tp.Volume = tloFrom.FenoSampleVolume;
                        timingPointsChanges.Add(new TimingPointsChange(tp, sampleset: arg.CopySampleSets,
                            index: arg.CopySampleSets, volume: arg.CopyVolumes));

                        var tp2 = tloFrom.HitsoundTimingPoint.Copy();
                        tp2.Offset = sliderTickTime + 5;
                        timingPointsChanges.Add(new TimingPointsChange(tp2, sampleset: arg.CopySampleSets,
                            index: arg.CopySampleSets, volume: arg.CopyVolumes));

                        customSampledTimes.Add((int) sliderTickTime);
                    }
                }
                else
                if (arg.CopyToSliderSlides) {
                    tloToSliderSlide.Add(tloFrom);
                }

                tloFrom.CanCopy = false;
            }

            foreach (var tlo in tloToSliderSlide) {
                if (!FindSliderAtTime(beatmapTo, tlo.Time, out var slideSlider) ||
                      customSampledTimes.Contains((int)tlo.Time))
                    continue;

                List<string> sampleFilenames = tlo.GetFirstPlayingFilenames(mode, mapDir, firstSamples, false);
                List<SampleGeneratingArgs> samples = sampleFilenames
                    .Select(o => new SampleGeneratingArgs(Path.Combine(mapDir, o)))
                    .Where(o => SampleImporter.ValidateSampleArgs(o))
                    .ToList();

                if (samples.Count > 0) {
                    sampleSchema.AddHitsound(samples, "sliderslide", tlo.FenoSampleSet,
                        out int index, out var sampleSet, arg.StartIndex);

                    var tp = tlo.HitsoundTimingPoint.Copy();
                    tp.Offset = tlo.Time;
                    tp.SampleIndex = index;
                    tp.SampleSet = sampleSet;
                    tp.Volume = tlo.FenoSampleVolume;
                    timingPointsChanges.Add(new TimingPointsChange(tp, sampleset: arg.CopySampleSets,
                        index: arg.CopySampleSets, volume: arg.CopyVolumes));

                    slideSlider.SampleSet = SampleSet.None;
                }
            }

            foreach (var tloTo in tlTo.TimelineObjects) {
                if (!tloTo.CanCopy || !Precision.AlmostBigger(tloTo.Time, firstTime)) continue;
                var tp = tloTo.HitsoundTimingPoint.Copy();
                var holdSampleset = arg.CopySampleSets && tloTo.SampleSet == SampleSet.None;
                var holdIndex = arg.CopySampleSets && !(tloTo.CanCustoms && tloTo.CustomIndex != 0);

                if (holdSampleset || holdIndex) {
                    var nativeSamples = tloTo.GetFirstPlayingFilenames(mode, mapDir, firstSamples);

                    if (holdSampleset) {
                        var oldSampleSet = tloTo.FenoSampleSet;
                        var newSampleSet = tloTo.FenoSampleSet;
                        var latest = double.NegativeInfinity;
                        foreach (TimingPointsChange tpc in timingPointsChanges) {
                            if (!tpc.Sampleset || !(tpc.MyTp.Offset <= tloTo.Time) || !(tpc.MyTp.Offset >= latest))
                                continue;
                            newSampleSet = tpc.MyTp.SampleSet;
                            latest = tpc.MyTp.Offset;
                        }

                        tp.SampleSet = newSampleSet;
                        tloTo.GiveHitsoundTimingPoint(tp);
                        var newSamples = tloTo.GetFirstPlayingFilenames(mode, mapDir, firstSamples);
                        tp.SampleSet = nativeSamples.SequenceEqual(newSamples) ? newSampleSet : oldSampleSet;
                    }

                    if (holdIndex) {
                        var oldIndex = tloTo.FenoCustomIndex;
                        var newIndex = tloTo.FenoCustomIndex;
                        var latest = double.NegativeInfinity;
                        foreach (var tpc in timingPointsChanges) {
                            if (!tpc.Index || !(tpc.MyTp.Offset <= tloTo.Time) || !(tpc.MyTp.Offset >= latest))
                                continue;
                            newIndex = tpc.MyTp.SampleIndex;
                            latest = tpc.MyTp.Offset;
                        }

                        tp.SampleIndex = newIndex;
                        tloTo.GiveHitsoundTimingPoint(tp);
                        var newSamples = tloTo.GetFirstPlayingFilenames(mode, mapDir, firstSamples);
                        tp.SampleIndex = nativeSamples.SequenceEqual(newSamples) ? newIndex : oldIndex;
                    }

                    tloTo.GiveHitsoundTimingPoint(tp);
                }

                tp.Offset = tloTo.Time;
                timingPointsChanges.Add(new TimingPointsChange(tp, sampleset: holdSampleset, index: holdIndex,
                    volume: arg.CopyVolumes));
            }
        }

        private static bool FindSliderTickInRange(Beatmap beatmap, double startTime, double endTime, out double sliderTickTime, out HitObject tickSlider) {
            var tickrate = beatmap.Difficulty.TryGetValue("SliderTickRate", out TValue tickRateValue)
                ? tickRateValue.DoubleValue : 1.0;

            foreach (var slider in beatmap.HitObjects.Where(o => o.IsSlider &&
                                                                 !double.IsNaN(o.SliderVelocity) &&
                                                                 (o.Time < endTime || o.EndTime > startTime))) {
                foreach (var t in slider.GetSliderTickTimes(tickrate)) {
                    if (!(t >= startTime && t <= endTime)) {
                        continue;
                    }

                    sliderTickTime = t;
                    tickSlider = slider;
                    return true;
                }
            }

            sliderTickTime = -1;
            tickSlider = null;
            return false;
        }

        private static bool FindSliderAtTime(Beatmap beatmap, double time, out HitObject slider) {
            slider = beatmap.HitObjects.FirstOrDefault(ho => ho.IsSlider && ho.Time < time && ho.EndTime > time);
            return slider != null;
        }

        private static void CopyHitsounds(HitsoundCopierVm arg, TimelineObject tloFrom, TimelineObject tloTo) {
            tloTo.SampleSet = tloFrom.SampleSet;
            tloTo.AdditionSet = tloFrom.AdditionSet;
            tloTo.Normal = tloFrom.Normal;
            tloTo.Whistle = tloFrom.Whistle;
            tloTo.Finish = tloFrom.Finish;
            tloTo.Clap = tloFrom.Clap;

            if (tloTo.CanCustoms) {
                tloTo.CustomIndex = tloFrom.CustomIndex;
                tloTo.SampleVolume = tloFrom.SampleVolume;
                tloTo.Filename = tloFrom.Filename;
            }

            if (tloTo.IsSliderHead && tloFrom.IsSliderHead && arg.CopyBodyHitsounds) {
                tloTo.Origin.Hitsounds = tloFrom.Origin.Hitsounds;
                tloTo.Origin.SampleSet = tloFrom.Origin.SampleSet;
                tloTo.Origin.AdditionSet = tloFrom.Origin.AdditionSet;
            }

            tloTo.HitsoundsToOrigin();
            tloTo.CanCopy = false;
        }

        private static void ResetHitObjectHitsounds(Beatmap beatmap) {
            foreach (var ho in beatmap.HitObjects) {
                ho.Clap = false;
                ho.Whistle = false;
                ho.Finish = false;
                ho.Clap = false;
                ho.SampleSet = 0;
                ho.AdditionSet = 0;
                ho.CustomIndex = 0;
                ho.SampleVolume = 0;
                ho.Filename = "";

                if (!ho.IsSlider) continue;
                ho.EdgeHitsounds = ho.EdgeHitsounds.Select(o => 0).ToList();
                ho.EdgeSampleSets = ho.EdgeSampleSets.Select(o => SampleSet.None).ToList();
                ho.EdgeAdditionSets = ho.EdgeAdditionSets.Select(o => SampleSet.None).ToList();
            }
        }

        private static bool FilterMuteTlo(TimelineObject tloTo, Beatmap beatmapTo, HitsoundCopierVm arg) {
            if (!tloTo.CanCopy)
                return false;

            if (!(tloTo.IsSliderEnd || tloTo.IsSpinnerEnd))
                return false;

            if (tloTo.Repeat != 1) {
                return false;
            }

            if (tloTo.Whistle || tloTo.Finish || tloTo.Clap ||
                (arg.MutedSampleSet != SampleSet.None && tloTo.FenoSampleSet != arg.MutedSampleSet)) {
                return false;
            }

            var allBeatDivisors = arg.BeatDivisors.Concat(arg.MutedDivisors).ToList();

            var timingPoint = beatmapTo.BeatmapTiming.GetRedlineAtTime(tloTo.Time - 1);
            var resnappedTime = beatmapTo.BeatmapTiming.Resnap(tloTo.Time, allBeatDivisors, false, tp: timingPoint);
            var beatsFromRedline = (resnappedTime - timingPoint.Offset) / timingPoint.MpB;

            var possibleDivisors =
                allBeatDivisors.Where(d => Precision.AlmostEquals(beatsFromRedline % d.GetValue(), 0) ||
                                           Precision.AlmostEquals(beatsFromRedline % d.GetValue(), d.GetValue())).ToList();

            if (possibleDivisors.Count == 0 || possibleDivisors.TakeWhile(d => !arg.MutedDivisors.Contains(d)).Any()) {
                return false;
            }

            return Precision.AlmostBigger(tloTo.Origin.TemporalLength, arg.MinLength * timingPoint.MpB);
        }

        public HitsoundCopierVm GetSaveData() {
            return ViewModel;
        }

        public void SetSaveData(HitsoundCopierVm saveData) {
            DataContext = saveData;
        }

        public string AutoSavePath => Path.Combine(MainWindow.AppDataPath, "hitsoundcopierproject.json");

        public string DefaultSaveFolder => Path.Combine(MainWindow.AppDataPath, "Hitsound Copier Projects");
    }
}
