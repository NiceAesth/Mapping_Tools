using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Mapping_Tools.Classes.MathUtil;
using Newtonsoft.Json;

namespace Mapping_Tools.Components.Graph {
    public abstract class GraphPointControl : Control {
        protected bool IsDragging;

        public bool Dragging => IsDragging;

        protected Point LastMousePoint;

        protected abstract double DefaultSize { get; }

        protected double Size => DefaultSize * SizeMultiplier;

        private double sizeMultiplier;

        protected double SizeMultiplier {
            get => sizeMultiplier;
            set {
                if (Math.Abs(sizeMultiplier - value) < Precision.DoubleEpsilon) return;
                sizeMultiplier = value;
                SetSize(Size);
            }
        }

        public static readonly StyledProperty<Graph> GraphProperty =
            AvaloniaProperty.Register<GraphPointControl, Graph>(nameof(Graph));

        [JsonIgnore]
        public Graph Graph {
            get => GetValue(GraphProperty);
            set => SetValue(GraphProperty, value);
        }

        public abstract Vector2 Pos { get; set; }

        /// <summary>
        /// Goes from -1 to 1
        /// </summary>
        public abstract double Tension { get; set; }

        public abstract IBrush Stroke { get; set; }

        public abstract IBrush Fill { get; set; }

        protected abstract double StrokeThickness { get; }

        protected GraphPointControl(Graph parent) {
            SizeMultiplier = 1;
            Graph = parent;
        }

        private void SetSize(double size) {
            Width = size;
            Height = size;
            Graph?.UpdateVisual();
        }

        public override void Render(DrawingContext context) {
            base.Render(context);

            var w = Bounds.Width;
            var h = Bounds.Height;
            if (w <= 0 || h <= 0) return;

            var pen = Stroke != null ? new Pen(Stroke, StrokeThickness) : null;
            var center = new Point(w / 2, h / 2);
            context.DrawEllipse(Fill, pen, center, w / 2 - StrokeThickness / 2, h / 2 - StrokeThickness / 2);
        }

        public virtual void EnableDragging() {
            IsDragging = true;
        }

        public void BeginDrag(Point graphPosition) {
            LastMousePoint = graphPosition;
            EnableDragging();
        }

        public virtual void DisableDragging() {
            IsDragging = false;
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e) {
            base.OnPointerPressed(e);

            var point = e.GetCurrentPoint(this);

            if (point.Properties.IsRightButtonPressed) {
                OnRightButtonDown(e);
                e.Handled = true;
                return;
            }

            if (!point.Properties.IsLeftButtonPressed) return;

            LastMousePoint = Graph != null ? e.GetPosition(Graph) : e.GetPosition(this);

            e.Pointer.Capture(this);
            EnableDragging();
            e.Handled = true;
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e) {
            base.OnPointerReleased(e);

            e.Pointer.Capture(null);
            DisableDragging();
            e.Handled = true;
        }

        protected override void OnPointerMoved(PointerEventArgs e) {
            base.OnPointerMoved(e);

            if (!IsDragging) return;

            var properties = e.GetCurrentPoint(this).Properties;
            if (!properties.IsLeftButtonPressed && !properties.IsRightButtonPressed) {
                e.Pointer.Capture(null);
                DisableDragging();
                return;
            }

            if (Graph == null) return;

            var newMousePoint = e.GetPosition(Graph);
            var diff = newMousePoint - LastMousePoint;
            LastMousePoint = newMousePoint;

            OnDrag(new Vector2(diff.X, diff.Y), e);

            e.Handled = true;
        }

        protected abstract void OnDrag(Vector2 drag, PointerEventArgs e);

        protected virtual void OnRightButtonDown(PointerPressedEventArgs e) { }

        public void ResetTension() {
            SetTension(0);
        }

        public virtual void SetTension(double tension) {
            Tension = tension;

            Graph?.UpdateVisual();
        }
    }
}
