using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Avalonia.Threading;
using Mapping_Tools.Classes.SystemTools.QuickRun;
using Mapping_Tools.Classes.ToolHelpers;
using Mapping_Tools.Views;
using SharpHook;
using SharpHook.Data;
using SharpHook.Native;

namespace Mapping_Tools.Classes.SystemTools {
    public class HotkeyManager : IDisposable {
        public Dictionary<string, ActionHotkey> ActiveHotkeys = new();

        private static readonly HashSet<IQuickRun> subscribedQuickRunTools = new();

        private readonly object hotkeyLock = new();
        private SimpleGlobalHook hook;
        private bool hookFailureReported;
        private bool disposed;

        public bool HookRunning => hook is { IsRunning: true };

        public HotkeyManager() {
            LoadHotkeys();
            SettingsManager.Settings.PropertyChanged += OnSettingsChanged;
        }

        public void Start(bool userInitiated = false) {
            if (disposed || hook != null || (hookFailureReported && !userInitiated))
                return;

            if (!userInitiated && !HasAnyHotkey())
                return;

            try {
                if (OperatingSystem.IsMacOS() && !UioHook.IsAxApiEnabled(userInitiated)) {
                    OnHookFailed(null, true);
                    return;
                }

                hookFailureReported = false;
                hook = new SimpleGlobalHook(GlobalHookType.Keyboard);
                hook.KeyPressed += OnKeyPressed;
                hook.RunAsync().ContinueWith(
                    t => OnHookFailed(t.Exception?.GetBaseException()),
                    TaskContinuationOptions.OnlyOnFaulted);
            } catch (Exception ex) {
                OnHookFailed(ex);
            }
        }

        private bool HasAnyHotkey() {
            lock (hotkeyLock) {
                return ActiveHotkeys.Values.Any(ah => ah.Hotkey != null && ah.Hotkey.Key != Keys.None);
            }
        }

        public void Stop() {
            var currentHook = hook;
            hook = null;

            if (currentHook == null)
                return;

            try {
                currentHook.Dispose();
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
            }
        }

        public void Dispose() {
            if (disposed)
                return;

            disposed = true;
            SettingsManager.Settings.PropertyChanged -= OnSettingsChanged;
            Stop();
        }

        private void OnHookFailed(Exception ex, bool axApiDisabled = false) {
            if (disposed || hookFailureReported)
                return;

            hookFailureReported = true;
            Stop();

            Console.WriteLine($"Failed to start the global hotkey hook: {(axApiDisabled ? "macOS Accessibility API access is disabled" : ex?.Message)}");

            var accessibilityIssue = axApiDisabled ||
                                     (OperatingSystem.IsMacOS() &&
                                      (ex is not HookException hookException ||
                                       hookException.Result is UioHookResult.ErrorAxApiDisabled
                                           or UioHookResult.ErrorAxApiRevoked
                                           or UioHookResult.ErrorCreateEventPort));

            var message = accessibilityIssue
                ? "Global hotkeys are disabled. Grant Mapping Tools the Accessibility permission in System Settings > Privacy & Security > Accessibility and restart the app to use them."
                : "Global hotkeys are disabled because the keyboard hook could not be started.";

            Dispatcher.UIThread.Post(() => MainWindow.AppWindow?.QueueSnackbarMessage(message));
        }

        private void OnKeyPressed(object sender, KeyboardHookEventArgs e) {
            var key = SharpHookKeyMapper.ToKeys(e.Data.KeyCode);

            if (key == Keys.None)
                return;

            var modifiers = SharpHookKeyMapper.ToKeyModifiers(e.RawEvent.Mask);
            List<Action> matchedActions;

            lock (hotkeyLock) {
                matchedActions = ActiveHotkeys.Values
                    .Where(ah => ah.Hotkey != null && ah.Action != null &&
                                 ah.Hotkey.Key == key && ah.Hotkey.Modifiers == modifiers)
                    .Select(ah => ah.Action)
                    .ToList();
            }

            foreach (var action in matchedActions) {
                Dispatcher.UIThread.Post(() => {
                    try {
                        action();
                    } catch (Exception ex) {
                        ex.Show();
                    }
                });
            }
        }

        private void LoadHotkeys() {
            AddActiveHotkey("QuickRunHotkey", new ActionHotkey(SettingsManager.Settings.QuickRunHotkey, SmartQuickRun));
            AddActiveHotkey("BetterSaveHotkey", new ActionHotkey(SettingsManager.Settings.BetterSaveHotkey, QuickBetterSave));
            AddActiveHotkey("QuickUndoHotkey", new ActionHotkey(SettingsManager.Settings.QuickUndoHotkey, QuickUndo));
        }

        public void AddActiveHotkey(string name, ActionHotkey actionHotkey) {
            lock (hotkeyLock) {
                ActiveHotkeys.TryAdd(name, actionHotkey);
            }
        }

        public void RemoveActiveHotkey(string name) {
            lock (hotkeyLock) {
                ActiveHotkeys.Remove(name);
            }
        }

        public bool ChangeActiveHotkeyHotkey(string name, Hotkey hotkey) {
            lock (hotkeyLock) {
                if (!ActiveHotkeys.TryGetValue(name, out var actionHotkey))
                    return false;

                actionHotkey.Hotkey = hotkey;
                return true;
            }
        }

        private void OnSettingsChanged(object sender, PropertyChangedEventArgs e) {
            switch (e.PropertyName) {
                case "QuickRunHotkey":
                    ChangeActiveHotkeyHotkey("QuickRunHotkey", SettingsManager.Settings.QuickRunHotkey);
                    break;
                case "QuickUndoHotkey":
                    ChangeActiveHotkeyHotkey("QuickUndoHotkey", SettingsManager.Settings.QuickUndoHotkey);
                    break;
                case "BetterSaveHotkey":
                    ChangeActiveHotkeyHotkey("BetterSaveHotkey", SettingsManager.Settings.BetterSaveHotkey);
                    break;
                default:
                    return;
            }

            if (!HookRunning && HasAnyHotkey()) {
                Start(true);
            }
        }

        private static void QuickUndo() {
            try {
                BackupManager.QuickUndo();
            } catch (Exception ex) {
                ex.Show();
            }
        }

        private static void QuickBetterSave() {
            Task.Run(() => {
                try {
                    EditorReaderStuff.BetterSave();
                } catch (Exception ex) {
                    Dispatcher.UIThread.Post(() => ex.Show());
                }
            });
        }

        private static void SmartQuickRun() {
            if (!SettingsManager.Settings.SmartQuickRunEnabled) {
                QuickRunCurrentTool();
                return;
            }

            Task.Run(() => {
                try {
                    var reader = EditorReaderStuff.GetFullEditorReader();
                    var so = reader.hitObjects.Count(o => o.IsSelected);

                    Dispatcher.UIThread.Post(() => {
                        try {
                            var toolName = so switch {
                                0 => SettingsManager.Settings.NoneQuickRunTool,
                                1 => SettingsManager.Settings.SingleQuickRunTool,
                                _ => SettingsManager.Settings.MultipleQuickRunTool
                            };

                            if (toolName == "<Current Tool>") {
                                QuickRunCurrentTool();
                                return;
                            }

                            if (MainWindow.AppWindow.Views.GetView(toolName) is not IQuickRun tool)
                                return;

                            QuickRunTool(tool);
                        } catch (Exception ex) {
                            ex.Show();
                        }
                    });
                } catch (Exception ex) {
                    Dispatcher.UIThread.Post(() => ex.Show());
                }
            });
        }

        private static void QuickRunCurrentTool() {
            Dispatcher.UIThread.Post(() => {
                try {
                    if (MainWindow.AppWindow.GetCurrentView() is not IQuickRun tool)
                        return;

                    QuickRunTool(tool);
                } catch (Exception ex) {
                    ex.Show();
                }
            });
        }

        private static void QuickRunTool(IQuickRun tool) {
            if (subscribedQuickRunTools.Add(tool)) {
                tool.RunFinished += RunFinishedEventHandler;
            }

            tool.QuickRun();
        }

        public static void RunFinishedEventHandler(object sender, EventArgs e) {
            if (e is not RunToolCompletedEventArgs args ||
                !args.Quick ||
                !args.Success ||
                !args.NeedReload ||
                !SettingsManager.Settings.AutoReload)
                return;

            CoreDialogs.ForceReloadEditor();
        }

        public static Type[] GetAllQuickRunTypesWithTargets(SmartQuickRunTargets targets) {
            return ViewCollection.GetAllToolTypes()
                .Where(o => typeof(IQuickRun).IsAssignableFrom(o) &&
                            o.GetCustomAttribute<SmartQuickRunUsageAttribute>() is { } attribute &&
                            attribute.Targets.HasFlag(targets))
                .ToArray();
        }
    }
}
