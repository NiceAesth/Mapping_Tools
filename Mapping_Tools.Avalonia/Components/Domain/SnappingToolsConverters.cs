using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Mapping_Tools.Classes.MathUtil;
using Mapping_Tools.Classes.SystemTools;

namespace Mapping_Tools.Components.Domain {
    public class SnappingToolsDoubleToStringConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value is double d) {
                return d.ToString(CultureInfo.InvariantCulture);
            }
            return "";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value == null) {
                return new BindingNotification(new InvalidCastException("Cannot convert back null."), BindingErrorType.Error);
            }

            if (TypeConverters.TryParseDouble(value.ToString(), out var result)) {
                return result;
            }

            return new BindingNotification(new FormatException("Double format error."), BindingErrorType.Error);
        }
    }

    public class SnappingToolsIntToStringConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value is int i) {
                return i.ToString(CultureInfo.InvariantCulture);
            }
            return "";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value == null) {
                return new BindingNotification(new InvalidCastException("Cannot convert back null."), BindingErrorType.Error);
            }

            if (int.TryParse(value.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result)) {
                return result;
            }

            return new BindingNotification(new FormatException("Integer format error."), BindingErrorType.Error);
        }
    }

    public class SnappingToolsEnumToBoolConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value == null || parameter == null) {
                return false;
            }
            return value.Equals(parameter);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value is true && parameter != null) {
                return parameter;
            }
            return BindingOperations.DoNothing;
        }
    }

    public class SnappingToolsColourToColorConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value is Colour colour) {
                return Color.FromArgb(colour.A, colour.R, colour.G, colour.B);
            }
            return Colors.White;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value is Color color) {
                return Colour.FromArgb(color.A, color.R, color.G, color.B);
            }
            return default(Colour);
        }
    }

    public class SnappingToolsColourToHexConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value is Colour colour) {
                return $"#{colour.R:X2}{colour.G:X2}{colour.B:X2}";
            }
            return "#FFFFFF";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            try {
                var text = value?.ToString();
                if (string.IsNullOrWhiteSpace(text)) {
                    return BindingOperations.DoNothing;
                }

                if (!text.StartsWith("#", StringComparison.Ordinal)) {
                    text = "#" + text;
                }

                return Colour.Parse(text);
            } catch (Exception) {
                return BindingOperations.DoNothing;
            }
        }
    }
}
