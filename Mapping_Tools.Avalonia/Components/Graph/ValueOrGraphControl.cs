using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using Mapping_Tools.Classes;
using Mapping_Tools.Classes.MathUtil;
using Mapping_Tools.Components.Domain;
using Mapping_Tools.Components.Graph.Markers;

namespace Mapping_Tools.Components.Graph {
    /// <summary>
    /// A text box which shows a <see cref="GraphState"/> as a value or an anchor list,
    /// with a button which opens a graph editor for the same <see cref="GraphState"/>.
    /// </summary>
    public class ValueOrGraphControl : UserControl {
        public static readonly StyledProperty<GraphState> GraphStateProperty =
            AvaloniaProperty.Register<ValueOrGraphControl, GraphState>(nameof(GraphState),
                defaultBindingMode: BindingMode.TwoWay);

        public GraphState GraphState {
            get => GetValue(GraphStateProperty);
            set => SetValue(GraphStateProperty, value);
        }

        public ValueOrGraphControl() {
            MaxHeight = 30;

            var textBox = new TextBox {
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            textBox.Bind(TextBox.TextProperty, new Binding(nameof(GraphState)) {
                Source = this,
                Mode = BindingMode.TwoWay,
                Converter = new GraphStateToStringConverter(),
                UpdateSourceTrigger = UpdateSourceTrigger.LostFocus
            });

            var button = new Button {
                Content = "...",
                Margin = new Thickness(8, 0, 0, 0)
            };
            button.Click += async (_, _) => {
                try {
                    await OpenGraphEditor();
                } catch (Exception ex) {
                    ex.Show();
                }
            };

            var grid = new Grid {ColumnDefinitions = new ColumnDefinitions("*,Auto")};
            grid.Children.Add(textBox);
            Grid.SetColumn(button, 1);
            grid.Children.Add(button);

            Content = grid;
        }

        public static GraphState CreateDefaultGraphState() {
            return new GraphState {
                MinX = 0,
                MinY = 0,
                MaxX = 1,
                MaxY = 1,
                Anchors = new List<AnchorState> {
                    new() {Pos = new Vector2(0, 0)},
                    new() {Pos = new Vector2(1, 1)}
                }
            };
        }

        private async Task OpenGraphEditor() {
            var owner = MainWindow.AppWindow;
            if (owner is not {IsVisible: true}) return;

            var graph = new Graph {
                MinMarkerSpacing = 20,
                Width = 460,
                Height = 300,
                Margin = new Thickness(66, 43, 66, 43)
            };
            graph.SetBrush(new SolidColorBrush(Color.FromArgb(255, 0, 255, 255)));
            graph.SetGraphState(GraphState ?? CreateDefaultGraphState());
            graph.VerticalMarkerGenerator = new DoubleMarkerGenerator(0, 1 / 4d);
            graph.HorizontalMarkerGenerator = new DoubleMarkerGenerator(0, 1 / 4d);

            var window = new Window {
                Title = "Edit graph",
                Width = 620,
                Height = 460,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };

            var okButton = new Button {Content = "OK", MinWidth = 80, IsDefault = true, Margin = new Thickness(8, 0, 0, 0)};
            okButton.Click += (_, _) => window.Close(true);
            var cancelButton = new Button {Content = "CANCEL", MinWidth = 80, IsCancel = true};
            cancelButton.Click += (_, _) => window.Close(false);

            var buttonPanel = new StackPanel {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(8),
                Children = {cancelButton, okButton}
            };

            var grid = new Grid {RowDefinitions = new RowDefinitions("*,Auto")};
            grid.Children.Add(graph);
            Grid.SetRow(buttonPanel, 1);
            grid.Children.Add(buttonPanel);
            window.Content = grid;

            var result = await window.ShowDialog<bool?>(owner);

            if (result == true) {
                GraphState = graph.GetGraphState();
            }
        }
    }
}
