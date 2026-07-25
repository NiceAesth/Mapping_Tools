using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using Mapping_Tools.Classes;
using Mapping_Tools.Classes.MathUtil;

namespace Mapping_Tools.Components.Domain {
    public class ColourToMediaColorConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value is Colour colour) {
                return colour.ToMediaColor();
            }
            return Binding.DoNothing;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            if (value is Color color) {
                return color.ToColour();
            }
            return Binding.DoNothing;
        }
    }
}
