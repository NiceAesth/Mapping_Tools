using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Material.Styles.Controls;
using Mapping_Tools.Classes;
using Mapping_Tools.Classes.Exceptions;
using Mapping_Tools.Classes.MathUtil;
using Mapping_Tools.Classes.SystemTools;
using Mapping_Tools.Classes.ToolHelpers;
using Mapping_Tools.Dialogs;
using Mapping_Tools.Viewmodels;
using Mapping_Tools.Views;

namespace Mapping_Tools {
    public partial class MainWindow : Window {
        private bool autoSave = true;
        private bool snackbarReady;
        private readonly List<string> pendingSnackbarMessages = new();

        private MainWindowVm ViewModel => (MainWindowVm)DataContext;

        public ViewCollection Views => ViewModel.Views;

        public HotkeyManager HotkeyManager;

        public static MainWindow AppWindow { get; set; }
        public static string AppCommon { get; set; }
        public static string AppDataPath { get; set; }
        public static string ExportPath { get; set; }
        public static HttpClient HttpClient { get; set; }

        public delegate void CurrentBeatmapUpdateHandler(object sender, string currentBeatmaps);

        public event CurrentBeatmapUpdateHandler OnUpdateCurrentBeatmap;

        public void UpdateCurrentBeatmap(string currentBeatmaps) {
            OnUpdateCurrentBeatmap?.Invoke(this, currentBeatmaps);
        }

        public MainWindow() {
            try {
                AppWindow = this;
                AppCommon = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                AppDataPath = Path.Combine(AppCommon, "Mapping Tools");
                ExportPath = Path.Combine(AppDataPath, "Exports");
                CorePaths.AppCommon = AppCommon;
                CorePaths.AppDataPath = AppDataPath;
                CorePaths.ExportPath = ExportPath;
                CoreMessages.ShowError = (message, caption) => MessageDialog.Show(message, caption);
                CoreMessages.ShowWarning = (message, caption) => MessageDialog.Show(message, caption);
                CoreMessages.ShowInfo = (message, caption) => MessageDialog.Show(message, caption);
                CoreMessages.ShowOkCancel = (message, caption) => MessageDialog.Show(message, caption, MessageDialogButtons.OkCancel);
                CoreMessages.ShowYesNo = (message, caption) => MessageDialog.Show(message, caption, MessageDialogButtons.YesNo);
                CoreMessages.ShowYesNoCancel = (message, caption) => MessageDialog.Show(message, caption, MessageDialogButtons.YesNoCancel);
                CoreMessages.QueueMessage = QueueSnackbarMessage;
                CoreDialogs.SaveProjectDialog = IOHelper.SaveProjectDialog;
                CoreDialogs.LoadProjectDialog = IOHelper.LoadProjectDialog;
                CoreDialogs.GetCurrentBeatmap = IOHelper.GetCurrentBeatmap;
                CoreDialogs.ForceReloadEditor = ForceReloadEditor;
                HttpClient = new HttpClient();
                HttpClient.DefaultRequestHeaders.Add("user-agent", "Mapping Tools");

                InitializeComponent();

                Setup();
                SettingsManager.LoadConfig();

                DataContext = new MainWindowVm();

                if (SettingsManager.Settings.MainWindowRestoreBounds.HasValue) {
                    SetToRect(SettingsManager.Settings.MainWindowRestoreBounds.Value);
                }

                if (SettingsManager.Settings.MainWindowMaximized) {
                    WindowState = WindowState.Maximized;
                }

                SetCurrentMaps(SettingsManager.GetLatestCurrentMaps());

                AddHandler(DragDrop.DropEvent, MainWindow_Drop);
                Opened += MainWindow_Opened;
                Closing += Window_Closing;
            } catch (Exception ex) {
                ex.Show();
            }
        }

        private static void ForceReloadEditor() {
            try {
                if (!MTIPC.IpcClient.ReloadEditor()) {
                    AppWindow?.QueueSnackbarMessage("This osu! build does not support reloading the editor remotely.");
                }
            } catch (Exception ex) {
                Console.Error.WriteLine($"Failed to reload the editor: {ex.Message}");
            }
        }

        private void Setup() {
            try {
                Directory.CreateDirectory(AppDataPath);
                Directory.CreateDirectory(ExportPath);
            } catch (Exception ex) {
                ex.Show();
            }
        }

        private void MainWindow_Opened(object sender, EventArgs e) {
            snackbarReady = true;
            List<string> messages;
            lock (pendingSnackbarMessages) {
                messages = pendingSnackbarMessages.ToList();
                pendingSnackbarMessages.Clear();
            }
            foreach (var message in messages) {
                QueueSnackbarMessage(message);
            }

            try {
                HotkeyManager = new HotkeyManager();
                HotkeyManager.Start();
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
            }

            _ = Task.Run(global::Mapping_Tools.Classes.SystemTools.UpdaterService.CheckForUpdates);
        }

        public void QueueSnackbarMessage(string message) {
            if (!snackbarReady) {
                lock (pendingSnackbarMessages) {
                    pendingSnackbarMessages.Add(message);
                }
                return;
            }

            Dispatcher.UIThread.Post(() => SnackbarHost.Post(message, "Root", DispatcherPriority.Normal));
        }

        private void Window_Closing(object sender, WindowClosingEventArgs e) {
            HotkeyManager?.Dispose();

            if (autoSave) {
                ViewModel.Views.AutoSaveSettings();
                if (ViewModel.View is MappingTool mt) {
                    mt.Dispose();
                }
                SettingsManager.Settings.MainWindowMaximized = WindowState == WindowState.Maximized;
                if (WindowState != WindowState.Maximized) {
                    SettingsManager.Settings.MainWindowRestoreBounds = new Rect2(Position.X, Position.Y, Width, Height);
                }
                SettingsManager.WriteToJson();
            }
        }

        public object GetCurrentView() {
            return ViewModel.View;
        }

        public void SetCurrentMaps(string[] paths) {
            SetCurrentMapsString(string.Join("|", paths));
        }

        public void SetCurrentMapsString(string paths) {
            if (!Dispatcher.UIThread.CheckAccess()) {
                Dispatcher.UIThread.Post(() => SetCurrentMapsString(paths));
                return;
            }

            ViewModel.CurrentBeatmaps = paths;
            UpdateCurrentBeatmap(paths);
            SettingsManager.AddRecentMap(paths.Split('|'), DateTime.Now);
        }

        public string[] GetCurrentMaps() {
            var maps = (ViewModel.CurrentBeatmaps ?? "").Split('|');

            if (maps.Any(o => !File.Exists(o))) {
                QueueSnackbarMessage("It seems like one of the selected beatmaps does not exist. Please re-select the file with 'File > Open beatmap'.");
            }

            return maps;
        }

        public string GetCurrentMapsString() {
            return string.Join("|", GetCurrentMaps());
        }

        private void OpenBeatmap(object sender, RoutedEventArgs e) {
            try {
                string[] paths = IOHelper.BeatmapFileDialog(true);
                if (paths.Length != 0) {
                    SetCurrentMaps(paths);
                }
            } catch (Exception ex) {
                ex.Show();
            }
        }

        private async void OpenGetCurrentBeatmap(object sender, RoutedEventArgs e) {
            try {
                string path = await Task.Run(() => IOHelper.GetCurrentBeatmap());
                if (path != "") {
                    SetCurrentMaps(new[] { path });
                }
            } catch (Exception ex) {
                ex.Show();
            }
        }

        private async void SaveBackup(object sender, RoutedEventArgs e) {
            try {
                var paths = GetCurrentMaps();
                var result = await Task.Run(() => BackupManager.SaveMapBackup(paths, true, "UB"));
                if (result) {
                    QueueSnackbarMessage($"Beatmap{(paths.Length == 1 ? "" : "s")} successfully copied!");
                }
            } catch (Exception ex) {
                ex.Show();
            }
        }

        private async void LoadBackup(object sender, RoutedEventArgs e) {
            try {
                var paths = GetCurrentMaps();
                if (paths.Length > 1) {
                    throw new Exception($"Can't load backup into multiple beatmaps. You currently have {paths.Length} beatmaps selected.");
                }
                var backupPaths = IOHelper.BeatmapFileDialog(SettingsManager.GetBackupsPath(), false);
                if (backupPaths.Length == 1) {
                    try {
                        await Task.Run(() => BackupManager.LoadMapBackup(backupPaths[0], paths[0], false));
                    } catch (BeatmapIncompatibleException ex) {
                        var exResult = ex.Show();
                        if (exResult == CoreMessageResult.Cancel) {
                            return;
                        }

                        var result = await MessageDialog.ShowAsync("Do you want to load the backup anyways?", "Load backup", MessageDialogButtons.YesNo);
                        if (result == CoreMessageResult.Yes) {
                            await Task.Run(() => BackupManager.LoadMapBackup(backupPaths[0], paths[0], true));
                        } else {
                            return;
                        }
                    }
                    QueueSnackbarMessage("Backup successfully loaded!");
                }
            } catch (Exception ex) {
                ex.Show();
            }
        }

        private void OpenBackups(object sender, RoutedEventArgs e) {
            try {
                OpenInShell(SettingsManager.GetBackupsPath());
            } catch (Exception ex) {
                ex.Show();
            }
        }

        private void OpenConfig(object sender, RoutedEventArgs e) {
            try {
                OpenInShell(AppDataPath);
            } catch (Exception ex) {
                ex.Show();
            }
        }

        private async void CoolSave(object sender, RoutedEventArgs e) {
            try {
                await Task.Run(() => EditorReaderStuff.BetterSave());
            } catch (Exception ex) {
                ex.Show();
            }
        }

        private void OpenWebsite(object sender, RoutedEventArgs e) {
            OpenInShell("https://mappingtools.github.io");
        }

        private void OpenGitHub(object sender, RoutedEventArgs e) {
            OpenInShell("https://github.com/OliBomby/Mapping_Tools");
        }

        private void OpenDonate(object sender, RoutedEventArgs e) {
            OpenInShell("https://ko-fi.com/olibomby");
        }

        private void OpenInfo(object sender, RoutedEventArgs e) {
            var version = Assembly.GetEntryAssembly()?.GetName().Version;
            var builder = new StringBuilder();
            builder.AppendLine($"Mapping Tools {version}");
            builder.AppendLine();
            builder.AppendLine("Made by:");
            builder.AppendLine("OliBomby");
            builder.AppendLine();
            builder.AppendLine("Contributors:");
            builder.AppendLine("Potoofu");
            builder.AppendLine("Karoo13");
            builder.AppendLine("Coppertine");
            builder.AppendLine("JPK314");

            MessageDialog.Show(builder.ToString(), "Info");
        }

        private void MainWindow_Drop(object sender, DragEventArgs e) {
            var files = e.DataTransfer.TryGetFiles()?
                .Select(o => o.TryGetLocalPath())
                .Where(o => o != null)
                .ToArray();

            if (files is { Length: > 0 }) {
                SetCurrentMaps(files);
            }
        }

        private void SetToRect(Rect2 rect) {
            Width = Math.Max(rect.Width, 300);
            Height = Math.Max(rect.Height, 100);
        }

        private static void OpenInShell(string path) {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) {
                UseShellExecute = true
            });
        }
    }
}
