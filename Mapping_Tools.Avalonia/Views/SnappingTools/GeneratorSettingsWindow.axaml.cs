using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Material.Icons;
using Material.Icons.Avalonia;
using Mapping_Tools.Classes;
using Mapping_Tools.Classes.Tools.SnappingTools.DataStructure.RelevantObjectGenerators;
using Mapping_Tools.Classes.Tools.SnappingTools.DataStructure.RelevantObjectGenerators.GeneratorInputSelection;
using Mapping_Tools.Components.Domain;

namespace Mapping_Tools.Views.SnappingTools {
    public partial class GeneratorSettingsWindow : Window {
        protected GeneratorSettings OriginalSettings;

        private static IEnumerable<Type> SettingsTypes => new[] { typeof(bool), typeof(double), typeof(string), typeof(SelectionPredicateCollection) };

        public GeneratorSettingsWindow() : this(null) { }

        public GeneratorSettingsWindow(GeneratorSettings settings) {
            InitializeComponent();

            if (settings == null) return;

            OriginalSettings = settings;
            DataContext = settings.Clone();

            PopulateSettings(DataContext);
        }

        private void PopulateSettings(object settings) {
            var type = settings.GetType();
            if (type.BaseType == typeof(GeneratorSettings)) {
                var sharedProperties = type.BaseType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
                var uniqueProperties = type.GetProperties(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public);

                CreateCard(sharedProperties, settings);
                CreateCard(uniqueProperties, settings);
            } else {
                var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);

                CreateCard(properties, settings);
            }
        }

        private void CreateCard(IReadOnlyCollection<PropertyInfo> props, object settings) {
            if (props.Count == 0) return;

            var panel = new StackPanel();
            var card = new Border {
                Margin = new Thickness(0, 0, 0, 10),
                Padding = new Thickness(10),
                CornerRadius = new CornerRadius(4),
                Background = this.FindResource("MaterialCardBackgroundBrush") as Avalonia.Media.IBrush,
                Child = panel
            };

            foreach (var prop in props) {
                var e = GetSettingControl(prop, settings);
                if (e != null)
                    panel.Children.Add(e);
            }

            Panel.Children.Add(card);
        }

        private StackPanel GetSettingControl(PropertyInfo prop, object settings) {
            if (!prop.CanWrite || !prop.CanRead) return null;
            if (!SettingsTypes.Contains(prop.PropertyType)) return null;

            var value = prop.GetValue(settings);
            if (value == null) return null;

            var horizontalPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10), Spacing = 6 };

            var name = new TextBlock { Width = 150, VerticalAlignment = VerticalAlignment.Center };
            if (prop.GetCustomAttribute(typeof(DisplayNameAttribute)) is DisplayNameAttribute n) {
                name.Text = n.DisplayName;
            } else {
                name.Text = prop.Name;
            }
            if (prop.GetCustomAttribute(typeof(DescriptionAttribute)) is DescriptionAttribute d) {
                ToolTip.SetTip(name, d.Description);
            }
            horizontalPanel.Children.Add(name);

            switch (value) {
                case bool:
                    var toggleButton = new ToggleSwitch { Cursor = new Cursor(StandardCursorType.Hand), OnContent = "", OffContent = "" };
                    toggleButton.Bind(ToggleButton.IsCheckedProperty, new Binding(prop.Name) { Source = settings, Mode = BindingMode.TwoWay });
                    horizontalPanel.Children.Add(toggleButton);
                    break;
                case double:
                    var doubleTextBox = new TextBox { Width = 100 };
                    doubleTextBox.Bind(TextBox.TextProperty, new Binding(prop.Name) {
                        Source = settings,
                        Mode = BindingMode.TwoWay,
                        Converter = new SnappingToolsDoubleToStringConverter()
                    });
                    horizontalPanel.Children.Add(doubleTextBox);
                    break;
                case string:
                    var stringTextBox = new TextBox { Width = 100 };
                    stringTextBox.Bind(TextBox.TextProperty, new Binding(prop.Name) { Source = settings, Mode = BindingMode.TwoWay });
                    horizontalPanel.Children.Add(stringTextBox);
                    break;
                case SelectionPredicateCollection c:
                    var list = new ListBox {
                        Width = 300,
                        MaxHeight = 200,
                        SelectionMode = SelectionMode.Multiple,
                        ItemsSource = c.Predicates
                    };

                    if (Resources.TryGetResource("SelectionPredicateTemplate", null, out var template) && template is IDataTemplate dataTemplate) {
                        list.ItemTemplate = dataTemplate;
                    }

                    var duplicateItem = new MenuItem {
                        Header = "Duplicate",
                        Command = new CommandImplementation(_ => {
                            var itemsToDupe = list.SelectedItems?.OfType<SelectionPredicate>().ToArray() ?? Array.Empty<SelectionPredicate>();
                            foreach (var listSelectedItem in itemsToDupe) {
                                c.Predicates.Insert(c.Predicates.IndexOf(listSelectedItem) + 1, (SelectionPredicate)listSelectedItem.Clone());
                            }
                        })
                    };
                    ToolTip.SetTip(duplicateItem, "Duplicate selected predicates.");

                    var removeItem = new MenuItem {
                        Header = "Remove",
                        Command = new CommandImplementation(_ => {
                            var selected = list.SelectedItems?.OfType<SelectionPredicate>().ToList() ?? new List<SelectionPredicate>();
                            c.Predicates.RemoveAll(o => selected.Contains(o));
                        })
                    };
                    ToolTip.SetTip(removeItem, "Remove all selected predicates.");

                    list.ContextMenu = new ContextMenu { ItemsSource = new[] { duplicateItem, removeItem } };

                    var addButton = new Button {
                        Width = 40,
                        Height = 40,
                        CornerRadius = new CornerRadius(20),
                        Padding = new Thickness(0),
                        VerticalAlignment = VerticalAlignment.Bottom,
                        Content = new MaterialIcon { Kind = MaterialIconKind.Plus, Width = 24, Height = 24 },
                        Command = new CommandImplementation(_ => c.Predicates.Add(new SelectionPredicate()))
                    };
                    ToolTip.SetTip(addButton, "Add a new selection predicate.");

                    var removeButton = new Button {
                        Width = 40,
                        Height = 40,
                        CornerRadius = new CornerRadius(20),
                        Padding = new Thickness(0),
                        VerticalAlignment = VerticalAlignment.Bottom,
                        Content = new MaterialIcon { Kind = MaterialIconKind.Minus, Width = 24, Height = 24 },
                        Command = new CommandImplementation(_ => {
                            var selected = list.SelectedItems?.OfType<SelectionPredicate>().ToList() ?? new List<SelectionPredicate>();
                            if (selected.Count == 0 && c.Predicates.Count > 0) {
                                c.Predicates.RemoveAt(c.Predicates.Count - 1);
                                return;
                            }
                            c.Predicates.RemoveAll(o => selected.Contains(o));
                        })
                    };
                    ToolTip.SetTip(removeButton, "Remove all selected predicates or the last predicate if nothing is selected.");

                    horizontalPanel.Children.Add(list);
                    horizontalPanel.Children.Add(addButton);
                    horizontalPanel.Children.Add(removeButton);
                    break;
            }

            return horizontalPanel;
        }

        private void ApplyButton_Click(object sender, RoutedEventArgs e) {
            ((GeneratorSettings)DataContext).CopyTo(OriginalSettings);
            Close(true);
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e) {
            Close(false);
        }
    }
}
