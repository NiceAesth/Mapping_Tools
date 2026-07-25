using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Mapping_Tools.Classes.BeatmapHelper;
using Mapping_Tools.Classes.BeatmapHelper.BeatDivisors;
using Mapping_Tools.Classes.SystemTools;
using Newtonsoft.Json;

namespace Mapping_Tools.Viewmodels {
    public class TimingHelperVm : BindableBase {
        private bool objects;
        private bool bookmarks;
        private bool greenlines;
        private bool redlines;
        private bool omitBarline;
        private double leniency;
        private double beatsBetween;
        private IBeatDivisor[] beatDivisors;

        [JsonIgnore]
        public string[] Paths;

        [JsonIgnore]
        public bool Quick;

        public bool Objects {
            get => objects;
            set => Set(ref objects, value);
        }

        public bool Bookmarks {
            get => bookmarks;
            set => Set(ref bookmarks, value);
        }

        public bool Greenlines {
            get => greenlines;
            set => Set(ref greenlines, value);
        }

        public bool Redlines {
            get => redlines;
            set => Set(ref redlines, value);
        }

        public bool OmitBarline {
            get => omitBarline;
            set => Set(ref omitBarline, value);
        }

        public double Leniency {
            get => leniency;
            set {
                if (Set(ref leniency, value)) {
                    RaisePropertyChanged(nameof(LeniencyString));
                }
            }
        }

        public double BeatsBetween {
            get => beatsBetween;
            set {
                if (Set(ref beatsBetween, value)) {
                    RaisePropertyChanged(nameof(BeatsBetweenString));
                }
            }
        }

        public IBeatDivisor[] BeatDivisors {
            get => beatDivisors;
            set {
                if (Set(ref beatDivisors, value)) {
                    RaisePropertyChanged(nameof(BeatDivisorsString));
                }
            }
        }

        [JsonIgnore]
        public string LeniencyString {
            get => leniency.ToInvariant();
            set {
                if (TypeConverters.TryParseDouble(value, out double result) && result >= 0) {
                    Leniency = result;
                }
            }
        }

        [JsonIgnore]
        public string BeatsBetweenString {
            get => beatsBetween.ToInvariant();
            set {
                TypeConverters.TryParseDouble(value, out double result, -1);
                BeatsBetween = result;
            }
        }

        [JsonIgnore]
        public string BeatDivisorsString {
            get => FormatBeatDivisors(beatDivisors);
            set {
                var parsed = ParseBeatDivisors(value);
                if (parsed != null) {
                    BeatDivisors = parsed;
                }
            }
        }

        internal static string FormatBeatDivisors(IBeatDivisor[] divisors) {
            if (divisors == null) return string.Empty;

            var builder = new StringBuilder();
            bool first = true;
            foreach (var beatDivisor in divisors) {
                if (!first) {
                    builder.Append(", ");
                }

                switch (beatDivisor) {
                    case RationalBeatDivisor rbd:
                        builder.Append($"{rbd.Numerator.ToInvariant()}/{rbd.Denominator.ToInvariant()}");
                        break;
                    default:
                        builder.Append(beatDivisor.GetValue().ToInvariant());
                        break;
                }

                first = false;
            }

            return builder.ToString();
        }

        internal static IBeatDivisor[] ParseBeatDivisors(string str) {
            if (string.IsNullOrWhiteSpace(str)) return null;

            var vals = str.Split(',');
            var divisors = new IBeatDivisor[vals.Length];

            for (int i = 0; i < vals.Length; i++) {
                var val = vals[i];

                if (Regex.IsMatch(val, "^[\\s]*[1-9][0-9]*[\\s]*/[\\s]*[1-9][0-9]*[\\s]*$")) {
                    var ndSplit = val.Split('/');
                    divisors[i] = new RationalBeatDivisor(int.Parse(ndSplit[0], CultureInfo.InvariantCulture),
                        int.Parse(ndSplit[1], CultureInfo.InvariantCulture));
                } else if (TypeConverters.TryParseDouble(val, out double doubleValue) && doubleValue > 0) {
                    divisors[i] = new IrrationalBeatDivisor(doubleValue);
                } else {
                    return null;
                }
            }

            return divisors;
        }

        public TimingHelperVm() {
            Objects = true;
            Bookmarks = true;
            Greenlines = true;
            Redlines = true;
            OmitBarline = false;
            Leniency = 3;
            BeatsBetween = -1;
            BeatDivisors = RationalBeatDivisor.GetDefaultBeatDivisors();
        }
    }
}
