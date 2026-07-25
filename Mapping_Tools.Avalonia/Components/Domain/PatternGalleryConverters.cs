using System;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Mapping_Tools.Classes.BeatmapHelper;
using Mapping_Tools.Classes.BeatmapHelper.BeatDivisors;
using Mapping_Tools.Classes.SystemTools;

namespace Mapping_Tools.Components.Domain {
    public class PatternGalleryDoubleToStringConverter : IValueConverter {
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

    public class PatternGalleryTimeToStringConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value is not double timeValue) {
                return "";
            }

            var timeSpan = TimeSpan.FromMilliseconds(timeValue);

            try {
                return parameter != null
                    ? value.ToInvariant()
                    : $"{(timeSpan.Days > 0 ? $"{timeSpan.Days:####}:" : string.Empty)}" +
                      $"{(timeSpan.Hours > 0 ? $"{timeSpan.Hours:00}:" : string.Empty)}" +
                      $"{timeSpan.Minutes:00}:{timeSpan.Seconds:00}:{timeSpan.Milliseconds:000}";
            } catch (OverflowException) {
                return value.ToInvariant();
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value is not string str) {
                return BindingOperations.DoNothing;
            }

            try {
                return TypeConverters.ParseOsuTimestamp(str).TotalMilliseconds;
            }
            catch (Exception e) {
                Console.WriteLine(e);
            }

            if (parameter is string s) {
                return TypeConverters.TryParseDouble(str, out double result2) ? result2 : double.Parse(s, CultureInfo.InvariantCulture);
            }
            if (TypeConverters.TryParseDouble(str, out double result3)) {
                return result3;
            }

            return BindingOperations.DoNothing;
        }
    }

    public class PatternGalleryBeatDivisorArrayToStringConverter : IValueConverter {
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
}
