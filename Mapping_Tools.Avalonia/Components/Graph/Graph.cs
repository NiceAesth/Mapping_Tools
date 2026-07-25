using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Mapping_Tools.Classes.MathUtil;
using Mapping_Tools.Components.Graph.Interpolation.Interpolators;
using Mapping_Tools.Components.Graph.Markers;

namespace Mapping_Tools.Components.Graph {
    public class Graph : UserControl {
        private bool initialized;
        private bool drawAnchors;
        private readonly HashSet<GraphPointControl> visiblePoints = new();
        private bool isDragging;
        private Point lastMousePoint;
        private readonly List<GraphMarker> markers;
        private readonly Canvas mainCanvas;

        public bool IgnoreAnchorUpdates { get; set; }

        #region Properties

        public static readonly StyledProperty<AnchorCollection> AnchorsProperty =
            AvaloniaProperty.Register<Graph, AnchorCollection>(nameof(Anchors));

        public AnchorCollection Anchors {
            get => GetValue(AnchorsProperty);
            set => SetValue(AnchorsProperty, value);
        }

        public static readonly StyledProperty<Type> LastInterpolationSetProperty =
            AvaloniaProperty.Register<Graph, Type>(nameof(LastInterpolationSet));

        public Type LastInterpolationSet {
            get => GetValue(LastInterpolationSetProperty);
            set => SetValue(LastInterpolationSetProperty, value);
        }

        public static readonly StyledProperty<double> MinXProperty =
            AvaloniaProperty.Register<Graph, double>(nameof(MinX));

        public double MinX {
            get => GetValue(MinXProperty);
            set => SetValue(MinXProperty, value);
        }

        public static readonly StyledProperty<double> MinYProperty =
            AvaloniaProperty.Register<Graph, double>(nameof(MinY));

        public double MinY {
            get => GetValue(MinYProperty);
            set => SetValue(MinYProperty, value);
        }

        public static readonly StyledProperty<double> MaxXProperty =
            AvaloniaProperty.Register<Graph, double>(nameof(MaxX), 1d, defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

        public double MaxX {
            get => GetValue(MaxXProperty);
            set => SetValue(MaxXProperty, value);
        }

        public static readonly StyledProperty<double> MaxYProperty =
            AvaloniaProperty.Register<Graph, double>(nameof(MaxY), 1d);

        public double MaxY {
            get => GetValue(MaxYProperty);
            set => SetValue(MaxYProperty, value);
        }

        public static readonly StyledProperty<double> ViewMinXProperty =
            AvaloniaProperty.Register<Graph, double>(nameof(ViewMinX));

        public double ViewMinX {
            get => GetValue(ViewMinXProperty);
            set => SetValue(ViewMinXProperty, value);
        }

        public static readonly StyledProperty<double> ViewMinYProperty =
            AvaloniaProperty.Register<Graph, double>(nameof(ViewMinY));

        public double ViewMinY {
            get => GetValue(ViewMinYProperty);
            set => SetValue(ViewMinYProperty, value);
        }

        public static readonly StyledProperty<double> ViewMaxXProperty =
            AvaloniaProperty.Register<Graph, double>(nameof(ViewMaxX), 1d);

        public double ViewMaxX {
            get => GetValue(ViewMaxXProperty);
            set => SetValue(ViewMaxXProperty, value);
        }

        public static readonly StyledProperty<double> ViewMaxYProperty =
            AvaloniaProperty.Register<Graph, double>(nameof(ViewMaxY), 1d);

        public double ViewMaxY {
            get => GetValue(ViewMaxYProperty);
            set => SetValue(ViewMaxYProperty, value);
        }

        public double ViewWidth => ViewMaxX - ViewMinX;

        public double ViewHeight => ViewMaxY - ViewMinY;

        public static readonly StyledProperty<double> HorizontalAxisProperty =
            AvaloniaProperty.Register<Graph, double>(nameof(HorizontalAxis));

        public double HorizontalAxis {
            get => GetValue(HorizontalAxisProperty);
            set => SetValue(HorizontalAxisProperty, value);
        }

        public static readonly StyledProperty<double> VerticalAxisProperty =
            AvaloniaProperty.Register<Graph, double>(nameof(VerticalAxis));

        public double VerticalAxis {
            get => GetValue(VerticalAxisProperty);
            set => SetValue(VerticalAxisProperty, value);
        }

        public static readonly StyledProperty<bool> VerticalAxisVisibleProperty =
            AvaloniaProperty.Register<Graph, bool>(nameof(VerticalAxisVisible));

        public bool VerticalAxisVisible {
            get => GetValue(VerticalAxisVisibleProperty);
            set => SetValue(VerticalAxisVisibleProperty, value);
        }

        public static readonly StyledProperty<bool> HorizontalAxisVisibleProperty =
            AvaloniaProperty.Register<Graph, bool>(nameof(HorizontalAxisVisible));

        public bool HorizontalAxisVisible {
            get => GetValue(HorizontalAxisVisibleProperty);
            set => SetValue(HorizontalAxisVisibleProperty, value);
        }

        public static readonly StyledProperty<IMarkerGenerator> HorizontalMarkerGeneratorProperty =
            AvaloniaProperty.Register<Graph, IMarkerGenerator>(nameof(HorizontalMarkerGenerator));

        public IMarkerGenerator HorizontalMarkerGenerator {
            get => GetValue(HorizontalMarkerGeneratorProperty);
            set => SetValue(HorizontalMarkerGeneratorProperty, value);
        }

        public static readonly StyledProperty<IMarkerGenerator> VerticalMarkerGeneratorProperty =
            AvaloniaProperty.Register<Graph, IMarkerGenerator>(nameof(VerticalMarkerGenerator));

        public IMarkerGenerator VerticalMarkerGenerator {
            get => GetValue(VerticalMarkerGeneratorProperty);
            set => SetValue(VerticalMarkerGeneratorProperty, value);
        }

        public static readonly StyledProperty<double> MinMarkerSpacingProperty =
            AvaloniaProperty.Register<Graph, double>(nameof(MinMarkerSpacing), 10d);

        public double MinMarkerSpacing {
            get => GetValue(MinMarkerSpacingProperty);
            set => SetValue(MinMarkerSpacingProperty, value);
        }

        public static readonly StyledProperty<ObservableCollection<GraphMarker>> ExtraMarkersProperty =
            AvaloniaProperty.Register<Graph, ObservableCollection<GraphMarker>>(nameof(ExtraMarkers));

        public ObservableCollection<GraphMarker> ExtraMarkers {
            get => GetValue(ExtraMarkersProperty);
            set => SetValue(ExtraMarkersProperty, value);
        }

        public static readonly StyledProperty<bool> UserEditableProperty =
            AvaloniaProperty.Register<Graph, bool>(nameof(UserEditable), true);

        public bool UserEditable {
            get => GetValue(UserEditableProperty);
            set => SetValue(UserEditableProperty, value);
        }

        public static readonly StyledProperty<bool> StartPointLockedXProperty =
            AvaloniaProperty.Register<Graph, bool>(nameof(StartPointLockedX), true);

        public bool StartPointLockedX {
            get => GetValue(StartPointLockedXProperty);
            set => SetValue(StartPointLockedXProperty, value);
        }

        public static readonly StyledProperty<bool> StartPointLockedYProperty =
            AvaloniaProperty.Register<Graph, bool>(nameof(StartPointLockedY));

        public bool StartPointLockedY {
            get => GetValue(StartPointLockedYProperty);
            set => SetValue(StartPointLockedYProperty, value);
        }

        public static readonly StyledProperty<bool> EndPointLockedXProperty =
            AvaloniaProperty.Register<Graph, bool>(nameof(EndPointLockedX), true);

        public bool EndPointLockedX {
            get => GetValue(EndPointLockedXProperty);
            set => SetValue(EndPointLockedXProperty, value);
        }

        public static readonly StyledProperty<bool> EndPointLockedYProperty =
            AvaloniaProperty.Register<Graph, bool>(nameof(EndPointLockedY));

        public bool EndPointLockedY {
            get => GetValue(EndPointLockedYProperty);
            set => SetValue(EndPointLockedYProperty, value);
        }

        public static readonly StyledProperty<bool> MarkerSnappingHorizontalProperty =
            AvaloniaProperty.Register<Graph, bool>(nameof(MarkerSnappingHorizontal));

        public bool MarkerSnappingHorizontal {
            get => GetValue(MarkerSnappingHorizontalProperty);
            set => SetValue(MarkerSnappingHorizontalProperty, value);
        }

        public static readonly StyledProperty<bool> MarkerSnappingVerticalProperty =
            AvaloniaProperty.Register<Graph, bool>(nameof(MarkerSnappingVertical));

        public bool MarkerSnappingVertical {
            get => GetValue(MarkerSnappingVerticalProperty);
            set => SetValue(MarkerSnappingVerticalProperty, value);
        }

        public static readonly StyledProperty<double> MarkerSnappingRangeHorizontalProperty =
            AvaloniaProperty.Register<Graph, double>(nameof(MarkerSnappingRangeHorizontal), double.PositiveInfinity);

        public double MarkerSnappingRangeHorizontal {
            get => GetValue(MarkerSnappingRangeHorizontalProperty);
            set => SetValue(MarkerSnappingRangeHorizontalProperty, value);
        }

        public static readonly StyledProperty<double> MarkerSnappingRangeVerticalProperty =
            AvaloniaProperty.Register<Graph, double>(nameof(MarkerSnappingRangeVertical), double.PositiveInfinity);

        public double MarkerSnappingRangeVertical {
            get => GetValue(MarkerSnappingRangeVerticalProperty);
            set => SetValue(MarkerSnappingRangeVerticalProperty, value);
        }

        public static readonly StyledProperty<bool> ScaleOnBoundChangeHorizontalProperty =
            AvaloniaProperty.Register<Graph, bool>(nameof(ScaleOnBoundChangeHorizontal), true);

        public bool ScaleOnBoundChangeHorizontal {
            get => GetValue(ScaleOnBoundChangeHorizontalProperty);
            set => SetValue(ScaleOnBoundChangeHorizontalProperty, value);
        }

        public static readonly StyledProperty<bool> ScaleOnBoundChangeVerticalProperty =
            AvaloniaProperty.Register<Graph, bool>(nameof(ScaleOnBoundChangeVertical));

        public bool ScaleOnBoundChangeVertical {
            get => GetValue(ScaleOnBoundChangeVerticalProperty);
            set => SetValue(ScaleOnBoundChangeVerticalProperty, value);
        }

        public static readonly StyledProperty<IBrush> StrokeProperty =
            AvaloniaProperty.Register<Graph, IBrush>(nameof(Stroke));

        public IBrush Stroke {
            get => GetValue(StrokeProperty);
            set => SetValue(StrokeProperty, value);
        }

        public static readonly StyledProperty<IBrush> FillProperty =
            AvaloniaProperty.Register<Graph, IBrush>(nameof(Fill));

        public IBrush Fill {
            get => GetValue(FillProperty);
            set => SetValue(FillProperty, value);
        }

        public static readonly StyledProperty<IBrush> EdgesBrushProperty =
            AvaloniaProperty.Register<Graph, IBrush>(nameof(EdgesBrush));

        public IBrush EdgesBrush {
            get => GetValue(EdgesBrushProperty);
            set => SetValue(EdgesBrushProperty, value);
        }

        public static readonly StyledProperty<IBrush> AnchorStrokeProperty =
            AvaloniaProperty.Register<Graph, IBrush>(nameof(AnchorStroke));

        public IBrush AnchorStroke {
            get => GetValue(AnchorStrokeProperty);
            set => SetValue(AnchorStrokeProperty, value);
        }

        public static readonly StyledProperty<IBrush> AnchorFillProperty =
            AvaloniaProperty.Register<Graph, IBrush>(nameof(AnchorFill));

        public IBrush AnchorFill {
            get => GetValue(AnchorFillProperty);
            set => SetValue(AnchorFillProperty, value);
        }

        public static readonly StyledProperty<IBrush> TensionAnchorStrokeProperty =
            AvaloniaProperty.Register<Graph, IBrush>(nameof(TensionAnchorStroke));

        public IBrush TensionAnchorStroke {
            get => GetValue(TensionAnchorStrokeProperty);
            set => SetValue(TensionAnchorStrokeProperty, value);
        }

        public static readonly StyledProperty<IBrush> TensionAnchorFillProperty =
            AvaloniaProperty.Register<Graph, IBrush>(nameof(TensionAnchorFill));

        public IBrush TensionAnchorFill {
            get => GetValue(TensionAnchorFillProperty);
            set => SetValue(TensionAnchorFillProperty, value);
        }

        #endregion

        static Graph() {
            AnchorsProperty.Changed.AddClassHandler<Graph>((g, _) => g.OnAnchorsChanged());
            MinXProperty.Changed.AddClassHandler<Graph>((g, e) => g.OnBoundsChanged(nameof(MinX), e));
            MaxXProperty.Changed.AddClassHandler<Graph>((g, e) => g.OnBoundsChanged(nameof(MaxX), e));
            MinYProperty.Changed.AddClassHandler<Graph>((g, e) => g.OnBoundsChanged(nameof(MinY), e));
            MaxYProperty.Changed.AddClassHandler<Graph>((g, e) => g.OnBoundsChanged(nameof(MaxY), e));
            ViewMinXProperty.Changed.AddClassHandler<Graph>((g, _) => g.OnViewChanged());
            ViewMaxXProperty.Changed.AddClassHandler<Graph>((g, _) => g.OnViewChanged());
            ViewMinYProperty.Changed.AddClassHandler<Graph>((g, _) => g.OnViewChanged());
            ViewMaxYProperty.Changed.AddClassHandler<Graph>((g, _) => g.OnViewChanged());
            HorizontalAxisProperty.Changed.AddClassHandler<Graph>((g, _) => g.UpdateVisual());
            VerticalAxisProperty.Changed.AddClassHandler<Graph>((g, _) => g.UpdateVisual());
            HorizontalAxisVisibleProperty.Changed.AddClassHandler<Graph>((g, _) => g.UpdateVisual());
            VerticalAxisVisibleProperty.Changed.AddClassHandler<Graph>((g, _) => g.UpdateVisual());
            HorizontalMarkerGeneratorProperty.Changed.AddClassHandler<Graph>((g, _) => g.RegenerateMarkers());
            VerticalMarkerGeneratorProperty.Changed.AddClassHandler<Graph>((g, _) => g.RegenerateMarkers());
            MinMarkerSpacingProperty.Changed.AddClassHandler<Graph>((g, _) => {
                g.UpdateMarkers();
                g.UpdateVisual();
            });
            ExtraMarkersProperty.Changed.AddClassHandler<Graph>((g, _) => g.OnExtraMarkersChanged());
            UserEditableProperty.Changed.AddClassHandler<Graph>((g, _) => g.UpdateVisual());
            StrokeProperty.Changed.AddClassHandler<Graph>((g, _) => g.UpdateVisual());
            FillProperty.Changed.AddClassHandler<Graph>((g, _) => g.UpdateVisual());
            EdgesBrushProperty.Changed.AddClassHandler<Graph>((g, _) => {
                g.markers.ForEach(o => o.Stroke = g.EdgesBrush);
                g.UpdateVisual();
            });
            AnchorStrokeProperty.Changed.AddClassHandler<Graph>((g, _) => {
                if (g.Anchors != null)
                    foreach (var anchor in g.Anchors) anchor.Stroke = g.AnchorStroke;
                g.UpdateVisual();
            });
            AnchorFillProperty.Changed.AddClassHandler<Graph>((g, _) => {
                if (g.Anchors != null)
                    foreach (var anchor in g.Anchors) anchor.Fill = g.AnchorFill;
                g.UpdateVisual();
            });
            TensionAnchorStrokeProperty.Changed.AddClassHandler<Graph>((g, _) => {
                if (g.Anchors != null)
                    foreach (var anchor in g.Anchors) anchor.TensionAnchor.Stroke = g.TensionAnchorStroke;
                g.UpdateVisual();
            });
            TensionAnchorFillProperty.Changed.AddClassHandler<Graph>((g, _) => {
                if (g.Anchors != null)
                    foreach (var anchor in g.Anchors) anchor.TensionAnchor.Fill = g.TensionAnchorFill;
                g.UpdateVisual();
            });
        }

        public Graph() {
            markers = new List<GraphMarker>();

            mainCanvas = new Canvas {Background = Brushes.Transparent, ClipToBounds = false};
            Content = mainCanvas;

            Anchors = new AnchorCollection();
            ExtraMarkers = new ObservableCollection<GraphMarker>();
            LastInterpolationSet = typeof(SingleCurveInterpolator);

            Background = new SolidColorBrush(Color.FromArgb(30, 0, 0, 0));
            EdgesBrush = new SolidColorBrush(Color.FromArgb(255, 100, 100, 100));

            Anchors.Add(MakeAnchor(new Vector2(0, 0.5)));
            AddAnchor(new Vector2(1, 0.5));

            Anchors.CollectionChanged += AnchorsOnCollectionChanged;
            Anchors.AnchorsChanged += AnchorsOnAnchorsChanged;
            ExtraMarkers.CollectionChanged += ExtraMarkersOnCollectionChanged;

            SizeChanged += (_, _) => RegenerateMarkers();
            Loaded += (_, _) => UpdateVisual();

            initialized = true;
            UpdateVisual();
        }

        private void ExtraMarkersOnCollectionChanged(object sender, NotifyCollectionChangedEventArgs e) {
            UpdateMarkers();
            UpdateVisual();
        }

        private void AnchorsOnAnchorsChanged(object sender, AvaloniaPropertyChangedEventArgs e) {
            if (IgnoreAnchorUpdates) return;
            UpdateVisual();
        }

        private void AnchorsOnCollectionChanged(object sender, NotifyCollectionChangedEventArgs e) {
            if (IgnoreAnchorUpdates) return;
            UpdateVisual();
        }

        /// <summary>
        /// Gets the state of the graph.
        /// </summary>
        public GraphState GetGraphState() {
            return new GraphState {
                Anchors = Anchors.Select(a => a.GetAnchorState()).ToList(),
                MinX = MinX, MinY = MinY, MaxX = MaxX, MaxY = MaxY
            };
        }

        public void SetGraphState(GraphState graphState) {
            MinX = graphState.MinX;
            MinY = graphState.MinY;
            MaxX = graphState.MaxX;
            MaxY = graphState.MaxY;
            ResetView();
            Anchors = new AnchorCollection(graphState.Anchors.Select(a => a.GetAnchor()));
        }

        public void ResetView() {
            ViewMinX = MinX;
            ViewMinY = MinY;
            ViewMaxX = MaxX;
            ViewMaxY = MaxY;
        }

        private void SetCursor() {
            Cursor = ViewMinX == MinX && ViewMinY == MinY && ViewMaxX == MaxX && ViewMaxY == MaxY
                ? new Cursor(StandardCursorType.Arrow)
                : new Cursor(StandardCursorType.SizeAll);
        }

        #region GraphStuff

        public Anchor AddAnchor(Vector2 pos) {
            // Clamp the position within bounds
            pos = Vector2.Clamp(pos, new Vector2(MinX, MinY), new Vector2(MaxX, MaxY));

            // Find the correct index
            var rightAnchor = Anchors.FirstOrDefault(o => o.Pos.X >= pos.X);
            var index = rightAnchor == null ? Math.Max(Anchors.Count - 1, 1) : Anchors.IndexOf(rightAnchor);

            Anchor nextAnchor = null;
            if (index < Anchors.Count) {
                nextAnchor = Anchors[index];
            }

            var anchor = MakeAnchor(pos, LastInterpolationSet);

            anchor.Tension = nextAnchor?.Tension ?? 0;

            Anchors.Insert(index, anchor);

            return anchor;
        }

        public Anchor MakeAnchor(Vector2 pos) {
            return new Anchor(this, pos);
        }

        public Anchor MakeAnchor(Vector2 pos, Type lastInterpolatorSet) {
            return new Anchor(this, pos, Interpolation.InterpolatorHelper.GetInterpolator(lastInterpolatorSet));
        }

        public void RemoveAnchor(Anchor anchor) {
            // Dont remove the anchors on the left and right edge
            if (anchor == null || IsEdgeAnchor(anchor)) return;

            Anchors.Remove(anchor);
        }

        public void RemoveAnchorAt(int index) {
            if (index <= 0 || index >= Anchors.Count - 1) return;

            Anchors.RemoveAt(index);
        }

        /// <summary>
        /// Removes all anchors between the first and last anchor and resets all tension values.
        /// </summary>
        public void Clear() {
            ResetView();

            for (int i = 1; i < Anchors.Count - 1; ) {
                RemoveAnchorAt(i);
            }

            foreach (var anchor in Anchors) {
                if (double.IsNaN(anchor.Pos.X)) {
                    anchor.Pos = new Vector2(0, anchor.Pos.Y);
                }
                if (double.IsNaN(anchor.Pos.Y)) {
                    anchor.Pos = new Vector2(anchor.Pos.X, 0);
                }
                anchor.Pos = Vector2.Clamp(anchor.Pos, new Vector2(MinX, MinY), new Vector2(MaxX, MaxY));
                anchor.SetTension(0);
            }
        }

        /// <summary>
        /// Multiplies the positions of all anchors by a X-scalar and a Y-scalar.
        /// </summary>
        public void ScaleAnchors(Size scalar) {
            if (double.IsNaN(scalar.Width) || double.IsNaN(scalar.Height)) return;

            foreach (var anchor in Anchors) {
                anchor.Pos = new Vector2(anchor.Pos.X * scalar.Width, anchor.Pos.Y * scalar.Height);
            }

            UpdateVisual();
        }

        public bool IsEdgeAnchor(Anchor anchor) {
            return anchor == Anchors[0] || anchor == Anchors[Anchors.Count - 1];
        }

        public Point GetRelativePoint(Vector2 value) {
            return new Point(GetRelativePointX(value.X), GetRelativePointY(value.Y));
        }

        public double GetRelativePointX(double valueX) {
            return (valueX - ViewMinX) / ViewWidth * Bounds.Width;
        }

        public double GetRelativePointY(double valueY) {
            return Bounds.Height - (valueY - ViewMinY) / ViewHeight * Bounds.Height;
        }

        public Vector2 GetValue(Point pos) {
            return new Vector2(GetValueX(pos.X), GetValueY(pos.Y));
        }

        public Vector2 GetValueVector(Point pos) {
            var t = new Vector2(pos.X / Bounds.Width, -pos.Y / Bounds.Height);
            return new Vector2(ViewWidth * t.X, ViewHeight * t.Y);
        }

        public double GetValueX(double pointX) {
            return ViewMinX + ViewWidth * (pointX / Bounds.Width);
        }

        public double GetValueY(double pointY) {
            return ViewMinY + ViewHeight * ((Bounds.Height - pointY) / Bounds.Height);
        }

        public Vector2 GetValue(GraphMarker marker) {
            return GetValue(new Point(marker.X, marker.Y));
        }

        /// <summary>
        /// Calculates the height of the curve for a given progression along the graph.
        /// </summary>
        public double GetValue(double x) {
            return Anchors.GetValue(x);
        }

        public double GetDerivative(double x) {
            return Anchors.GetDerivative(x);
        }

        public double GetIntegral(double t1, double t2) {
            return Anchors.GetIntegral(t1, t2);
        }

        #endregion

        #region ChangeEventHandlers

        private void OnAnchorsChanged() {
            if (Anchors == null) return;

            Anchors.UpdateAnchorNeighbors();
            foreach (var anchor in Anchors) {
                anchor.Graph = this;
                anchor.TensionAnchor.ParentAnchor = anchor;
                anchor.TensionAnchor.Graph = this;
                anchor.Stroke = AnchorStroke;
                anchor.Fill = AnchorFill;
                anchor.TensionAnchor.Stroke = TensionAnchorStroke;
                anchor.TensionAnchor.Fill = TensionAnchorFill;
            }

            Anchors.CollectionChanged += AnchorsOnCollectionChanged;
            Anchors.AnchorsChanged += AnchorsOnAnchorsChanged;

            UpdateVisual();
        }

        private void OnBoundsChanged(string propertyName, AvaloniaPropertyChangedEventArgs e) {
            var oldMinX = MinX;
            var oldMaxX = MaxX;
            var oldMinY = MinY;
            var oldMaxY = MaxY;
            switch (propertyName) {
                case nameof(MinX):
                    oldMinX = (double) e.OldValue;
                    break;
                case nameof(MaxX):
                    oldMaxX = (double) e.OldValue;
                    break;
                case nameof(MinY):
                    oldMinY = (double) e.OldValue;
                    break;
                case nameof(MaxY):
                    oldMaxY = (double) e.OldValue;
                    break;
            }

            if (Anchors != null && (ScaleOnBoundChangeHorizontal || ScaleOnBoundChangeVertical)) {
                foreach (var anchor in Anchors) {
                    anchor.Pos = new Vector2(
                        ScaleOnBoundChangeHorizontal ? MinX + (MaxX - MinX) * (anchor.Pos.X - oldMinX) / (oldMaxX - oldMinX) : anchor.Pos.X,
                        ScaleOnBoundChangeVertical ? MinY + (MaxY - MinY) * (anchor.Pos.Y - oldMinY) / (oldMaxY - oldMinY) : anchor.Pos.Y);
                }
            }
            ResetView();
            RegenerateMarkers();
        }

        private void OnViewChanged() {
            SetCursor();
            RegenerateMarkers();
        }

        private void OnExtraMarkersChanged() {
            if (ExtraMarkers != null) {
                ExtraMarkers.CollectionChanged += ExtraMarkersOnCollectionChanged;
            }
            UpdateMarkers();
            UpdateVisual();
        }

        #endregion

        /// <summary>
        /// Instantly sets all brushes to one specified colour theme.
        /// </summary>
        public void SetBrush(IBrush brush) {
            IBrush transparentBrush = brush is ISolidColorBrush solid
                ? new SolidColorBrush(solid.Color, 0.2)
                : brush;

            Stroke = brush;
            Fill = transparentBrush;
            AnchorStroke = brush;
            AnchorFill = transparentBrush;
            TensionAnchorStroke = brush;
            TensionAnchorFill = transparentBrush;
        }

        public void RegenerateMarkers() {
            if (markers == null) return;

            markers.Clear();
            if (MinMarkerSpacing > 0) {
                if (HorizontalMarkerGenerator != null)
                    markers.AddRange(HorizontalMarkerGenerator.GenerateMarkers(ViewMinX, ViewMaxX, Orientation.Vertical,
                        (int) (Bounds.Width / MinMarkerSpacing)));
                if (VerticalMarkerGenerator != null)
                    markers.AddRange(VerticalMarkerGenerator.GenerateMarkers(ViewMinY, ViewMaxY, Orientation.Horizontal,
                        (int) (Bounds.Height / MinMarkerSpacing)));
            }

            UpdateMarkers();
            UpdateVisual();
        }

        public void UpdateVisual() {
            if (!initialized) return;

            var width = Bounds.Width;
            var height = Bounds.Height;

            for (int i = mainCanvas.Children.Count - 1; i >= 0; i--) {
                if (mainCanvas.Children[i] is not GraphPointControl) {
                    mainCanvas.Children.RemoveAt(i);
                }
            }

            visiblePoints.Clear();

            // Add markers
            foreach (var marker in markers.Concat(ExtraMarkers ?? new ObservableCollection<GraphMarker>())
                         .Where(marker => marker.X > -Precision.DoubleEpsilon &&
                                          marker.X < width + Precision.DoubleEpsilon &&
                                          marker.Y > -Precision.DoubleEpsilon &&
                                          marker.Y < height + Precision.DoubleEpsilon)) {
                mainCanvas.Children.Add(marker);
            }

            // Add axis
            if (HorizontalAxisVisible) {
                var y = GetRelativePointY(HorizontalAxis);
                mainCanvas.Children.Add(new Line {
                    Stroke = EdgesBrush, StrokeThickness = 3,
                    StartPoint = new Point(0, y), EndPoint = new Point(width, y),
                    IsHitTestVisible = false
                });
            }
            if (VerticalAxisVisible) {
                var x = GetRelativePointX(VerticalAxis);
                mainCanvas.Children.Add(new Line {
                    Stroke = EdgesBrush, StrokeThickness = 3,
                    StartPoint = new Point(x, 0), EndPoint = new Point(x, height),
                    IsHitTestVisible = false
                });
            }

            // Add border
            var rect = new Rectangle {
                Stroke = EdgesBrush, Width = width, Height = height, StrokeThickness = 2, IsHitTestVisible = false
            };
            Canvas.SetLeft(rect, 0);
            Canvas.SetTop(rect, 0);
            mainCanvas.Children.Add(rect);

            // Check if there are at least 2 anchors
            if (Anchors == null || Anchors.Count < 2) {
                PruneStalePoints();
                return;
            }

            var b1 = new Vector2(ViewMinX, ViewMinY);
            var b2 = new Vector2(ViewMaxX, ViewMaxY);

            // Calculate interpolation line
            var points = new List<Point>();
            for (int i = 1; i < Anchors.Count; i++) {
                if (ViewWidth <= 0) continue;

                var previous = Anchors[i - 1];
                var next = Anchors[i];

                if (next.Pos.X < ViewMinX || previous.Pos.X > ViewMaxX) {
                    continue;
                }

                var previousPos = Vector2.Clamp(previous.Pos, b1, b2);
                var nextPos = Vector2.Clamp(next.Pos, b1, b2);

                var previousPoint = GetRelativePoint(previousPos);
                var nextPoint = GetRelativePoint(nextPos);

                if (previous.Pos.X >= ViewMinX && previous.Pos.X <= ViewMaxX) {
                    points.Add(previousPoint);
                }

                var maxPoints = Math.Min(1000, nextPoint.X - previousPoint.X);
                var w = nextPos.X - previousPos.X;
                var d = w / maxPoints;
                var start = previous.Pos.X >= ViewMinX && previous.Pos.X <= ViewMaxX ? 1 : 0;
                var end = next.Pos.X >= ViewMinX && next.Pos.X <= ViewMaxX ? maxPoints - 1 : maxPoints;
                for (int k = start; k <= end; k++) {
                    var x = previousPos.X + k * d;

                    if (x + d < ViewMinX || x - d > ViewMaxX)
                        continue;

                    x = Math.Clamp(x, ViewMinX, ViewMaxX);
                    var p = Vector2.Clamp(new Vector2(x, GetValue(x)), b1, b2);

                    points.Add(GetRelativePoint(p));
                }
            }
            if (Anchors[^1].Pos.X >= ViewMinX && Anchors[^1].Pos.X <= ViewMaxX) {
                points.Add(GetRelativePoint(Vector2.Clamp(Anchors[^1].Pos, b1, b2)));
            }

            // Draw line
            var line = new Polyline {
                Points = new List<Point>(points), Stroke = Stroke, StrokeThickness = 2, IsHitTestVisible = false,
                StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round
            };
            mainCanvas.Children.Add(line);

            // Draw area under line
            var points2 = new List<Point>(points) {
                GetRelativePoint(Vector2.Clamp(new Vector2(Anchors[Anchors.Count - 1].Pos.X, VerticalAxis), b1, b2)),
                GetRelativePoint(Vector2.Clamp(new Vector2(Anchors[0].Pos.X, VerticalAxis), b1, b2))
            };

            var polygon = new Polygon {Points = points2, Fill = Fill, IsHitTestVisible = false};
            mainCanvas.Children.Add(polygon);

            // Return if we dont draw Anchors or if the graph is not user editable
            if (!drawAnchors || !UserEditable) {
                PruneStalePoints();
                return;
            }

            // Add tension Anchors
            foreach (var anchor in Anchors) {
                var next = anchor;
                var previous = anchor.PreviousAnchor;

                if (previous == null || Math.Abs(next.Pos.X - previous.Pos.X) < Precision.DoubleEpsilon) {
                    continue;
                }
                var x = (next.Pos.X + previous.Pos.X) / 2;

                var y = GetValue(x);
                anchor.TensionAnchor.Pos = new Vector2(x, y);

                RenderGraphPoint(anchor.TensionAnchor);
            }

            // Add Anchors
            foreach (var anchor in Anchors) {
                RenderGraphPoint(anchor);
            }

            PruneStalePoints();
        }

        private void RenderGraphPoint(GraphPointControl point) {
            if (point.Pos.X < ViewMinX || point.Pos.X > ViewMaxX ||
                point.Pos.Y < ViewMinY || point.Pos.Y > ViewMaxY) {
                return;
            }

            visiblePoints.Add(point);

            if (!mainCanvas.Children.Contains(point)) {
                point.ZIndex = 10;
                mainCanvas.Children.Add(point);
            }

            var p = GetRelativePoint(point.Pos);
            Canvas.SetLeft(point, p.X - point.Width / 2);
            Canvas.SetTop(point, p.Y - point.Height / 2);
        }

        private void PruneStalePoints() {
            for (int i = mainCanvas.Children.Count - 1; i >= 0; i--) {
                if (mainCanvas.Children[i] is GraphPointControl point && !visiblePoints.Contains(point) && !point.Dragging) {
                    mainCanvas.Children.RemoveAt(i);
                }
            }
        }

        public void MoveAnchorTo(Anchor anchor, Vector2 pos) {
            MoveAnchorTo(anchor, pos, KeyModifiers.None);
        }

        public void MoveAnchorTo(Anchor anchor, Vector2 pos, KeyModifiers modifiers) {
            var index = Anchors.IndexOf(anchor);
            var previous = Anchors.ElementAtOrDefault(index - 1);
            var next = Anchors.ElementAtOrDefault(index + 1);

            // Snap to nearest marker unless alt is held
            if (!modifiers.HasFlag(KeyModifiers.Alt)) {
                var allMarkers = markers.Concat(ExtraMarkers ?? new ObservableCollection<GraphMarker>()).ToList();

                if (MarkerSnappingHorizontal) {
                    GraphMarker nearestMarkerHorizontal = null;
                    double nearestDistance = double.PositiveInfinity;
                    foreach (var marker in allMarkers.Where(o => o.Orientation == Orientation.Vertical && o.Snappable)) {
                        var markerPos = GetValue(marker);
                        var dist = Math.Abs(pos.X - markerPos.X);
                        if (!(dist < nearestDistance)) continue;
                        nearestDistance = dist;
                        nearestMarkerHorizontal = marker;
                    }
                    if (nearestMarkerHorizontal != null && nearestDistance <= MarkerSnappingRangeHorizontal)
                        pos.X = GetValueX(nearestMarkerHorizontal.X);
                }
                if (MarkerSnappingVertical) {
                    GraphMarker nearestMarkerVertical = null;
                    double nearestDistance = double.PositiveInfinity;
                    foreach (var marker in allMarkers.Where(o => o.Orientation == Orientation.Horizontal && o.Snappable)) {
                        var markerPos = GetValue(marker);
                        var dist = Math.Abs(pos.Y - markerPos.Y);
                        if (!(dist < nearestDistance)) continue;
                        nearestDistance = dist;
                        nearestMarkerVertical = marker;
                    }
                    if (nearestMarkerVertical != null && nearestDistance <= MarkerSnappingRangeVertical)
                        pos.Y = GetValueY(nearestMarkerVertical.Y);
                }
            }

            // Clip the new position between the previous and the next anchor
            if (previous != null) {
                pos.X = Math.Max(pos.X, previous.Pos.X);
            }
            if (next != null) {
                pos.X = Math.Min(pos.X, next.Pos.X);
            }

            // Clip the new Y position between the bounds of the graph
            pos.Y = MathHelper.Clamp(pos.Y, MinY, MaxY);

            // Handle lockedness of start/end point
            if (previous == null) {
                if (StartPointLockedX) {
                    pos.X = anchor.Pos.X;
                }
                if (StartPointLockedY) {
                    pos.Y = anchor.Pos.Y;
                }
            } else if (next == null) {
                if (EndPointLockedX) {
                    pos.X = anchor.Pos.X;
                }
                if (EndPointLockedY) {
                    pos.Y = anchor.Pos.Y;
                }
            }

            anchor.Pos = pos;

            UpdateVisual();
        }

        private void UpdateMarkers() {
            foreach (var graphMarker in markers.Concat(ExtraMarkers ?? new ObservableCollection<GraphMarker>())) {
                graphMarker.Stroke = EdgesBrush;
                graphMarker.Width = Bounds.Width;
                graphMarker.Height = Bounds.Height;
                if (graphMarker.Orientation == Orientation.Horizontal) {
                    graphMarker.X = 0;
                    graphMarker.Y = GetRelativePointY(graphMarker.Value);
                } else {
                    graphMarker.X = GetRelativePointX(graphMarker.Value);
                    graphMarker.Y = 0;
                }
                graphMarker.InvalidateVisual();
            }
        }

        #region PointerEvents

        protected override void OnPointerEntered(PointerEventArgs e) {
            base.OnPointerEntered(e);

            if (drawAnchors) return;
            drawAnchors = true;
            UpdateVisual();
        }

        protected override void OnPointerExited(PointerEventArgs e) {
            base.OnPointerExited(e);

            if (e.Pointer.Captured is GraphPointControl) return;

            if (!drawAnchors) return;
            drawAnchors = false;
            UpdateVisual();
        }

        protected override void OnPointerWheelChanged(PointerWheelEventArgs e) {
            base.OnPointerWheelChanged(e);

            var zoomPoint = GetValue(e.GetPosition(this));

            if (zoomPoint.X < 0 || zoomPoint.Y < 0 || zoomPoint.X > MaxX || zoomPoint.Y > MaxY)
                return;

            var scale = Math.Pow(2, -e.Delta.Y / 2d);
            var scaleX = e.KeyModifiers.HasFlag(KeyModifiers.Control) ? 1 : scale;
            var scaleY = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? 1 : scale;

            var v1 = new Vector2(
                (ViewMinX - zoomPoint.X) * scaleX,
                (ViewMinY - zoomPoint.Y) * scaleY) + zoomPoint;
            var v2 = new Vector2(
                (ViewMaxX - zoomPoint.X) * scaleX,
                (ViewMaxY - zoomPoint.Y) * scaleY) + zoomPoint;

            var b1 = new Vector2(MinX, MinY);
            var b2 = new Vector2(MaxX, MaxY);

            v1 = Vector2.Clamp(v1, b1, b2);
            v2 = Vector2.Clamp(v2, b1, b2);

            ViewMinX = v1.X;
            ViewMinY = v1.Y;
            ViewMaxX = v2.X;
            ViewMaxY = v2.Y;

            RegenerateMarkers();

            e.Handled = true;
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e) {
            base.OnPointerPressed(e);

            var properties = e.GetCurrentPoint(this).Properties;

            if (properties.IsRightButtonPressed) {
                if (!UserEditable) return;

                var newAnchor = AddAnchor(GetValue(e.GetPosition(this)));
                newAnchor.SuppressNextContextMenu = true;
                newAnchor.BeginDrag(e.GetPosition(this));
                e.Pointer.Capture(newAnchor);
                e.Handled = true;
                return;
            }

            if (!properties.IsLeftButtonPressed) return;

            lastMousePoint = e.GetPosition(this);

            e.Pointer.Capture(this);
            isDragging = true;
            e.Handled = true;
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e) {
            base.OnPointerReleased(e);

            e.Pointer.Capture(null);
            isDragging = false;
            e.Handled = true;
        }

        protected override void OnPointerMoved(PointerEventArgs e) {
            base.OnPointerMoved(e);

            if (!isDragging) return;

            var properties = e.GetCurrentPoint(this).Properties;
            if (!properties.IsLeftButtonPressed && !properties.IsRightButtonPressed) {
                e.Pointer.Capture(null);
                isDragging = false;
                return;
            }

            var newMousePoint = e.GetPosition(this);
            var diff = lastMousePoint - newMousePoint;
            lastMousePoint = newMousePoint;

            var valueDiff = GetValueVector(new Point(diff.X, diff.Y));

            var v1 = new Vector2(ViewMinX, ViewMinY);
            var v2 = new Vector2(ViewMaxX, ViewMaxY);
            var b1 = new Vector2(MinX, MinY);
            var b2 = new Vector2(MaxX, MaxY);

            valueDiff = Vector2.Clamp(valueDiff, b1 - v1, b2 - v2);

            ViewMinX += valueDiff.X;
            ViewMinY += valueDiff.Y;
            ViewMaxX += valueDiff.X;
            ViewMaxY += valueDiff.Y;

            e.Handled = true;
        }

        #endregion
    }
}
