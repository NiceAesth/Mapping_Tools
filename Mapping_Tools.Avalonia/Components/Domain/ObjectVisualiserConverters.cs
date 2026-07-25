using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Mapping_Tools.Classes.BeatmapHelper;

namespace Mapping_Tools.Components.Domain {
    public class ObjectVisualiserCircleSizeToThicknessConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            return value is double d ? Beatmap.GetHitObjectRadius(d) * 2 : 50d;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            throw new NotSupportedException("ObjectVisualiserCircleSizeToThicknessConverter is a OneWay converter.");
        }
    }
}
