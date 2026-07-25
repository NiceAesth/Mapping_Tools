using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Mapping_Tools.Views.AutoFailDetector {
    public class AutoFailTimeline : Control {
        private readonly List<(double Time, int Action)> markers = new();
        private double endTime = 20;

        private static readonly IBrush BaselineBrush = new SolidColorBrush(Color.FromRgb(214, 214, 214));
        private static readonly IBrush LabelBrush = new SolidColorBrush(Color.FromRgb(150, 150, 150));

        public double EndTime {
            get => endTime;
            set {
                endTime = Math.Max(value, 20);
                InvalidateVisual();
            }
        }

        public void SetMarkers(IEnumerable<(double Time, int Action)> newMarkers) {
            markers.Clear();
            markers.AddRange(newMarkers);
            InvalidateVisual();
        }

        public void ClearMarkers() {
            markers.Clear();
            InvalidateVisual();
        }

        private static IBrush GetBrush(int action) {
            return action switch {
                1 => new SolidColorBrush(Color.FromRgb(23, 180, 30)),
                2 => new SolidColorBrush(Color.FromRgb(245, 173, 30)),
                3 => new SolidColorBrush(Color.FromRgb(245, 77, 35)),
                4 => new SolidColorBrush(Color.FromRgb(145, 37, 175)),
                _ => new SolidColorBrush(Color.FromRgb(160, 160, 160))
            };
        }

        private static string FormatTime(double milliseconds) {
            var ts = TimeSpan.FromMilliseconds(milliseconds);
            return $"{(int) ts.TotalMinutes:00}:{ts.Seconds:00}";
        }

        public override void Render(DrawingContext context) {
            base.Render(context);

            double width = Bounds.Width;
            double height = Bounds.Height;
            if (width <= 0 || height <= 0) return;

            const double labelHeight = 16;
            double lineTop = 4;
            double lineBottom = height - labelHeight - 4;
            double baselineY = (lineTop + lineBottom) / 2;

            context.DrawLine(new Pen(BaselineBrush, 2), new Point(0, baselineY), new Point(width, baselineY));

            var typeface = new Typeface(FontFamily.Default);
            const int markCount = 10;
            for (int i = 0; i <= markCount; i++) {
                double t = endTime * i / markCount;
                double x = width * i / markCount;

                context.DrawLine(new Pen(BaselineBrush, 1), new Point(x, baselineY - 5), new Point(x, baselineY + 5));

                var text = new FormattedText(FormatTime(t), CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    typeface, 11, LabelBrush);
                double textX = Math.Min(Math.Max(x - text.Width / 2, 0), width - text.Width);
                context.DrawText(text, new Point(textX, height - labelHeight));
            }

            foreach (var (time, action) in markers) {
                double x = width * time / endTime;
                if (x < 0 || x > width) continue;
                context.DrawLine(new Pen(GetBrush(action), 2), new Point(x, lineTop), new Point(x, lineBottom));
            }
        }
    }
}
