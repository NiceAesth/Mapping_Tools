using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Mapping_Tools.Classes.BeatmapHelper;
using Mapping_Tools.Classes.SystemTools;

namespace Mapping_Tools.Components.Domain {
    public class SliderToolsDoubleToStringConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value is double d) {
                if (d == 727) {
                    return "727 WYSI";
                }
                return d.ToString(CultureInfo.InvariantCulture);
            }
            return parameter != null ? parameter.ToString() : "";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            var str = value?.ToString();

            if (string.IsNullOrEmpty(str)) {
                if (parameter != null) {
                    return double.Parse(parameter.ToString(), CultureInfo.InvariantCulture);
                }
                return new BindingNotification(new InvalidCastException("Cannot convert back null."), BindingErrorType.Error);
            }

            if (str == "727 WYSI") {
                return 727d;
            }

            if (parameter == null) {
                if (TypeConverters.TryParseDouble(str, out double result1)) {
                    return result1;
                }

                return new BindingNotification(new FormatException("Double format error."), BindingErrorType.Error);
            }

            TypeConverters.TryParseDouble(str, out double result2, double.Parse(parameter.ToString(), CultureInfo.InvariantCulture));
            return result2;
        }
    }

    public class SliderToolsIntToStringConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value is int i) {
                if (i == 727) {
                    return "727 WYSI";
                }
                return i.ToString(CultureInfo.InvariantCulture);
            }
            return parameter != null ? parameter.ToString() : "";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            var str = value?.ToString();

            if (string.IsNullOrEmpty(str)) {
                if (parameter != null) {
                    return int.Parse(parameter.ToString(), CultureInfo.InvariantCulture);
                }
                return new BindingNotification(new InvalidCastException("Cannot convert back null."), BindingErrorType.Error);
            }

            if (str == "727 WYSI") {
                return 727;
            }

            if (parameter == null) {
                if (TypeConverters.TryParseInt(str, out int result1)) {
                    return result1;
                }

                return new BindingNotification(new FormatException("Int format error."), BindingErrorType.Error);
            }

            TypeConverters.TryParseInt(str, out int result2, int.Parse(parameter.ToString(), CultureInfo.InvariantCulture));
            return result2;
        }
    }

    public class SliderToolsTimeToStringConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value is not double timeValue) {
                return "";
            }

            var timeSpan = TimeSpan.FromMilliseconds(timeValue);

            try {
                return parameter != null
                    ? timeValue.ToInvariant()
                    : $"{(timeSpan.Days > 0 ? $"{timeSpan.Days:####}:" : string.Empty)}" +
                      $"{(timeSpan.Hours > 0 ? $"{timeSpan.Hours:00}:" : string.Empty)}" +
                      $"{timeSpan.Minutes:00}:{timeSpan.Seconds:00}:{timeSpan.Milliseconds:000}";
            } catch (OverflowException) {
                return timeValue.ToInvariant();
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            var str = value?.ToString();

            if (string.IsNullOrEmpty(str)) {
                if (parameter != null) {
                    return double.Parse(parameter.ToString(), CultureInfo.InvariantCulture);
                }
                return new BindingNotification(new InvalidCastException("Cannot convert back null."), BindingErrorType.Error);
            }

            try {
                return TypeConverters.ParseOsuTimestamp(str).TotalMilliseconds;
            } catch (Exception) {
                // Not a timestamp
            }

            if (parameter != null) {
                return TypeConverters.TryParseDouble(str, out double result2)
                    ? result2
                    : double.Parse(parameter.ToString(), CultureInfo.InvariantCulture);
            }

            if (TypeConverters.TryParseDouble(str, out double result3)) {
                return result3;
            }

            return new BindingNotification(new FormatException("Time format error."), BindingErrorType.Error);
        }
    }

    public class SliderToolsEnumEqualsConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value == null || parameter == null) return false;
            return Equals(value.ToString(), parameter.ToString());
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            return BindingOperations.DoNothing;
        }
    }

    public class SliderToolsBooleanAndConverter : IMultiValueConverter {
        public object Convert(IList<object> values, Type targetType, object parameter, CultureInfo culture) {
            return values != null && values.All(o => o is true);
        }
    }

    public class SliderToolsBooleanOrConverter : IMultiValueConverter {
        public object Convert(IList<object> values, Type targetType, object parameter, CultureInfo culture) {
            return values != null && values.Any(o => o is true);
        }
    }

    public class SliderToolsCountToStringConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            var count = value is int i ? i : 0;
            return $"Loaded {count} slider(s)";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            return BindingOperations.DoNothing;
        }
    }
}
