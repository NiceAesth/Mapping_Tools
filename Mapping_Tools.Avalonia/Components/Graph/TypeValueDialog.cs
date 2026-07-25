using System.Globalization;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Mapping_Tools.Components.Graph {
    public class TypeValueDialog : Window {
        public TextBox ValueBox { get; }

        public TypeValueDialog(double initialValue = 0) {
            Title = "Type in value";
            Width = 300;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            CanResize = false;

            ValueBox = new TextBox {
                Text = initialValue.ToString(CultureInfo.InvariantCulture),
                FontSize = 18
            };

            var acceptButton = new Button {Content = "ACCEPT", MinWidth = 80, IsDefault = true};
            acceptButton.Click += (_, _) => Close(true);
            var cancelButton = new Button {Content = "CANCEL", MinWidth = 80, IsCancel = true, Margin = new Thickness(8, 0, 0, 0)};
            cancelButton.Click += (_, _) => Close(false);

            var buttonPanel = new StackPanel {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 16, 0, 0),
                Children = {acceptButton, cancelButton}
            };

            var grid = new Grid {
                Margin = new Thickness(16),
                RowDefinitions = new RowDefinitions("Auto,Auto")
            };
            grid.Children.Add(ValueBox);
            Grid.SetRow(buttonPanel, 1);
            grid.Children.Add(buttonPanel);

            Content = grid;

            Opened += (_, _) => {
                ValueBox.Focus();
                ValueBox.SelectAll();
            };
        }

        public static async Task<(bool, string)> ShowDialogAsync(double initialValue) {
            var owner = MainWindow.AppWindow;
            if (owner is not {IsVisible: true}) {
                return (false, null);
            }

            var dialog = new TypeValueDialog(initialValue);
            var result = await dialog.ShowDialog<bool?>(owner);
            return (result == true, dialog.ValueBox.Text);
        }
    }
}
