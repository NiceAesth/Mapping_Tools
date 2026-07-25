using System;
using Avalonia;
using Avalonia.Media;
using Mapping_Tools.Classes.MathUtil;
using Mapping_Tools.Classes.Tools.SnappingTools;
using Mapping_Tools.Classes.Tools.SnappingTools.DataStructure.RelevantObject;
using Mapping_Tools.Classes.Tools.SnappingTools.DataStructure.RelevantObject.RelevantObjects;
using Mapping_Tools.Classes.Tools.SnappingTools.Serialization;

namespace Mapping_Tools.Views.SnappingTools {
    public static class RelevantDrawableExtensions {
        public static void DrawYourself(this IRelevantDrawable drawable, DrawingContext context, CoordinateConverter converter, SnappingToolsPreferences preferences) {
            var relevantObjectPreferences = preferences.GetReleventObjectPreferences(drawable.PreferencesName);
            if (drawable.IsSelected) {
                drawable.DrawYourself(context, converter, relevantObjectPreferences, GetPenSelected(relevantObjectPreferences));
            }
            drawable.DrawYourself(context, converter, relevantObjectPreferences, GetPen(drawable, relevantObjectPreferences));
        }

        public static void DrawYourself(this IRelevantDrawable drawable, DrawingContext context, CoordinateConverter converter, RelevantObjectPreferences preferences, IPen pen) {
            switch (drawable) {
                case RelevantPoint point:
                    DrawPoint(point, context, converter, preferences, pen);
                    break;
                case RelevantLine line:
                    DrawLine(line, context, converter, pen);
                    break;
                case RelevantCircle circle:
                    DrawCircle(circle, context, converter, pen);
                    break;
            }
        }

        private static void DrawPoint(RelevantPoint point, DrawingContext context, CoordinateConverter converter, RelevantObjectPreferences preferences, IPen pen) {
            var cPos = converter.ToDpi(converter.EditorToRelativeCoordinate(point.Child));
            context.DrawEllipse(null, pen, new Point(cPos.X, cPos.Y), preferences.Size, preferences.Size);
        }

        private static void DrawLine(RelevantLine line, DrawingContext context, CoordinateConverter converter, IPen pen) {
            if (!Line2.Intersection(new Box2 { Left = -1000, Top = -1000, Right = 1512, Bottom = 1384 }, line.Child, out var points)) { return; }
            var cPos1 = converter.ToDpi(converter.EditorToRelativeCoordinate(points[0]));
            var cPos2 = converter.ToDpi(converter.EditorToRelativeCoordinate(points[1]));
            context.DrawLine(pen, new Point(cPos1.X, cPos1.Y), new Point(cPos2.X, cPos2.Y));
        }

        private static void DrawCircle(RelevantCircle circle, DrawingContext context, CoordinateConverter converter, IPen pen) {
            var cPos = converter.ToDpi(converter.EditorToRelativeCoordinate(circle.Child.Centre));
            var radius = converter.ToDpi(converter.ScaleByRatio(new Vector2(circle.Child.Radius)));
            context.DrawEllipse(null, pen, new Point(cPos.X, cPos.Y), radius.X, radius.Y);
        }

        private static IPen GetPen(IRelevantDrawable drawable, RelevantObjectPreferences preferences) {
            return new Pen {
                Brush = new SolidColorBrush {
                    Color = AdjustColor(drawable, ToAvaloniaColor(preferences.Color)),
                    Opacity = drawable.Relevancy * preferences.Opacity
                },
                DashStyle = preferences.Dashstyle.GetDashStyle(),
                Thickness = preferences.Thickness
            };
        }

        private static IPen GetPenSelected(RelevantObjectPreferences preferences) {
            return new Pen {
                Brush = new SolidColorBrush {
                    Color = Color.FromArgb(255, 255, 200, 0),
                    Opacity = 1
                },
                DashStyle = null,
                Thickness = preferences.Thickness + 2
            };
        }

        public static Color ToAvaloniaColor(this Colour colour) {
            return Color.FromArgb(colour.A, colour.R, colour.G, colour.B);
        }

        private static Color AdjustColor(IRelevantObject relevantObject, Color color) {
            var hsv = color.ToHsv();
            var saturation = relevantObject.IsLocked
                ? relevantObject.IsSelected ? hsv.S * 0.6 : hsv.S * 0.3
                : hsv.S;
            var value = relevantObject.IsInheritable ? hsv.V : hsv.V * 0.5;
            return new HsvColor(hsv.A, hsv.H, saturation, value).ToRgb();
        }

        public static IDashStyle GetDashStyle(this DashStylesEnum dashStyle) {
            switch (dashStyle) {
                case DashStylesEnum.Dash:
                    return DashStyle.Dash;
                case DashStylesEnum.Dot:
                    return DashStyle.Dot;
                case DashStylesEnum.DashSingleDot:
                    return DashStyle.DashDot;
                case DashStylesEnum.DashDoubleDot:
                    return DashStyle.DashDotDot;
                case DashStylesEnum.Solid:
                    return null;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }
}
