using System;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Mapping_Tools.Classes.BeatmapHelper;
using Mapping_Tools.Classes.BeatmapHelper.BeatDivisors;
using Mapping_Tools.Classes.BeatmapHelper.Enums;
using Mapping_Tools.Classes.SystemTools;

namespace Mapping_Tools.Components.Domain {
    public class HitsoundDoubleToStringConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value is double d) {
                return d.ToString(CultureInfo.InvariantCulture);
            }
            return parameter != null ? parameter.ToString() : "";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value == null) {
                if (parameter != null) {
                    return double.Parse(parameter.ToString(), CultureInfo.InvariantCulture);
                }
                return new BindingNotification(new InvalidCastException("Cannot convert back null."), BindingErrorType.Error);
            }

            if (parameter == null) {
                if (TypeConverters.TryParseDouble(value.ToString(), out double result1)) {
                    return result1;
                }

                return new BindingNotification(new FormatException("Double format error."), BindingErrorType.Error);
            }

            TypeConverters.TryParseDouble(value.ToString(), out double result2, double.Parse(parameter.ToString(), CultureInfo.InvariantCulture));
            return result2;
        }
    }

    public class HitsoundIntToStringConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value is int i) {
                return i.ToString(CultureInfo.InvariantCulture);
            }
            return parameter != null ? parameter.ToString() : "";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value == null) {
                if (parameter != null) {
                    return int.Parse(parameter.ToString(), CultureInfo.InvariantCulture);
                }
                return new BindingNotification(new InvalidCastException("Cannot convert back null."), BindingErrorType.Error);
            }

            if (parameter == null) {
                if (TypeConverters.TryParseInt(value.ToString(), out int result1)) {
                    return result1;
                }

                return new BindingNotification(new FormatException("Int format error."), BindingErrorType.Error);
            }

            TypeConverters.TryParseInt(value.ToString(), out int result2, int.Parse(parameter.ToString(), CultureInfo.InvariantCulture));
            return result2;
        }
    }

    public class HitsoundMapPathStringToCountStringConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            int c = 0;
            if (!string.IsNullOrEmpty(value as string)) {
                c = ((string) value).Split('|').Length;
            }
            return c == 1 ? $"({c}) map total" : $"({c}) maps total";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            return string.Empty;
        }
    }

    public class HitsoundBeatDivisorArrayToStringConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value is not IBeatDivisor[] beatDivisors) return string.Empty;

            var builder = new StringBuilder();
            bool first = true;
            foreach (var beatDivisor in beatDivisors) {
                if (!first) {
                    builder.Append(", ");
                }

                switch (beatDivisor) {
                    case RationalBeatDivisor rbd:
                        builder.Append($"{rbd.Numerator.ToInvariant()}/{rbd.Denominator.ToInvariant()}");
                        break;
                    case IrrationalBeatDivisor ibd:
                        builder.Append(ibd.GetValue().ToInvariant());
                        break;
                }

                first = false;
            }

            return builder.ToString();
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value is not string str) return Array.Empty<IBeatDivisor>();

            var vals = str.Split(',');
            var beatDivisors = new IBeatDivisor[vals.Length];

            for (int i = 0; i < vals.Length; i++) {
                var val = vals[i];

                if (Regex.IsMatch(val, "^[\\s]*[1-9][0-9]*[\\s]*/[\\s]*[1-9][0-9]*[\\s]*$")) {
                    var ndSplit = val.Split('/');
                    beatDivisors[i] = new RationalBeatDivisor(int.Parse(ndSplit[0], CultureInfo.InvariantCulture),
                                                            int.Parse(ndSplit[1], CultureInfo.InvariantCulture));
                } else {
                    var valid = TypeConverters.TryParseDouble(val, out double doubleValue);
                    if (valid) {
                        if (doubleValue <= 0)
                            return new BindingNotification(new FormatException("Beat divisor must be greater than zero."), BindingErrorType.Error);

                        beatDivisors[i] = new IrrationalBeatDivisor(doubleValue);
                    } else {
                        return new BindingNotification(new FormatException("Double format error."), BindingErrorType.Error);
                    }
                }
            }

            return beatDivisors;
        }
    }

    public class HitsoundSampleSetToStringConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            return value is SampleSet sampleSet ? sampleSet.ToString() : "";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value == null) return BindingOperations.DoNothing;
            return Enum.TryParse(typeof(SampleSet), value.ToString(), out var result) ? result : BindingOperations.DoNothing;
        }
    }

    public class HitsoundHitsoundToStringConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            return value is Hitsound hitsound ? hitsound.ToString() : "";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value == null) return BindingOperations.DoNothing;
            return Enum.TryParse(typeof(Hitsound), value.ToString(), out var result) ? result : BindingOperations.DoNothing;
        }
    }

    public class HitsoundVolumeToPercentageConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            return value is double d ? (d * 100).ToString(CultureInfo.InvariantCulture) : "";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            var defaultValue = parameter != null ? double.Parse(parameter.ToString(), CultureInfo.InvariantCulture) : -1;
            TypeConverters.TryParseDouble(value?.ToString() ?? "", out double result, defaultValue);
            return result / 100;
        }
    }
}
