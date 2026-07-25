using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using Mapping_Tools.Classes;
using Mapping_Tools.Classes.MathUtil;

namespace Mapping_Tools.Components.Domain {
    internal class ColourToColorConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            return value is Colour colour ? colour.ToMediaColor() : Colors.Transparent;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            return value is Color color ? color.ToColour() : default;
        }
    }
}
