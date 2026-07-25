using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Mapping_Tools.Classes.Tools.TumourGenerating.Enums;
using Material.Icons;

namespace Mapping_Tools.Components.Domain {
    public class TumourGeneratorTemplateToIconConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            return value switch {
                TumourTemplate.Triangle => MaterialIconKind.TriangleOutline,
                TumourTemplate.Square => MaterialIconKind.SquareOutline,
                TumourTemplate.Circle => MaterialIconKind.CircleOutline,
                TumourTemplate.Parabola => MaterialIconKind.Multiply,
                _ => MaterialIconKind.TriangleOutline
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            return value switch {
                MaterialIconKind.TriangleOutline => TumourTemplate.Triangle,
                MaterialIconKind.SquareOutline => TumourTemplate.Square,
                MaterialIconKind.CircleOutline => TumourTemplate.Circle,
                MaterialIconKind.Multiply => TumourTemplate.Parabola,
                _ => TumourTemplate.Triangle
            };
        }
    }

    public class TumourGeneratorNeedsParameterConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
            return value is Mapping_Tools.Classes.Tools.TumourGenerating.Options.ITumourTemplate template && template.NeedsParameter;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            return BindingOperations.DoNothing;
        }
    }
}
