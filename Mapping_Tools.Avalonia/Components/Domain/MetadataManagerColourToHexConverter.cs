using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Mapping_Tools.Classes.MathUtil;

namespace Mapping_Tools.Components.Domain {
    public class MetadataManagerColourToHexConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value is not Colour colour) {
                return string.Empty;
            }

            return $"#{colour.R:X2}{colour.G:X2}{colour.B:X2}";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value is not string str) {
                return BindingOperations.DoNothing;
            }

            str = str.Trim();
            if (str.Length > 0 && str[0] != '#') {
                str = "#" + str;
            }

            try {
                return Colour.Parse(str);
            } catch (Exception e) {
                Console.WriteLine(e);
            }

            return BindingOperations.DoNothing;
        }
    }
}
