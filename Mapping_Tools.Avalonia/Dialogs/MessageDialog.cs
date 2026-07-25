using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Mapping_Tools.Classes.SystemTools;

namespace Mapping_Tools.Dialogs {
    public enum MessageDialogButtons {
        Ok,
        OkCancel,
        YesNo,
        YesNoCancel
    }

    public class MessageDialog : Window {
        private MessageDialog(string message, string caption, MessageDialogButtons buttons) {
            Title = caption;
            Width = 500;
            MaxHeight = 600;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            CanResize = false;

            var buttonPanel = new StackPanel {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Spacing = 8
            };

            switch (buttons) {
                case MessageDialogButtons.Ok:
                    buttonPanel.Children.Add(CreateButton("OK", CoreMessageResult.OK, true));
                    break;
                case MessageDialogButtons.OkCancel:
                    buttonPanel.Children.Add(CreateButton("OK", CoreMessageResult.OK, true));
                    buttonPanel.Children.Add(CreateButton("Cancel", CoreMessageResult.Cancel));
                    break;
                case MessageDialogButtons.YesNo:
                    buttonPanel.Children.Add(CreateButton("Yes", CoreMessageResult.Yes, true));
                    buttonPanel.Children.Add(CreateButton("No", CoreMessageResult.No));
                    break;
                case MessageDialogButtons.YesNoCancel:
                    buttonPanel.Children.Add(CreateButton("Yes", CoreMessageResult.Yes, true));
                    buttonPanel.Children.Add(CreateButton("No", CoreMessageResult.No));
                    buttonPanel.Children.Add(CreateButton("Cancel", CoreMessageResult.Cancel));
                    break;
            }

            Content = new Grid {
                Margin = new Thickness(16),
                RowDefinitions = new RowDefinitions("*,Auto"),
                Children = {
                    new ScrollViewer {
                        MaxHeight = 450,
                        Content = new SelectableTextBlock {
                            Text = message,
                            TextWrapping = Avalonia.Media.TextWrapping.Wrap
                        }
                    },
                    WithRow(buttonPanel, 1)
                }
            };
        }

        private static Control WithRow(Control control, int row) {
            Grid.SetRow(control, row);
            return control;
        }

        private Button CreateButton(string text, CoreMessageResult result, bool isDefault = false) {
            var button = new Button {
                Content = text,
                MinWidth = 80,
                Margin = new Thickness(0, 16, 0, 0),
                IsDefault = isDefault
            };
            button.Click += (_, _) => Close(result);
            return button;
        }

        public static CoreMessageResult Show(string message, string caption, MessageDialogButtons buttons = MessageDialogButtons.Ok) {
            return UiThreadHelper.RunSync(() => ShowAsync(message, caption, buttons));
        }

        public static async Task<CoreMessageResult> ShowAsync(string message, string caption, MessageDialogButtons buttons = MessageDialogButtons.Ok) {
            var owner = MainWindow.AppWindow;
            if (owner is not { IsVisible: true }) {
                Console.Error.WriteLine($"{caption}: {message}");
                CoreMessages.QueueMessage($"{caption}: {message}");
                return buttons switch {
                    MessageDialogButtons.Ok => CoreMessageResult.OK,
                    MessageDialogButtons.OkCancel => CoreMessageResult.OK,
                    MessageDialogButtons.YesNo => CoreMessageResult.No,
                    _ => CoreMessageResult.Cancel
                };
            }

            var dialog = new MessageDialog(message, caption, buttons);
            return await dialog.ShowDialog<CoreMessageResult>(owner);
        }
    }
}
