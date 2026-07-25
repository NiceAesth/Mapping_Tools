using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace Mapping_Tools.Components.Domain {
    public class RhythmGuideStringArrayToStringConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            return value is string[] paths ? string.Join("|", paths) : "";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value is not string str || string.IsNullOrEmpty(str)) {
                return Array.Empty<string>();
            }
            return str.Split('|');
        }
    }

    public class RhythmGuideMapPathStringToCountStringConverter : IValueConverter {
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
}
