using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Mapping_Tools.Classes.SystemTools;

namespace Mapping_Tools.Components.Domain {
    public class AutoFailDetectorDoubleToStringConverter : IValueConverter {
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
}
