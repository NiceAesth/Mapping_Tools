using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Mapping_Tools.Classes.MathUtil;

namespace Mapping_Tools.Components.Domain {
    public class MetadataManagerColourToBrushConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value is not Colour colour) {
                return new SolidColorBrush(Colors.Transparent);
            }

            return new SolidColorBrush(Color.FromArgb(colour.A, colour.R, colour.G, colour.B));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            throw new NotSupportedException();
        }
    }
}
