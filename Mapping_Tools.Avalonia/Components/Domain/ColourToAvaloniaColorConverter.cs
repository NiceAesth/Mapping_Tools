using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Mapping_Tools.Classes.MathUtil;

namespace Mapping_Tools.Components.Domain {
    public class ColourToAvaloniaColorConverter : IValueConverter {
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
}
