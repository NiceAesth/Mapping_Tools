using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Mapping_Tools.Classes;
using Mapping_Tools.Classes.MathUtil;
using Mapping_Tools.Classes.SystemTools;
using Mapping_Tools.Components.Graph.Interpolation;
using Mapping_Tools.Components.Graph.Interpolation.Interpolators;
using Material.Icons;
using Material.Icons.Avalonia;
using Newtonsoft.Json;

namespace Mapping_Tools.Components.Graph {
    [JsonObject(MemberSerialization.OptIn)]
    public class Anchor : GraphPointControl, IGraphAnchor {
        protected override double DefaultSize => 12;

        protected override double StrokeThickness => 1.5;

        public event EventHandler<AvaloniaPropertyChangedEventArgs> GraphStateChangedEvent;

        private MenuFlyout contextFlyout;
        private MenuItem deleteMenuItem;

        public static readonly StyledProperty<Vector2> PosProperty =
            AvaloniaProperty.Register<Anchor, Vector2>(nameof(Pos), Vector2.Zero);

        /// <summary>
        /// Ranges from (0,0) bottom left to (1,1) top right
        /// </summary>
        [JsonProperty]
        public override Vector2 Pos {
            get => GetValue(PosProperty);
            set => SetValue(PosProperty, value);
        }

        public static readonly StyledProperty<TensionAnchor> TensionAnchorProperty =
            AvaloniaProperty.Register<Anchor, TensionAnchor>(nameof(TensionAnchor));

        public TensionAnchor TensionAnchor {
            get => GetValue(TensionAnchorProperty);
            set => SetValue(TensionAnchorProperty, value);
        }

        public static readonly StyledProperty<IGraphInterpolator> InterpolatorProperty =
            AvaloniaProperty.Register<Anchor, IGraphInterpolator>(nameof(Interpolator));

        [JsonProperty]
        public IGraphInterpolator Interpolator {
            get => GetValue(InterpolatorProperty);
            set => SetValue(InterpolatorProperty, value);
        }

        public static readonly StyledProperty<IBrush> StrokeProperty =
            AvaloniaProperty.Register<Anchor, IBrush>(nameof(Stroke));

        public override IBrush Stroke {
            get => GetValue(StrokeProperty);
            set => SetValue(StrokeProperty, value);
        }

        public static readonly StyledProperty<IBrush> FillProperty =
            AvaloniaProperty.Register<Anchor, IBrush>(nameof(Fill));

        public override IBrush Fill {
            get => GetValue(FillProperty);
            set => SetValue(FillProperty, value);
        }

        public static readonly StyledProperty<double> TensionProperty =
            AvaloniaProperty.Register<Anchor, double>(nameof(Tension));

        [JsonProperty]
        public override double Tension {
            get => GetValue(TensionProperty);
            set => SetValue(TensionProperty, value);
        }

        public static readonly StyledProperty<Anchor> PreviousAnchorProperty =
            AvaloniaProperty.Register<Anchor, Anchor>(nameof(PreviousAnchor));

        public Anchor PreviousAnchor {
            get => GetValue(PreviousAnchorProperty);
            set => SetValue(PreviousAnchorProperty, value);
        }

        public static readonly StyledProperty<Anchor> NextAnchorProperty =
            AvaloniaProperty.Register<Anchor, Anchor>(nameof(NextAnchor));

        public Anchor NextAnchor {
            get => GetValue(NextAnchorProperty);
            set => SetValue(NextAnchorProperty, value);
        }

        static Anchor() {
            PosProperty.Changed.AddClassHandler<Anchor>((a, e) => a.GraphStateChangedEvent?.Invoke(a, e));
            TensionProperty.Changed.AddClassHandler<Anchor>((a, e) => {
                if (a.TensionAnchor != null) {
                    a.TensionAnchor.Tension = (double) e.NewValue;
                }
                if (a.Interpolator != null) {
                    a.Interpolator.P = (double) e.NewValue;
                }
                a.GraphStateChangedEvent?.Invoke(a, e);
            });
            InterpolatorProperty.Changed.AddClassHandler<Anchor>((a, e) => {
                if (e.NewValue is null) return;
                a.UpdateInterpolatorStuff();
                a.GraphStateChangedEvent?.Invoke(a, e);
            });
            StrokeProperty.Changed.AddClassHandler<Anchor>((a, _) => a.InvalidateVisual());
            FillProperty.Changed.AddClassHandler<Anchor>((a, _) => a.InvalidateVisual());
        }

        public Anchor(Graph parent, Vector2 pos) : this(parent, pos, null) { }

        public Anchor(Graph parent, Vector2 pos, IGraphInterpolator interpolator) : this(parent, pos, interpolator, null) { }

        [JsonConstructor]
        public Anchor(Graph parent, Vector2 pos, IGraphInterpolator interpolator, TensionAnchor tensionAnchor) : base(parent) {
            Cursor = new Cursor(StandardCursorType.Cross);
            PopulateContextMenu();
            Pos = pos;
            TensionAnchor = tensionAnchor ?? new TensionAnchor(Graph, pos, this);
            TensionAnchor.ParentAnchor = this;
            TensionAnchor.Graph = Graph;
            Interpolator = interpolator ?? new SingleCurveInterpolator();
            if (Interpolator is CustomInterpolator c) {
                Tension = c.P;
            }
            Stroke = parent?.AnchorStroke;
            Fill = parent?.AnchorFill;
        }

        public AnchorState GetAnchorState() {
            return new AnchorState {Interpolator = Interpolator, Pos = Pos, Tension = Tension};
        }

        public void SetAnchorState(AnchorState anchorState) {
            Pos = anchorState.Pos;
            Interpolator = anchorState.Interpolator;
            Tension = anchorState.Tension;
        }

        public override void EnableDragging() {
            base.EnableDragging();

            SizeMultiplier = 1.25;
        }

        public override void DisableDragging() {
            base.DisableDragging();

            SizeMultiplier = 1;
        }

        protected override void OnDrag(Vector2 drag, PointerEventArgs e) {
            if (Graph == null) return;

            // Shift makes it move horizontally
            if (e.KeyModifiers.HasFlag(global::Avalonia.Input.KeyModifiers.Shift)) {
                drag.Y = 0;
            }
            // Ctrl makes it move vertically
            if (e.KeyModifiers.HasFlag(global::Avalonia.Input.KeyModifiers.Control)) {
                drag.X = 0;
            }

            var movement = Graph.GetValueVector(new Point(drag.X, drag.Y));
            Graph.MoveAnchorTo(this, Pos + movement, e.KeyModifiers);
        }

        /// <summary>
        /// Set this to prevent the context menu from opening on the next pointer release.
        /// Used when this anchor was just created by a right click on the graph.
        /// </summary>
        public bool SuppressNextContextMenu { get; set; }

        protected override void OnRightButtonDown(PointerPressedEventArgs e) {
            if (Graph == null) return;

            if (e.KeyModifiers.HasFlag(global::Avalonia.Input.KeyModifiers.Shift)) {
                // Delete this anchor
                Graph.RemoveAnchor(this);

                SuppressNextContextMenu = true;
                e.Handled = true;
            }
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e) {
            var wasRightButton = e.InitialPressMouseButton == MouseButton.Right;

            base.OnPointerReleased(e);

            if (!wasRightButton) return;

            if (SuppressNextContextMenu) {
                SuppressNextContextMenu = false;
                return;
            }

            ShowContextMenu();
        }

        private void ShowContextMenu() {
            if (Graph == null || contextFlyout == null) return;

            if (deleteMenuItem != null) {
                deleteMenuItem.IsEnabled = !Graph.IsEdgeAnchor(this);
            }

            if (PreviousAnchor == null) {
                foreach (var item in contextFlyout.Items) {
                    if (item is not MenuItem menuItem || menuItem.Tag is not Type) continue;
                    menuItem.IsEnabled = false;
                    menuItem.Icon = null;
                }
            }

            contextFlyout.ShowAt(this);
        }

        private void PopulateContextMenu() {
            contextFlyout = new MenuFlyout();

            deleteMenuItem = new MenuItem {Header = "Delete"};
            deleteMenuItem.Click += (_, _) => Graph?.RemoveAnchor(this);
            contextFlyout.Items.Add(deleteMenuItem);
            contextFlyout.Items.Add(new Separator());

            foreach (var interpolator in InterpolatorHelper.GetInterpolators()) {
                var name = InterpolatorHelper.GetName(interpolator);
                var menuItem = new MenuItem {
                    Header = name,
                    Icon = new MaterialIcon {Kind = MaterialIconKind.RadioboxBlank},
                    Tag = interpolator
                };
                menuItem.Click += MenuItem_OnClick;
                contextFlyout.Items.Add(menuItem);
            }

            contextFlyout.Items.Add(new Separator());

            var typeInMenuItem = new MenuItem {Header = "Type in value..."};
            typeInMenuItem.Click += TypeInMenuItem_OnClick;
            contextFlyout.Items.Add(typeInMenuItem);
        }

        private void MenuItem_OnClick(object sender, Avalonia.Interactivity.RoutedEventArgs e) {
            if (sender is MenuItem menu && menu.Tag is Type interpolator) {
                SetInterpolator(interpolator);
            }
        }

        private void SetInterpolator(Type type) {
            Interpolator = InterpolatorHelper.GetInterpolator(type);
        }

        private void UpdateInterpolatorStuff() {
            var type = Interpolator.GetType();

            if (contextFlyout != null) {
                foreach (var item in contextFlyout.Items) {
                    if (item is MenuItem mi && mi.Icon != null && mi.Tag is Type interpolator) {
                        mi.Icon = new MaterialIcon {
                            Kind = interpolator == type ? MaterialIconKind.RadioboxMarked : MaterialIconKind.RadioboxBlank
                        };
                    }
                }
            }

            if (Graph == null) return;
            Graph.LastInterpolationSet = type;
            Graph.UpdateVisual();
        }

        private async void TypeInMenuItem_OnClick(object sender, Avalonia.Interactivity.RoutedEventArgs e) {
            try {
                var (accepted, text) = await TypeValueDialog.ShowDialogAsync(Pos.Y);

                if (!accepted) return;

                if (TypeConverters.TryParseDouble(text, out double value)) {
                    Pos = new Vector2(Pos.X, value);
                }
                Graph?.UpdateVisual();
            } catch (Exception ex) {
                ex.Show();
            }
        }
    }
}
