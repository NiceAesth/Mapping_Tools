using System;
using System.Windows;
using System.Windows.Media;
using Mapping_Tools.Classes;
using Mapping_Tools.Classes.MathUtil;
using Mapping_Tools.Classes.Tools.SnappingTools.DataStructure.RelevantObject.RelevantObjects;
using Mapping_Tools.Classes.Tools.SnappingTools.Serialization;
using MaterialDesignColors.ColorManipulation;

namespace Mapping_Tools.Classes.Tools.SnappingTools.DataStructure.RelevantObject {
    public static class RelevantDrawableExtensions {
        public static void DrawYourself(this IRelevantDrawable drawable, DrawingContext context, CoordinateConverter converter, SnappingToolsPreferences preferences) {
            var relevantObjectPreferences = preferences.GetReleventObjectPreferences(drawable.PreferencesName);
            if (drawable.IsSelected) {
                drawable.DrawYourself(context, converter, relevantObjectPreferences, GetPenSelected(relevantObjectPreferences));
            }
            drawable.DrawYourself(context, converter, relevantObjectPreferences, GetPen(drawable, relevantObjectPreferences));
        }

        public static void DrawYourself(this IRelevantDrawable drawable, DrawingContext context, CoordinateConverter converter, RelevantObjectPreferences preferences, Pen pen) {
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

        private static void DrawPoint(RelevantPoint point, DrawingContext context, CoordinateConverter converter, RelevantObjectPreferences preferences, Pen pen) {
            var cPos = converter.ToDpi(converter.EditorToRelativeCoordinate(point.Child));
            context.DrawEllipse(null, pen, new Point(cPos.X, cPos.Y), preferences.Size, preferences.Size);
        }

        private static void DrawLine(RelevantLine line, DrawingContext context, CoordinateConverter converter, Pen pen) {
            if (!Line2.Intersection(new Box2 { Left = -1000, Top = -1000, Right = 1512, Bottom = 1384 }, line.Child, out var points)) { return; }
            var cPos1 = converter.ToDpi(converter.EditorToRelativeCoordinate(points[0]));
            var cPos2 = converter.ToDpi(converter.EditorToRelativeCoordinate(points[1]));
            context.DrawLine(pen, new Point(cPos1.X, cPos1.Y), new Point(cPos2.X, cPos2.Y));
        }

        private static void DrawCircle(RelevantCircle circle, DrawingContext context, CoordinateConverter converter, Pen pen) {
            var cPos = converter.ToDpi(converter.EditorToRelativeCoordinate(circle.Child.Centre));
            var radius = converter.ToDpi(converter.ScaleByRatio(new Vector2(circle.Child.Radius)));
            context.DrawEllipse(null, pen, new Point(cPos.X, cPos.Y), radius.X, radius.Y);
        }

        private static Pen GetPen(IRelevantDrawable drawable, RelevantObjectPreferences preferences) {
            return new Pen {
                Brush = new SolidColorBrush {
                    Color = AdjustColor(drawable, preferences.Color.ToMediaColor()),
                    Opacity = drawable.Relevancy * preferences.Opacity
                },
                DashStyle = GetDashStyle(preferences.Dashstyle),
                Thickness = preferences.Thickness
            };
        }

        private static Pen GetPenSelected(RelevantObjectPreferences preferences) {
            return new Pen {
                Brush = new SolidColorBrush {
                    Color = Color.FromArgb(255, 255, 200, 0),
                    Opacity = 1
                },
                DashStyle = DashStyles.Solid,
                Thickness = preferences.Thickness + 2
            };
        }

        private static Color AdjustColor(IRelevantObject relevantObject, Color color) {
            var hsb = color.ToHsb();
            return new Hsb(hsb.Hue,
                relevantObject.IsLocked ? relevantObject.IsSelected ? hsb.Saturation * 0.6 : hsb.Saturation * 0.3 : hsb.Saturation,
                relevantObject.IsInheritable ? hsb.Brightness : hsb.Brightness * 0.5).ToColor();
        }

        public static DashStyle GetDashStyle(this DashStylesEnum dashStyle) {
            switch (dashStyle) {
                case DashStylesEnum.Dash:
                    return DashStyles.Dash;
                case DashStylesEnum.Dot:
                    return DashStyles.Dot;
                case DashStylesEnum.DashSingleDot:
                    return DashStyles.DashDot;
                case DashStylesEnum.DashDoubleDot:
                    return DashStyles.DashDotDot;
                case DashStylesEnum.Solid:
                    return DashStyles.Solid;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }
}
