using System;
using System.Text;
using Mapping_Tools.Classes.BeatmapHelper;
using Mapping_Tools.Classes.SystemTools;
using Mapping_Tools.Components.Domain;
using Newtonsoft.Json;

namespace Mapping_Tools.Viewmodels {
    public class PropertyTransformerVm : BindableBase {
        private double timingpointOffsetMultiplier;
        public double TimingpointOffsetMultiplier {
            get => timingpointOffsetMultiplier;
            set {
                bool changed = Set(ref timingpointOffsetMultiplier, value);
                if (changed) RaisePropertyChanged(nameof(TimingpointOffsetMultiplierString));
                if (changed && SyncTimeFields) SetAllTimeMultipliers(value);
            }
        }

        private double timingpointOffsetOffset;
        public double TimingpointOffsetOffset {
            get => timingpointOffsetOffset;
            set {
                bool changed = Set(ref timingpointOffsetOffset, value);
                if (changed) RaisePropertyChanged(nameof(TimingpointOffsetOffsetString));
                if (changed && SyncTimeFields) SetAllTimeOffsets(value);
            }
        }

        private double timingpointBpmMultiplier;
        public double TimingpointBpmMultiplier {
            get => timingpointBpmMultiplier;
            set {
                if (Set(ref timingpointBpmMultiplier, value)) RaisePropertyChanged(nameof(TimingpointBpmMultiplierString));
            }
        }

        private double timingpointBpmOffset;
        public double TimingpointBpmOffset {
            get => timingpointBpmOffset;
            set {
                if (Set(ref timingpointBpmOffset, value)) RaisePropertyChanged(nameof(TimingpointBpmOffsetString));
            }
        }

        private double timingpointSvMultiplier;
        public double TimingpointSvMultiplier {
            get => timingpointSvMultiplier;
            set {
                if (Set(ref timingpointSvMultiplier, value)) RaisePropertyChanged(nameof(TimingpointSvMultiplierString));
            }
        }

        private double timingpointSvOffset;
        public double TimingpointSvOffset {
            get => timingpointSvOffset;
            set {
                if (Set(ref timingpointSvOffset, value)) RaisePropertyChanged(nameof(TimingpointSvOffsetString));
            }
        }

        private double timingpointIndexMultiplier;
        public double TimingpointIndexMultiplier {
            get => timingpointIndexMultiplier;
            set {
                if (Set(ref timingpointIndexMultiplier, value)) RaisePropertyChanged(nameof(TimingpointIndexMultiplierString));
            }
        }

        private double timingpointIndexOffset;
        public double TimingpointIndexOffset {
            get => timingpointIndexOffset;
            set {
                if (Set(ref timingpointIndexOffset, value)) RaisePropertyChanged(nameof(TimingpointIndexOffsetString));
            }
        }

        private double timingpointVolumeMultiplier;
        public double TimingpointVolumeMultiplier {
            get => timingpointVolumeMultiplier;
            set {
                if (Set(ref timingpointVolumeMultiplier, value)) RaisePropertyChanged(nameof(TimingpointVolumeMultiplierString));
            }
        }

        private double timingpointVolumeOffset;
        public double TimingpointVolumeOffset {
            get => timingpointVolumeOffset;
            set {
                if (Set(ref timingpointVolumeOffset, value)) RaisePropertyChanged(nameof(TimingpointVolumeOffsetString));
            }
        }

        private double hitObjectTimeMultiplier;
        public double HitObjectTimeMultiplier {
            get => hitObjectTimeMultiplier;
            set {
                bool changed = Set(ref hitObjectTimeMultiplier, value);
                if (changed) RaisePropertyChanged(nameof(HitObjectTimeMultiplierString));
                if (changed && SyncTimeFields) SetAllTimeMultipliers(value);
            }
        }

        private double hitObjectTimeOffset;
        public double HitObjectTimeOffset {
            get => hitObjectTimeOffset;
            set {
                bool changed = Set(ref hitObjectTimeOffset, value);
                if (changed) RaisePropertyChanged(nameof(HitObjectTimeOffsetString));
                if (changed && SyncTimeFields) SetAllTimeOffsets(value);
            }
        }

        private double hitObjectVolumeMultiplier;
        public double HitObjectVolumeMultiplier {
            get => hitObjectVolumeMultiplier;
            set {
                if (Set(ref hitObjectVolumeMultiplier, value)) RaisePropertyChanged(nameof(HitObjectVolumeMultiplierString));
            }
        }

        private double hitObjectVolumeOffset;
        public double HitObjectVolumeOffset {
            get => hitObjectVolumeOffset;
            set {
                if (Set(ref hitObjectVolumeOffset, value)) RaisePropertyChanged(nameof(HitObjectVolumeOffsetString));
            }
        }

        private double bookmarkTimeMultiplier;
        public double BookmarkTimeMultiplier {
            get => bookmarkTimeMultiplier;
            set {
                bool changed = Set(ref bookmarkTimeMultiplier, value);
                if (changed) RaisePropertyChanged(nameof(BookmarkTimeMultiplierString));
                if (changed && SyncTimeFields) SetAllTimeMultipliers(value);
            }
        }

        private double bookmarkTimeOffset;
        public double BookmarkTimeOffset {
            get => bookmarkTimeOffset;
            set {
                bool changed = Set(ref bookmarkTimeOffset, value);
                if (changed) RaisePropertyChanged(nameof(BookmarkTimeOffsetString));
                if (changed && SyncTimeFields) SetAllTimeOffsets(value);
            }
        }

        private double sbEventTimeMultiplier;
        public double SbEventTimeMultiplier {
            get => sbEventTimeMultiplier;
            set {
                bool changed = Set(ref sbEventTimeMultiplier, value);
                if (changed) RaisePropertyChanged(nameof(SbEventTimeMultiplierString));
                if (changed && SyncTimeFields) SetAllTimeMultipliers(value);
            }
        }

        private double sbEventTimeOffset;
        public double SbEventTimeOffset {
            get => sbEventTimeOffset;
            set {
                bool changed = Set(ref sbEventTimeOffset, value);
                if (changed) RaisePropertyChanged(nameof(SbEventTimeOffsetString));
                if (changed && SyncTimeFields) SetAllTimeOffsets(value);
            }
        }

        private double sbSampleTimeMultiplier;
        public double SbSampleTimeMultiplier {
            get => sbSampleTimeMultiplier;
            set {
                bool changed = Set(ref sbSampleTimeMultiplier, value);
                if (changed) RaisePropertyChanged(nameof(SbSampleTimeMultiplierString));
                if (changed && SyncTimeFields) SetAllTimeMultipliers(value);
            }
        }

        private double sbSampleTimeOffset;
        public double SbSampleTimeOffset {
            get => sbSampleTimeOffset;
            set {
                bool changed = Set(ref sbSampleTimeOffset, value);
                if (changed) RaisePropertyChanged(nameof(SbSampleTimeOffsetString));
                if (changed && SyncTimeFields) SetAllTimeOffsets(value);
            }
        }

        private double sbSampleVolumeMultiplier;
        public double SbSampleVolumeMultiplier {
            get => sbSampleVolumeMultiplier;
            set {
                if (Set(ref sbSampleVolumeMultiplier, value)) RaisePropertyChanged(nameof(SbSampleVolumeMultiplierString));
            }
        }

        private double sbSampleVolumeOffset;
        public double SbSampleVolumeOffset {
            get => sbSampleVolumeOffset;
            set {
                if (Set(ref sbSampleVolumeOffset, value)) RaisePropertyChanged(nameof(SbSampleVolumeOffsetString));
            }
        }

        private double breakTimeMultiplier;
        public double BreakTimeMultiplier {
            get => breakTimeMultiplier;
            set {
                bool changed = Set(ref breakTimeMultiplier, value);
                if (changed) RaisePropertyChanged(nameof(BreakTimeMultiplierString));
                if (changed && SyncTimeFields) SetAllTimeMultipliers(value);
            }
        }

        private double breakTimeOffset;
        public double BreakTimeOffset {
            get => breakTimeOffset;
            set {
                bool changed = Set(ref breakTimeOffset, value);
                if (changed) RaisePropertyChanged(nameof(BreakTimeOffsetString));
                if (changed && SyncTimeFields) SetAllTimeOffsets(value);
            }
        }

        private double videoTimeMultiplier;
        public double VideoTimeMultiplier {
            get => videoTimeMultiplier;
            set {
                bool changed = Set(ref videoTimeMultiplier, value);
                if (changed) RaisePropertyChanged(nameof(VideoTimeMultiplierString));
                if (changed && SyncTimeFields) SetAllTimeMultipliers(value);
            }
        }

        private double videoTimeOffset;
        public double VideoTimeOffset {
            get => videoTimeOffset;
            set {
                bool changed = Set(ref videoTimeOffset, value);
                if (changed) RaisePropertyChanged(nameof(VideoTimeOffsetString));
                if (changed && SyncTimeFields) SetAllTimeOffsets(value);
            }
        }

        private double previewTimeMultiplier;
        public double PreviewTimeMultiplier {
            get => previewTimeMultiplier;
            set {
                bool changed = Set(ref previewTimeMultiplier, value);
                if (changed) RaisePropertyChanged(nameof(PreviewTimeMultiplierString));
                if (changed && SyncTimeFields) SetAllTimeMultipliers(value);
            }
        }

        private double previewTimeOffset;
        public double PreviewTimeOffset {
            get => previewTimeOffset;
            set {
                bool changed = Set(ref previewTimeOffset, value);
                if (changed) RaisePropertyChanged(nameof(PreviewTimeOffsetString));
                if (changed && SyncTimeFields) SetAllTimeOffsets(value);
            }
        }

        private bool clipProperties;
        public bool ClipProperties {
            get => clipProperties;
            set => Set(ref clipProperties, value);
        }

        private bool enableFilters;
        public bool EnableFilters {
            get => enableFilters;
            set => Set(ref enableFilters, value);
        }

        private double[] matchFilter;
        public double[] MatchFilter {
            get => matchFilter;
            set {
                if (Set(ref matchFilter, value)) RaisePropertyChanged(nameof(MatchFilterString));
            }
        }

        private double[] unmatchFilter;
        public double[] UnmatchFilter {
            get => unmatchFilter;
            set {
                if (Set(ref unmatchFilter, value)) RaisePropertyChanged(nameof(UnmatchFilterString));
            }
        }

        private double minTimeFilter;
        public double MinTimeFilter {
            get => minTimeFilter;
            set {
                if (Set(ref minTimeFilter, value)) RaisePropertyChanged(nameof(MinTimeFilterString));
            }
        }

        private double maxTimeFilter;
        public double MaxTimeFilter {
            get => maxTimeFilter;
            set {
                if (Set(ref maxTimeFilter, value)) RaisePropertyChanged(nameof(MaxTimeFilterString));
            }
        }

        private bool syncTimeFields;
        public bool SyncTimeFields {
            get => syncTimeFields;
            set => Set(ref syncTimeFields, value);
        }

        [JsonIgnore]
        public string TimingpointOffsetMultiplierString {
            get => timingpointOffsetMultiplier.ToInvariant();
            set => TimingpointOffsetMultiplier = ParseValue(value, 1);
        }

        [JsonIgnore]
        public string TimingpointOffsetOffsetString {
            get => timingpointOffsetOffset.ToInvariant();
            set => TimingpointOffsetOffset = ParseValue(value, 0);
        }

        [JsonIgnore]
        public string TimingpointBpmMultiplierString {
            get => timingpointBpmMultiplier.ToInvariant();
            set => TimingpointBpmMultiplier = ParseValue(value, 1);
        }

        [JsonIgnore]
        public string TimingpointBpmOffsetString {
            get => timingpointBpmOffset.ToInvariant();
            set => TimingpointBpmOffset = ParseValue(value, 0);
        }

        [JsonIgnore]
        public string TimingpointSvMultiplierString {
            get => timingpointSvMultiplier.ToInvariant();
            set => TimingpointSvMultiplier = ParseValue(value, 1);
        }

        [JsonIgnore]
        public string TimingpointSvOffsetString {
            get => timingpointSvOffset.ToInvariant();
            set => TimingpointSvOffset = ParseValue(value, 0);
        }

        [JsonIgnore]
        public string TimingpointIndexMultiplierString {
            get => timingpointIndexMultiplier.ToInvariant();
            set => TimingpointIndexMultiplier = ParseValue(value, 1);
        }

        [JsonIgnore]
        public string TimingpointIndexOffsetString {
            get => timingpointIndexOffset.ToInvariant();
            set => TimingpointIndexOffset = ParseValue(value, 0);
        }

        [JsonIgnore]
        public string TimingpointVolumeMultiplierString {
            get => timingpointVolumeMultiplier.ToInvariant();
            set => TimingpointVolumeMultiplier = ParseValue(value, 1);
        }

        [JsonIgnore]
        public string TimingpointVolumeOffsetString {
            get => timingpointVolumeOffset.ToInvariant();
            set => TimingpointVolumeOffset = ParseValue(value, 0);
        }

        [JsonIgnore]
        public string HitObjectTimeMultiplierString {
            get => hitObjectTimeMultiplier.ToInvariant();
            set => HitObjectTimeMultiplier = ParseValue(value, 1);
        }

        [JsonIgnore]
        public string HitObjectTimeOffsetString {
            get => hitObjectTimeOffset.ToInvariant();
            set => HitObjectTimeOffset = ParseValue(value, 0);
        }

        [JsonIgnore]
        public string HitObjectVolumeMultiplierString {
            get => hitObjectVolumeMultiplier.ToInvariant();
            set => HitObjectVolumeMultiplier = ParseValue(value, 1);
        }

        [JsonIgnore]
        public string HitObjectVolumeOffsetString {
            get => hitObjectVolumeOffset.ToInvariant();
            set => HitObjectVolumeOffset = ParseValue(value, 0);
        }

        [JsonIgnore]
        public string BookmarkTimeMultiplierString {
            get => bookmarkTimeMultiplier.ToInvariant();
            set => BookmarkTimeMultiplier = ParseValue(value, 1);
        }

        [JsonIgnore]
        public string BookmarkTimeOffsetString {
            get => bookmarkTimeOffset.ToInvariant();
            set => BookmarkTimeOffset = ParseValue(value, 0);
        }

        [JsonIgnore]
        public string SbEventTimeMultiplierString {
            get => sbEventTimeMultiplier.ToInvariant();
            set => SbEventTimeMultiplier = ParseValue(value, 1);
        }

        [JsonIgnore]
        public string SbEventTimeOffsetString {
            get => sbEventTimeOffset.ToInvariant();
            set => SbEventTimeOffset = ParseValue(value, 0);
        }

        [JsonIgnore]
        public string SbSampleTimeMultiplierString {
            get => sbSampleTimeMultiplier.ToInvariant();
            set => SbSampleTimeMultiplier = ParseValue(value, 1);
        }

        [JsonIgnore]
        public string SbSampleTimeOffsetString {
            get => sbSampleTimeOffset.ToInvariant();
            set => SbSampleTimeOffset = ParseValue(value, 0);
        }

        [JsonIgnore]
        public string SbSampleVolumeMultiplierString {
            get => sbSampleVolumeMultiplier.ToInvariant();
            set => SbSampleVolumeMultiplier = ParseValue(value, 1);
        }

        [JsonIgnore]
        public string SbSampleVolumeOffsetString {
            get => sbSampleVolumeOffset.ToInvariant();
            set => SbSampleVolumeOffset = ParseValue(value, 0);
        }

        [JsonIgnore]
        public string BreakTimeMultiplierString {
            get => breakTimeMultiplier.ToInvariant();
            set => BreakTimeMultiplier = ParseValue(value, 1);
        }

        [JsonIgnore]
        public string BreakTimeOffsetString {
            get => breakTimeOffset.ToInvariant();
            set => BreakTimeOffset = ParseValue(value, 0);
        }

        [JsonIgnore]
        public string VideoTimeMultiplierString {
            get => videoTimeMultiplier.ToInvariant();
            set => VideoTimeMultiplier = ParseValue(value, 1);
        }

        [JsonIgnore]
        public string VideoTimeOffsetString {
            get => videoTimeOffset.ToInvariant();
            set => VideoTimeOffset = ParseValue(value, 0);
        }

        [JsonIgnore]
        public string PreviewTimeMultiplierString {
            get => previewTimeMultiplier.ToInvariant();
            set => PreviewTimeMultiplier = ParseValue(value, 1);
        }

        [JsonIgnore]
        public string PreviewTimeOffsetString {
            get => previewTimeOffset.ToInvariant();
            set => PreviewTimeOffset = ParseValue(value, 0);
        }

        [JsonIgnore]
        public string MatchFilterString {
            get => FormatDoubleArray(matchFilter);
            set {
                var parsed = ParseDoubleArray(value);
                if (parsed != null) {
                    MatchFilter = parsed;
                }
            }
        }

        [JsonIgnore]
        public string UnmatchFilterString {
            get => FormatDoubleArray(unmatchFilter);
            set {
                var parsed = ParseDoubleArray(value);
                if (parsed != null) {
                    UnmatchFilter = parsed;
                }
            }
        }

        [JsonIgnore]
        public string MinTimeFilterString {
            get => minTimeFilter.ToInvariant();
            set => MinTimeFilter = ParseTime(value);
        }

        [JsonIgnore]
        public string MaxTimeFilterString {
            get => maxTimeFilter.ToInvariant();
            set => MaxTimeFilter = ParseTime(value);
        }

        [JsonIgnore]
        public CommandImplementation ResetCommand { get; set; }

        [JsonIgnore]
        public string[] ExportPaths { get; set; }

        private static double ParseValue(string str, double defaultValue) {
            TypeConverters.TryParseDouble(str, out double result, defaultValue);
            return result;
        }

        private static double ParseTime(string str) {
            try {
                return TypeConverters.ParseOsuTimestamp(str).TotalMilliseconds;
            } catch (Exception) {
                TypeConverters.TryParseDouble(str, out double result, -1);
                return result;
            }
        }

        private static string FormatDoubleArray(double[] values) {
            if (values == null) return string.Empty;

            var builder = new StringBuilder();
            bool first = true;
            foreach (var d in values) {
                if (!first) {
                    builder.Append(", ");
                }

                builder.Append(d.ToInvariant());

                first = false;
            }

            return builder.ToString();
        }

        private static double[] ParseDoubleArray(string str) {
            if (string.IsNullOrWhiteSpace(str)) return Array.Empty<double>();

            var vals = str.Split(',');
            var values = new double[vals.Length];

            for (int i = 0; i < vals.Length; i++) {
                if (TypeConverters.TryParseDouble(vals[i], out double doubleValue)) {
                    values[i] = doubleValue;
                } else {
                    return null;
                }
            }

            return values;
        }

        public PropertyTransformerVm() {
            ResetMultipliersAndOffsets();

            SyncTimeFields = false;
            ClipProperties = false;
            EnableFilters = false;
            MatchFilter = Array.Empty<double>();
            UnmatchFilter = Array.Empty<double>();
            MinTimeFilter = -1;
            MaxTimeFilter = -1;

            ResetCommand = new CommandImplementation(_ => ResetMultipliersAndOffsets());
        }

        private void ResetMultipliersAndOffsets() {
            TimingpointOffsetMultiplier = 1;
            TimingpointOffsetOffset = 0;
            TimingpointBpmMultiplier = 1;
            TimingpointBpmOffset = 0;
            TimingpointSvMultiplier = 1;
            TimingpointSvOffset = 0;
            TimingpointIndexMultiplier = 1;
            TimingpointIndexOffset = 0;
            TimingpointVolumeMultiplier = 1;
            TimingpointVolumeOffset = 0;
            HitObjectTimeMultiplier = 1;
            HitObjectTimeOffset = 0;
            BookmarkTimeMultiplier = 1;
            BookmarkTimeOffset = 0;
            SbEventTimeMultiplier = 1;
            SbEventTimeOffset = 0;
            SbSampleTimeMultiplier = 1;
            SbSampleTimeOffset = 0;
            BreakTimeMultiplier = 1;
            BreakTimeOffset = 0;
            VideoTimeMultiplier = 1;
            VideoTimeOffset = 0;
            PreviewTimeMultiplier = 1;
            PreviewTimeOffset = 0;
            SbSampleVolumeMultiplier = 1;
            SbSampleVolumeOffset = 0;
            HitObjectVolumeMultiplier = 1;
            HitObjectVolumeOffset = 0;
        }

        private void SetAllTimeMultipliers(double value) {
            TimingpointOffsetMultiplier = value;
            HitObjectTimeMultiplier = value;
            BookmarkTimeMultiplier = value;
            SbEventTimeMultiplier = value;
            SbSampleTimeMultiplier = value;
            BreakTimeMultiplier = value;
            VideoTimeMultiplier = value;
            PreviewTimeMultiplier = value;
        }

        private void SetAllTimeOffsets(double value) {
            TimingpointOffsetOffset = value;
            HitObjectTimeOffset = value;
            BookmarkTimeOffset = value;
            SbEventTimeOffset = value;
            SbSampleTimeOffset = value;
            BreakTimeOffset = value;
            VideoTimeOffset = value;
            PreviewTimeOffset = value;
        }
    }
}
