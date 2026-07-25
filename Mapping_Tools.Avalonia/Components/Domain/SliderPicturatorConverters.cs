using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Mapping_Tools.Classes.MathUtil;

namespace Mapping_Tools.Components.Domain {
    public class SliderPicturatorColourToBrushConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value is not Colour colour) {
                return new SolidColorBrush(Colors.Transparent);
            }

            return new SolidColorBrush(Color.FromRgb(colour.R, colour.G, colour.B));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            throw new NotSupportedException();
        }
    }

    public class SliderPicturatorColourToHexConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value is not Colour colour) {
                return string.Empty;
            }

            return $"#{colour.R:X2}{colour.G:X2}{colour.B:X2}";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            throw new NotSupportedException();
        }
    }
}
