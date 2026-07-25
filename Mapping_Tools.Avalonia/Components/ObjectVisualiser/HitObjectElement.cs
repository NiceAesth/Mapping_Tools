using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Mapping_Tools.Classes.BeatmapHelper.SliderPathStuff;
using Mapping_Tools.Classes.MathUtil;
using HitObject = Mapping_Tools.Classes.BeatmapHelper.HitObject;

namespace Mapping_Tools.Components.ObjectVisualiser {
    public class HitObjectElement : Control {
        private SliderPath sliderPath;
        private bool hasSliderPath;
        private List<Vector2> controlPoints;
        private Geometry sliderPathGeometry;
        private Rect figureBounds;
        private double scale;
        private Matrix figureTransform = Matrix.Identity;

        public const double MaxPixelLength = 1e6;
        public const double MaxSegmentCount = 1e6;
        public const double MaxAnchorCount = 1500;
        public const int HardMaxAnchorCount = 5000;

        #region Properties

        public static readonly StyledProperty<HitObject> HitObjectProperty =
            AvaloniaProperty.Register<HitObjectElement, HitObject>(nameof(HitObject));

        public HitObject HitObject {
            get => GetValue(HitObjectProperty);
            set => SetValue(HitObjectProperty, value);
        }

        public static readonly StyledProperty<double> ProgressProperty =
            AvaloniaProperty.Register<HitObjectElement, double>(nameof(Progress), -1d);

        public double Progress {
            get => GetValue(ProgressProperty);
            set => SetValue(ProgressProperty, value);
        }

        public static readonly StyledProperty<double?> CustomPixelLengthProperty =
            AvaloniaProperty.Register<HitObjectElement, double?>(nameof(CustomPixelLength));

        public double? CustomPixelLength {
            get => GetValue(CustomPixelLengthProperty);
            set => SetValue(CustomPixelLengthProperty, value);
        }

        public static readonly StyledProperty<bool> ShowAnchorsProperty =
            AvaloniaProperty.Register<HitObjectElement, bool>(nameof(ShowAnchors));

        public bool ShowAnchors {
            get => GetValue(ShowAnchorsProperty);
            set => SetValue(ShowAnchorsProperty, value);
        }

        public static readonly StyledProperty<ObservableCollection<HitObjectElementMarker>> ExtraMarkersProperty =
            AvaloniaProperty.Register<HitObjectElement, ObservableCollection<HitObjectElementMarker>>(nameof(ExtraMarkers));

        public ObservableCollection<HitObjectElementMarker> ExtraMarkers {
            get => GetValue(ExtraMarkersProperty);
            set => SetValue(ExtraMarkersProperty, value);
        }

        public static readonly StyledProperty<double> ThicknessProperty =
            AvaloniaProperty.Register<HitObjectElement, double>(nameof(Thickness), 40d);

        public double Thickness {
            get => GetValue(ThicknessProperty);
            set => SetValue(ThicknessProperty, value);
        }

        public static readonly StyledProperty<double> BorderThicknessProperty =
            AvaloniaProperty.Register<HitObjectElement, double>(nameof(BorderThickness), 0.1d);

        public double BorderThickness {
            get => GetValue(BorderThicknessProperty);
            set => SetValue(BorderThicknessProperty, value);
        }

        public static readonly StyledProperty<double> AnchorSizeProperty =
            AvaloniaProperty.Register<HitObjectElement, double>(nameof(AnchorSize), 0.2d);

        public double AnchorSize {
            get => GetValue(AnchorSizeProperty);
            set => SetValue(AnchorSizeProperty, value);
        }

        public static readonly StyledProperty<IBrush> StrokeProperty =
            AvaloniaProperty.Register<HitObjectElement, IBrush>(nameof(Stroke));

        public IBrush Stroke {
            get => GetValue(StrokeProperty);
            set => SetValue(StrokeProperty, value);
        }

        public static readonly StyledProperty<IBrush> FillProperty =
            AvaloniaProperty.Register<HitObjectElement, IBrush>(nameof(Fill));

        public IBrush Fill {
            get => GetValue(FillProperty);
            set => SetValue(FillProperty, value);
        }

        public static readonly StyledProperty<IBrush> SliderBallStrokeProperty =
            AvaloniaProperty.Register<HitObjectElement, IBrush>(nameof(SliderBallStroke));

        public IBrush SliderBallStroke {
            get => GetValue(SliderBallStrokeProperty);
            set => SetValue(SliderBallStrokeProperty, value);
        }

        #endregion

        private double ThicknessWithoutOutline => (1 - BorderThickness) * Thickness;

        private double ThicknessInsideOutline => (1 - BorderThickness * 2) * Thickness;

        static HitObjectElement() {
            AffectsRender<HitObjectElement>(ProgressProperty, ShowAnchorsProperty, AnchorSizeProperty,
                StrokeProperty, FillProperty, SliderBallStrokeProperty);

            HitObjectProperty.Changed.AddClassHandler<HitObjectElement>((element, e) =>
                element.SetHitObject(e.NewValue as HitObject));
            CustomPixelLengthProperty.Changed.AddClassHandler<HitObjectElement>((element, _) =>
                element.SetHitObject(element.HitObject));
            ExtraMarkersProperty.Changed.AddClassHandler<HitObjectElement>((element, e) =>
                element.OnExtraMarkersChanged(e.OldValue as ObservableCollection<HitObjectElementMarker>,
                    e.NewValue as ObservableCollection<HitObjectElementMarker>));
            ThicknessProperty.Changed.AddClassHandler<HitObjectElement>((element, _) => {
                if (element.HitObject is { IsSlider: true }) {
                    element.UpdateBounds();
                } else {
                    element.InvalidateVisual();
                }
            });
            BorderThicknessProperty.Changed.AddClassHandler<HitObjectElement>((element, _) => {
                if (element.HitObject is { IsSlider: true }) {
                    element.UpdateTransform();
                } else {
                    element.InvalidateVisual();
                }
            });
        }

        public HitObjectElement() {
            ExtraMarkers = new ObservableCollection<HitObjectElementMarker>();
            SizeChanged += OnSizeChanged;
        }

        private void ExtraMarkersOnCollectionChanged(object sender, NotifyCollectionChangedEventArgs e) {
            InvalidateVisual();
        }

        private void OnExtraMarkersChanged(ObservableCollection<HitObjectElementMarker> oldValue,
            ObservableCollection<HitObjectElementMarker> newValue) {
            if (oldValue != null) {
                oldValue.CollectionChanged -= ExtraMarkersOnCollectionChanged;
            }

            if (newValue != null) {
                newValue.CollectionChanged += ExtraMarkersOnCollectionChanged;
            }

            InvalidateVisual();
        }

        private void OnSizeChanged(object sender, SizeChangedEventArgs e) {
            UpdateTransform();
        }

        private void UpdateBounds() {
            if (sliderPathGeometry is null) return;

            figureBounds = sliderPathGeometry.Bounds.Inflate(Thickness * 0.5);
            UpdateTransform();
        }

        private void UpdateTransform() {
            if (figureBounds.Width > 0 && figureBounds.Height > 0) {
                scale = Math.Min(Bounds.Width / figureBounds.Width, Bounds.Height / figureBounds.Height);
            } else {
                scale = 0;
            }

            if (double.IsNaN(scale) || double.IsInfinity(scale)) {
                scale = 0;
            }

            figureTransform = Matrix.CreateTranslation(-figureBounds.Left, -figureBounds.Top) *
                              Matrix.CreateScale(scale, scale);

            InvalidateVisual();
        }

        public override void Render(DrawingContext drawingContext) {
            base.Render(drawingContext);

            if (HitObject == null || sliderPathGeometry == null || scale <= 0) return;

            using (drawingContext.PushTransform(figureTransform)) {
                var outlinePen = GetOutlinePen();
                var blackOutlinePen = GetBlackFinePen();

                if (HitObject.IsSlider && hasSliderPath) {
                    var pathOutlinePen = GetPathOutlinePen();
                    if (pathOutlinePen != null) {
                        drawingContext.DrawGeometry(null, pathOutlinePen, sliderPathGeometry);
                    }

                    var pathFillPen = GetPathFillPen();
                    if (pathFillPen != null) {
                        drawingContext.DrawGeometry(null, pathFillPen, sliderPathGeometry);
                    }

                    DrawCircleAtProgress(drawingContext, Fill, outlinePen, 0);
                    DrawCircleAtProgress(drawingContext, Fill, outlinePen, 1);

                    if (Progress is <= 1 and >= 0) {
                        DrawCircleAtProgress(drawingContext, Fill, GetSliderBallPen(), Progress);
                    }

                    if (ShowAnchors && controlPoints != null && controlPoints.Count <= MaxAnchorCount) {
                        var anchors = controlPoints;
                        var controlPointLinePen = GetWhiteFinePen();
                        for (var i = 0; i < anchors.Count - 1; i++) {
                            DrawLine(drawingContext, controlPointLinePen, anchors[i], anchors[i + 1]);
                        }

                        for (var i = 0; i < anchors.Count; i++) {
                            var fill = i != 0 && anchors[i] == anchors[i - 1] ? Brushes.Red : Brushes.LightGray;
                            DrawSquare(drawingContext, fill, blackOutlinePen, anchors[i], AnchorSize);
                        }
                    }

                    if (ExtraMarkers != null) {
                        foreach (var marker in ExtraMarkers.Where(o => o.Progress is >= 0 and <= 1)) {
                            DrawSquareAtProgress(drawingContext, marker.Brush, blackOutlinePen, marker.Progress, marker.Size);
                        }
                    }
                } else if (HitObject.IsCircle) {
                    DrawCircle(drawingContext, Fill, outlinePen, HitObject.Pos);
                }
            }
        }

        private IPen GetPathFillPen() {
            return Fill == null ? null : new Pen(Fill, ThicknessInsideOutline, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        }

        private IPen GetPathOutlinePen() {
            return Fill == null || Stroke == null ? null : new Pen(Stroke, Thickness, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        }

        private IPen GetOutlinePen() {
            return Stroke == null ? null : new Pen(Stroke, Thickness * BorderThickness);
        }

        private IPen GetSliderBallPen() {
            return SliderBallStroke == null ? null : new Pen(SliderBallStroke, Thickness * BorderThickness);
        }

        private static IPen GetBlackFinePen() {
            return new Pen(Brushes.Black);
        }

        private static IPen GetWhiteFinePen() {
            return new Pen(Brushes.White);
        }

        private void DrawCircleAtProgress(DrawingContext ctx, IBrush brush, IPen pen, double progress, double size = 1) {
            var pos = sliderPath.PositionAt(progress);
            DrawCircle(ctx, brush, pen, pos, size);
        }

        private void DrawCircle(DrawingContext ctx, IBrush brush, IPen pen, Vector2 pos, double size = 1) {
            ctx.DrawEllipse(brush, pen, new Point(pos.X, pos.Y),
                ThicknessWithoutOutline * 0.5 * size, ThicknessWithoutOutline * 0.5 * size);
        }

        private void DrawSquareAtProgress(DrawingContext ctx, IBrush brush, IPen pen, double progress, double size = 1) {
            var pos = sliderPath.PositionAt(progress);
            DrawSquare(ctx, brush, pen, pos, size);
        }

        private static void DrawSquare(DrawingContext ctx, IBrush brush, IPen pen, Vector2 pos, double size = 1) {
            ctx.DrawRectangle(brush, pen, new Rect(
                new Point(pos.X - 0.5 * size, pos.Y - 0.5 * size),
                new Point(pos.X + 0.5 * size, pos.Y + 0.5 * size)));
        }

        private static void DrawLine(DrawingContext ctx, IPen pen, Vector2 p1, Vector2 p2) {
            ctx.DrawLine(pen, new Point(p1.X, p1.Y), new Point(p2.X, p2.Y));
        }

        private void SetHitObject(HitObject hitObject) {
            if (hitObject == null) return;

            if (hitObject.IsSlider && hitObject.PixelLength < MaxPixelLength && hitObject.CurvePoints.Count < HardMaxAnchorCount) {
                SliderPath path;
                try {
                    path = CustomPixelLength == null
                        ? hitObject.GetSliderPath()
                        : new SliderPath(hitObject.SliderType, hitObject.GetAllCurvePoints().ToArray(), CustomPixelLength);
                } catch (Exception) {
                    return;
                }

                if (path.CalculatedPath.Count > MaxSegmentCount) return;

                var geom = new StreamGeometry();
                using (var gc = geom.Open()) {
                    gc.BeginFigure(new Point(hitObject.Pos.X, hitObject.Pos.Y), false);
                    foreach (var pos in path.CalculatedPath) {
                        gc.LineTo(new Point(pos.X, pos.Y));
                    }
                    gc.EndFigure(false);
                }

                sliderPath = path;
                hasSliderPath = true;
                controlPoints = path.ControlPoints;
                sliderPathGeometry = geom;
                UpdateBounds();
            } else {
                var point = new Point(hitObject.Pos.X, hitObject.Pos.Y);
                hasSliderPath = false;
                controlPoints = null;
                sliderPathGeometry = new LineGeometry(point, point);
                UpdateBounds();
            }
        }
    }
}
