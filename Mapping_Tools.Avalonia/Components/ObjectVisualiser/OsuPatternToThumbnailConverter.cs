using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Mapping_Tools.Classes.BeatmapHelper;
using Mapping_Tools.Classes.BeatmapHelper.SliderPathStuff;
using Mapping_Tools.Classes.MathUtil;
using Mapping_Tools.Classes.Tools.PatternGallery;

namespace Mapping_Tools.Components.ObjectVisualiser {
    public class OsuPatternToThumbnailConverter : IMultiValueConverter {
        public const int ThumbnailWidth = 150;
        public const int ThumbnailHeight = 110;
        private const int Margin = 10;
        private const double Scale = (ThumbnailWidth - Margin * 2) / 512d;
        private const double PenWidth = 0.15;

        private const double MaxPixelLength = 1e6;
        private const int MaxAnchorCount = 5000;

        private static readonly IBrush circleInsideBrush = Brushes.Green;
        private static readonly IBrush circleOutsideBrush = Brushes.White;
        private static readonly IBrush sliderInsideBrush = Brushes.DarkSlateGray;
        private static readonly IBrush sliderOutsideBrush = Brushes.White;
        private static readonly IBrush comboTextBrush = Brushes.White;
        private static readonly IBrush spinnerBrush = Brushes.White;
        private static readonly IBrush followPointBrush = Brushes.White;

        private static readonly Dictionary<string, IImage> cache = new();

        public object Convert(IList<object> values, Type targetType, object parameter, CultureInfo culture) {
            if (values == null || values.Count < 2 || values[0] is not string filename ||
                values[1] is not OsuPatternFileHandler fileHandler) {
                return null;
            }

            if (cache.TryGetValue(filename, out var cachedBitmap)) {
                return cachedBitmap;
            }

            var bitmap = DrawBeatmapFromFile(filename, fileHandler);
            cache[filename] = bitmap;
            return bitmap;
        }

        public static void InvalidateCache() {
            cache.Clear();
        }

        private static IImage DrawBeatmapFromFile(string filename, OsuPatternFileHandler fileHandler) {
            try {
                var beatmap = fileHandler.GetPatternBeatmap(filename);

                var sliderPaths = new Dictionary<HitObject, SliderPath>();
                foreach (var hitObject in beatmap.HitObjects.Where(hitObject =>
                             hitObject.IsSlider && hitObject.PixelLength < MaxPixelLength &&
                             hitObject.CurvePoints.Count < MaxAnchorCount)) {
                    var sliderPath = hitObject.GetSliderPath();
                    sliderPaths[hitObject] = sliderPath;
                    hitObject.EndPos = sliderPath.PositionAt(1);
                }

                beatmap.UpdateStacking();

                var bitmap = new RenderTargetBitmap(new PixelSize(ThumbnailWidth, ThumbnailHeight), new Vector(96, 96));

                using (var context = bitmap.CreateDrawingContext()) {
                    context.DrawRectangle(Brushes.Black, null, new Rect(0, 0, ThumbnailWidth, ThumbnailHeight));

                    if (beatmap.HitObjects.Count <= 0) {
                        return bitmap;
                    }

                    using (context.PushTransform(Matrix.CreateScale(Scale, Scale) * Matrix.CreateTranslation(Margin, Margin))) {
                        var circleSize = Beatmap.GetHitObjectRadius(beatmap.Difficulty["CircleSize"].DoubleValue);
                        var hitObjects = beatmap.HitObjects.Take(100).Reverse();
                        var typeface = new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Bold);
                        var fontSize = circleSize * 0.8;
                        var followPen = new Pen(followPointBrush, circleSize * 0.1, DashStyle.Dash);

                        HitObject nextHo = null;
                        foreach (var hitObject in hitObjects) {
                            if (nextHo is null) {
                                nextHo = hitObject;
                                continue;
                            }

                            if (!nextHo.ActualNewCombo && Vector2.Distance(nextHo.Pos, hitObject.EndPos) > circleSize * 2.5) {
                                var dist = Vector2.Distance(nextHo.Pos, hitObject.EndPos);
                                var p1 = Vector2.Lerp(nextHo.Pos, hitObject.EndPos, circleSize / dist * 1.2);
                                var p2 = Vector2.Lerp(nextHo.Pos, hitObject.EndPos, 1 - circleSize / dist * 1.2);
                                context.DrawLine(followPen, new Point(p1.X, p1.Y), new Point(p2.X, p2.Y));
                            }

                            DrawHitObject(context, nextHo, circleSize, typeface, fontSize, sliderPaths);
                            nextHo = hitObject;
                        }

                        DrawHitObject(context, nextHo, circleSize, typeface, fontSize, sliderPaths);
                    }
                }

                return bitmap;
            } catch {
                return null;
            }
        }

        private static void DrawHitObject(DrawingContext context, HitObject hitObject, double circleSize,
            Typeface typeface, double fontSize, Dictionary<HitObject, SliderPath> sliderPaths) {
            if (hitObject is null) return;

            var pos = hitObject.StackedPos;
            if (hitObject.IsSlider) {
                if (!sliderPaths.TryGetValue(hitObject, out var path)) return;

                var outlinePen = new Pen(sliderOutsideBrush, circleSize * 1.95,
                    lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
                var insidePen = new Pen(sliderInsideBrush, circleSize * 1.65,
                    lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);

                var geometry = new StreamGeometry();
                using (var gc = geometry.Open()) {
                    var first = true;
                    foreach (var p in path.CalculatedPath) {
                        if (first) {
                            gc.BeginFigure(new Point(p.X, p.Y), false);
                            first = false;
                        } else {
                            gc.LineTo(new Point(p.X, p.Y));
                        }
                    }

                    if (first) {
                        gc.BeginFigure(new Point(pos.X, pos.Y), false);
                    }

                    gc.EndFigure(false);
                }

                context.DrawGeometry(null, outlinePen, geometry);
                context.DrawGeometry(null, insidePen, geometry);
                DrawFilledCircleAtPos(context, path.PositionAt(0), circleSize);
                DrawTextAtPos(context, comboTextBrush, typeface, fontSize, hitObject.ComboIndex.ToString(), pos);
            } else if (hitObject.IsSpinner) {
                var pen = new Pen(spinnerBrush, circleSize * PenWidth);
                DrawCircleAtPos(context, pen, new Vector2(256, 192), 150);
                DrawCircleAtPos(context, pen, new Vector2(256, 192), 5);
            } else {
                DrawFilledCircleAtPos(context, pos, circleSize);
                DrawTextAtPos(context, comboTextBrush, typeface, fontSize, hitObject.ComboIndex.ToString(), pos);
            }
        }

        private static void DrawFilledCircleAtPos(DrawingContext context, Vector2 pos, double radius) {
            DrawFilledCircleAtPos(context, circleOutsideBrush, pos, radius);
            DrawFilledCircleAtPos(context, circleInsideBrush, pos, radius * 0.846);
        }

        private static void DrawFilledCircleAtPos(DrawingContext context, IBrush brush, Vector2 pos, double radius) {
            context.DrawEllipse(brush, null, new Point(pos.X, pos.Y), radius, radius);
        }

        private static void DrawCircleAtPos(DrawingContext context, IPen pen, Vector2 pos, double radius) {
            context.DrawEllipse(null, pen, new Point(pos.X, pos.Y), radius, radius);
        }

        private static void DrawTextAtPos(DrawingContext context, IBrush brush, Typeface typeface, double fontSize,
            string text, Vector2 pos) {
            var formattedText = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                typeface, fontSize, brush);
            context.DrawText(formattedText,
                new Point(pos.X - formattedText.Width * 0.5, pos.Y - formattedText.Height * 0.5));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
            throw new NotSupportedException("OsuPatternToThumbnailConverter is a OneWay converter.");
        }
    }
}
