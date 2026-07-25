using System;
using System.Reflection;
using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using Mapping_Tools.Classes.MathUtil;
using Mapping_Tools.Components.Graph.Interpolation;
using Newtonsoft.Json;

namespace Mapping_Tools.Components.Graph {
    [JsonObject(MemberSerialization.OptIn)]
    public class TensionAnchor : GraphPointControl {
        protected override double DefaultSize => 7;

        protected override double StrokeThickness => 1.4;

        public static readonly StyledProperty<Vector2> PosProperty =
            AvaloniaProperty.Register<TensionAnchor, Vector2>(nameof(Pos), Vector2.Zero);

        /// <summary>
        /// Ranges from (0,0) bottom left to (1,1) top right
        /// </summary>
        [JsonProperty]
        public override Vector2 Pos {
            get => GetValue(PosProperty);
            set => SetValue(PosProperty, value);
        }

        public static readonly StyledProperty<Anchor> ParentAnchorProperty =
            AvaloniaProperty.Register<TensionAnchor, Anchor>(nameof(ParentAnchor));

        public Anchor ParentAnchor {
            get => GetValue(ParentAnchorProperty);
            set => SetValue(ParentAnchorProperty, value);
        }

        public static readonly StyledProperty<IBrush> StrokeProperty =
            AvaloniaProperty.Register<TensionAnchor, IBrush>(nameof(Stroke));

        public override IBrush Stroke {
            get => GetValue(StrokeProperty);
            set => SetValue(StrokeProperty, value);
        }

        public static readonly StyledProperty<IBrush> FillProperty =
            AvaloniaProperty.Register<TensionAnchor, IBrush>(nameof(Fill));

        public override IBrush Fill {
            get => GetValue(FillProperty);
            set => SetValue(FillProperty, value);
        }

        public static readonly StyledProperty<double> TensionProperty =
            AvaloniaProperty.Register<TensionAnchor, double>(nameof(Tension));

        public override double Tension {
            get => GetValue(TensionProperty);
            set => SetValue(TensionProperty, value);
        }

        static TensionAnchor() {
            TensionProperty.Changed.AddClassHandler<TensionAnchor>((a, e) => {
                if (a.ParentAnchor != null) {
                    a.ParentAnchor.Tension = (double) e.NewValue;
                }
            });
            StrokeProperty.Changed.AddClassHandler<TensionAnchor>((a, _) => a.InvalidateVisual());
            FillProperty.Changed.AddClassHandler<TensionAnchor>((a, _) => a.InvalidateVisual());
        }

        [JsonConstructor]
        public TensionAnchor(Graph parent, Vector2 pos, Anchor parentAnchor) : base(parent) {
            SetCursor();
            Pos = pos;
            ParentAnchor = parentAnchor;
            Stroke = parent?.TensionAnchorStroke;
            Fill = parent?.TensionAnchorFill;
        }

        private void SetCursor() {
            Cursor = new Cursor(StandardCursorType.SizeNorthSouth);
        }

        public override void Render(DrawingContext context) {
            var w = Bounds.Width;
            var h = Bounds.Height;
            if (w <= 0 || h <= 0) return;

            var pen = Stroke != null ? new Pen(Stroke, StrokeThickness) : null;
            var fill = IsDragging ? Stroke : Fill;
            var center = new Point(w / 2, h / 2);
            context.DrawEllipse(fill, pen, center, w / 2 - StrokeThickness / 2, h / 2 - StrokeThickness / 2);
        }

        public override void EnableDragging() {
            base.EnableDragging();

            InvalidateVisual();
            Graph?.UpdateVisual();
        }

        public override void DisableDragging() {
            base.DisableDragging();

            SizeMultiplier = 1;
            InvalidateVisual();
            Graph?.UpdateVisual();
        }

        protected override void OnDrag(Vector2 drag, PointerEventArgs e) {
            var verticalDrag = drag.Y;

            // Ctrl on tension point makes it more precise
            if (e.KeyModifiers.HasFlag(KeyModifiers.Control)) {
                verticalDrag /= 10;
            }

            if (ParentAnchor?.PreviousAnchor != null &&
                ParentAnchor.Interpolator.GetType().GetCustomAttribute<VerticalMirrorInterpolatorAttribute>() != null &&
                ParentAnchor.Pos.Y < ParentAnchor.PreviousAnchor.Pos.Y) {
                verticalDrag = -verticalDrag;
            }

            SetTension(Tension - verticalDrag / 200);
        }

        protected override void OnRightButtonDown(PointerPressedEventArgs e) {
            ResetTension();
            Graph?.UpdateVisual();

            e.Handled = true;
        }

        public override void SetTension(double tension) {
            Tension = tension;

            if (IsDragging) {
                SizeMultiplier = Math.Pow(1.5, Math.Abs(MathHelper.Clamp(Tension, -1, 1)) * 2 - 1);
            } else {
                Graph?.UpdateVisual();
            }
        }
    }
}
