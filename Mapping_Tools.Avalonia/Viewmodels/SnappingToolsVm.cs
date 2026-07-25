using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using Mapping_Tools.Classes;
using Mapping_Tools.Classes.BeatmapHelper;
using Mapping_Tools.Classes.MathUtil;
using Mapping_Tools.Classes.SystemTools;
using Mapping_Tools.Classes.ToolHelpers;
using Mapping_Tools.Classes.Tools.SnappingTools;
using Mapping_Tools.Classes.Tools.SnappingTools.DataStructure;
using Mapping_Tools.Classes.Tools.SnappingTools.DataStructure.RelevantObject;
using Mapping_Tools.Classes.Tools.SnappingTools.DataStructure.RelevantObject.RelevantObjects;
using Mapping_Tools.Classes.Tools.SnappingTools.DataStructure.RelevantObjectCollection;
using Mapping_Tools.Classes.Tools.SnappingTools.DataStructure.RelevantObjectGenerators;
using Mapping_Tools.Classes.Tools.SnappingTools.DataStructure.RelevantObjectGenerators.GeneratorCollection;
using Mapping_Tools.Classes.Tools.SnappingTools.DataStructure.RelevantObjectGenerators.GeneratorTypes;
using Mapping_Tools.Classes.Tools.SnappingTools.Serialization;
using Mapping_Tools.Components.Domain;
using Mapping_Tools.Views.SnappingTools;
using HitObject = Mapping_Tools.Classes.BeatmapHelper.HitObject;

namespace Mapping_Tools.Viewmodels {
    public class SnappingToolsVm : BindableBase, IDisposable {
        #region fields

        private SnappingToolsProject project;

        public SnappingToolsProject Project {
            get => project;
            set => Set(ref project, value);
        }

        protected SnappingToolsPreferences Preferences => Project.CurrentPreferences;

        public ObservableCollection<RelevantObjectsGenerator> Generators { get; }

        public ObservableCollection<SnappingToolsGeneratorGroupVm> GeneratorGroups { get; }

        protected readonly LayerCollection LayerCollection;

        public CommandImplementation SelectedToggleCommand { get; set; }
        public CommandImplementation LockedToggleCommand { get; set; }
        public CommandImplementation InheritableToggleCommand { get; set; }
        public CommandImplementation GeneratorSettingsCommand { get; set; }

        private IRelevantObject lastSnappedRelevantObject;
        private HitObject heldHitObject;
        private HitObject[] heldHitObjects;
        private Vector2 heldHitObjectMouseOffset;
        private readonly List<IRelevantDrawable> lastSelectedRelevantDrawables;
        private readonly List<IRelevantDrawable> lastLockedRelevantDrawables;
        private readonly List<IRelevantDrawable> lastInheritRelevantDrawables;
        private bool selectedToggle;
        private bool lockedToggle;
        private bool inheritableToggle;
        private bool unlockedSomething;

        private int editorTime;
        private bool osuActivated;
        private int fetchEditorFails;

        private string filter = "";

        public string Filter {
            get => filter;
            set => SetFilter(value);
        }

        private readonly DispatcherTimer updateTimer;
        private readonly DispatcherTimer autoSnapTimer;
        private readonly DispatcherTimer selectTimer;
        private readonly DispatcherTimer lockTimer;
        private readonly DispatcherTimer inheritTimer;

        private const double RelevancyBias = 4;
        private const double PointsBias = 3;
        private const double SpecialBias = 2;
        private const double SelectionRange = 80;

        private readonly CoordinateConverter coordinateConverter;
        private readonly FileSystemWatcher configWatcher;

        private SnappingToolsOverlay overlay;
        private SnappingToolsPreferences subscribedPreferences;
        private IOsuWindowTracker windowTracker;
        private Process osuProcess;
        private bool trackerMessageShown;

        private State state;

        private enum State {
            Disabled,
            LookingForProcess,
            LookingForEditor,
            Active
        }

        private bool HotkeyDownRedrawsOverlay => Preferences.KeyDownViewMode != Preferences.KeyUpViewMode && !SnapChangeRedrawsOverlay;

        private bool HotkeyUpRedrawsOverlay => Preferences.KeyDownViewMode != Preferences.KeyUpViewMode;

        private bool SnapChangeRedrawsOverlay => Preferences.KeyDownViewMode.HasFlag(ViewMode.Parents) || Preferences.KeyDownViewMode.HasFlag(ViewMode.DirectParents) ||
                                                 Preferences.KeyDownViewMode.HasFlag(ViewMode.Children) || Preferences.KeyDownViewMode.HasFlag(ViewMode.DirectChildren);

        #endregion

        #region default constructor

        public SnappingToolsVm() {
            SnappingToolsHotkeyBridge.Install();

            coordinateConverter = new CoordinateConverter();

            windowTracker = OsuWindowTracker.Create();

            Project = new SnappingToolsProject();
            Project.PropertyChanged += ProjectOnPropertyChanged;

            SubscribeToPreferences();

            var interfaceType = typeof(RelevantObjectsGenerator);
            Generators = new ObservableCollection<RelevantObjectsGenerator>(AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(GetLoadableTypes)
                .Where(x => interfaceType.IsAssignableFrom(x) && !x.IsInterface && !x.IsAbstract)
                .Select(Activator.CreateInstance).OfType<RelevantObjectsGenerator>());

            Project.SetGenerators(Generators);

            foreach (var gen in Generators) {
                gen.Settings.PropertyChanged += OnGeneratorSettingsPropertyChanged;
            }

            GeneratorGroups = new ObservableCollection<SnappingToolsGeneratorGroupVm>(
                Enum.GetValues(typeof(GeneratorType)).Cast<GeneratorType>()
                    .Select(o => new SnappingToolsGeneratorGroupVm(o))
                    .OrderBy(o => o, new SnappingToolsGeneratorGroupComparer()));

            UpdateGeneratorGroups();

            LayerCollection = new LayerCollection(new RelevantObjectsGeneratorCollection(Generators), 2);
            LayerCollection.SetInceptionLevel(4);

            updateTimer = new DispatcherTimer(DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(100) };
            updateTimer.Tick += UpdateTimerTick;
            autoSnapTimer = new DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(16) };
            autoSnapTimer.Tick += AutoSnapTimerTick;
            selectTimer = new DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(16) };
            selectTimer.Tick += SelectTimerTick;
            lockTimer = new DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(16) };
            lockTimer.Tick += LockTimerTick;
            inheritTimer = new DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(16) };
            inheritTimer.Tick += InheritTimerTick;

            lastSelectedRelevantDrawables = new List<IRelevantDrawable>();
            lastLockedRelevantDrawables = new List<IRelevantDrawable>();
            lastInheritRelevantDrawables = new List<IRelevantDrawable>();

            InitializeCommands();

            configWatcher = new FileSystemWatcher();
            SetConfigWatcherPath(SettingsManager.Settings.OsuConfigPath);
            configWatcher.NotifyFilter = NotifyFilters.LastAccess | NotifyFilters.LastWrite | NotifyFilters.Attributes | NotifyFilters.CreationTime;
            configWatcher.Changed += OnChangedConfigWatcher;

            SettingsManager.Settings.PropertyChanged += OnSettingsChanged;

            state = State.LookingForProcess;
        }

        private static IEnumerable<Type> GetLoadableTypes(System.Reflection.Assembly assembly) {
            try {
                return assembly.GetTypes();
            } catch (System.Reflection.ReflectionTypeLoadException ex) {
                return ex.Types.Where(o => o != null);
            } catch (Exception) {
                return Array.Empty<Type>();
            }
        }

        #endregion

        #region main loop

        private void UpdateTimerTick(object sender, EventArgs e) {
            if (!SettingsManager.Settings.UseEditorReader) {
                return;
            }

            if (windowTracker is { IsAvailable: false }) {
                if (!trackerMessageShown) {
                    trackerMessageShown = true;
                    CoreMessages.QueueMessage(windowTracker.UnavailableReason);
                }

                DisposeOverlay();
                updateTimer.IsEnabled = false;
                state = State.Disabled;
                return;
            }

            var reader = EditorReaderStuff.GetEditorReader();
            switch (state) {
                case State.Disabled:
                    break;
                case State.LookingForProcess:
                    updateTimer.Interval = TimeSpan.FromSeconds(5);

                    var process = GetOsuProcess();
                    if (process == null) {
                        return;
                    }

                    try {
                        reader.SetProcess(process);
                    } catch {
                        return;
                    }

                    osuProcess = process;

                    updateTimer.Interval = TimeSpan.FromSeconds(1);
                    state = State.LookingForEditor;
                    break;
                case State.LookingForEditor:
                    updateTimer.Interval = TimeSpan.FromSeconds(1);
                    if (reader.ProcessNeedsReload()) {
                        state = State.LookingForProcess;
                        DisposeOverlay();
                        return;
                    }

                    try {
                        if (!EditorReaderStuff.IsEditorOpen(osuProcess)) {
                            return;
                        }
                    } catch (ArgumentException) {
                        state = State.LookingForProcess;
                        DisposeOverlay();
                        return;
                    }

                    try {
                        reader.FetchEditor();
                    } catch (Exception ex) {
                        fetchEditorFails++;
                        if (fetchEditorFails <= 3) return;

                        CoreMessages.ShowWarning("Editor Reader seems to be failing a lot. Try restarting osu! and opening Geometry Dashboard again or refer to the FAQ.", "Warning");
                        ex.Show();

                        updateTimer.IsEnabled = false;
                        return;
                    }

                    overlay = new SnappingToolsOverlay { Converter = coordinateConverter };
                    overlay.Initialize(windowTracker, osuProcess);
                    overlay.Enable();

                    overlay.SetBorder(Preferences.DebugEnabled);

                    overlay.OverlayWindow.Draw += OnDraw;

                    updateTimer.Interval = TimeSpan.FromMilliseconds(100);
                    state = State.Active;
                    break;
                case State.Active:
                    updateTimer.Interval = TimeSpan.FromMilliseconds(100);

                    fetchEditorFails = 0;

                    if (reader.ProcessNeedsReload()) {
                        state = State.LookingForProcess;
                        DisposeOverlay();
                        return;
                    }
                    if (reader.EditorNeedsReload()) {
                        state = State.LookingForEditor;
                        DisposeOverlay();
                        return;
                    }

                    if (!windowTracker.TryGetIsActive(osuProcess, out var currentOsuActivated)) {
                        currentOsuActivated = false;
                    }

                    var currentEditorTime = reader.EditorTime();

                    switch (Preferences.UpdateMode) {
                        case UpdateMode.AnyChange:
                            UpdateRelevantObjects();
                            break;
                        case UpdateMode.TimeChange:
                            if (editorTime != currentEditorTime) {
                                UpdateRelevantObjects();
                            }

                            break;
                        case UpdateMode.OsuActivated:
                            if (!osuActivated && currentOsuActivated) {
                                UpdateRelevantObjects();
                            }

                            break;
                        case UpdateMode.HotkeyDown:
                            break;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }
                    if (IsHotkeyDown(Preferences.RefreshHotkey)) {
                        UpdateRelevantObjects();
                    }

                    editorTime = currentEditorTime;
                    osuActivated = currentOsuActivated;

                    if (windowTracker.TryGetBounds(osuProcess, out var osuBounds)) {
                        coordinateConverter.OsuWindowPosition = new Vector2(osuBounds.X, osuBounds.Y);
                    }

                    if (!currentOsuActivated)
                        break;

                    if (!autoSnapTimer.IsEnabled && IsHotkeyDown(Preferences.SnapHotkey)) {
                        if (HotkeyDownRedrawsOverlay)
                            overlay?.InvalidateOverlay();

                        lastSnappedRelevantObject = null;

                        FetchHeldHitObject();
                        var cursorPos = GetCursorPosition();
                        heldHitObjectMouseOffset = heldHitObject != null ? heldHitObject.Pos - cursorPos : Vector2.Zero;

                        autoSnapTimer.Start();
                    }
                    if (!selectTimer.IsEnabled && IsHotkeyDown(Preferences.SelectHotkey)) {
                        selectTimer.Start();
                    }
                    if (!lockTimer.IsEnabled && IsHotkeyDown(Preferences.LockHotkey)) {
                        lockTimer.Start();
                    }
                    if (!inheritTimer.IsEnabled && IsHotkeyDown(Preferences.InheritHotkey)) {
                        inheritTimer.Start();
                    }
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private static Process GetOsuProcess() {
            try {
                return EditorReaderStuff.GetOsuProcess();
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
                return null;
            }
        }

        private void DisposeOverlay() {
            if (overlay?.OverlayWindow != null) {
                overlay.OverlayWindow.Draw -= OnDraw;
            }
            overlay?.Dispose();
            overlay = null;
        }

        #endregion

        #region geometry dashboard helpers

        private Avalonia.Point GetRelativeDpiPoint(Vector2 pos, Vector2 offset) {
            var dpi = coordinateConverter.ToDpi(coordinateConverter.EditorToRelativeCoordinate(pos));
            return new Avalonia.Point(dpi.X + offset.X, dpi.Y + offset.Y);
        }

        private void OnDraw(object sender, Avalonia.Media.DrawingContext context) {
            if (Preferences.VisiblePlayfieldBoundary) {
                const double thickness = 2;
                context.DrawRectangle(null, new Avalonia.Media.Pen(Avalonia.Media.Brushes.DarkOrange, thickness),
                    new Avalonia.Rect(GetRelativeDpiPoint(new Vector2(-65, -57), new Vector2(-thickness / 2)),
                        GetRelativeDpiPoint(new Vector2(576, 423), new Vector2(thickness / 2))));
            }

            if (IsHotkeyDown(Preferences.SnapHotkey)) {
                if (Preferences.KeyDownViewMode.HasFlag(ViewMode.Everything)) {
                    foreach (var relevantDrawable in LayerCollection.GetAllRelevantDrawables()) {
                        relevantDrawable.DrawYourself(context, coordinateConverter, Preferences);
                    }
                    return;
                }

                var objectsToRender = new HashSet<IRelevantObject>();

                if (Preferences.KeyDownViewMode.HasFlag(ViewMode.Parents) && lastSnappedRelevantObject != null) {
                    objectsToRender.UnionWith(lastSnappedRelevantObject.GetParentage(int.MaxValue));
                } else if (Preferences.KeyDownViewMode.HasFlag(ViewMode.DirectParents) && lastSnappedRelevantObject != null) {
                    objectsToRender.UnionWith(lastSnappedRelevantObject.GetParentage(1));
                }

                if (Preferences.KeyDownViewMode.HasFlag(ViewMode.Children) && lastSnappedRelevantObject != null) {
                    objectsToRender.UnionWith(lastSnappedRelevantObject.GetDescendants(int.MaxValue));
                } else if (Preferences.KeyDownViewMode.HasFlag(ViewMode.DirectChildren) && lastSnappedRelevantObject != null) {
                    objectsToRender.UnionWith(lastSnappedRelevantObject.GetDescendants(1));
                }

                foreach (var relevantObject in objectsToRender) {
                    if (relevantObject is IRelevantDrawable relevantDrawable) {
                        relevantDrawable.DrawYourself(context, coordinateConverter, Preferences);
                    }
                }
            } else {
                if (Preferences.KeyUpViewMode.HasFlag(ViewMode.Everything)) {
                    foreach (var relevantDrawable in LayerCollection.GetAllRelevantDrawables()) {
                        relevantDrawable.DrawYourself(context, coordinateConverter, Preferences);
                    }
                }
            }
        }

        private List<HitObject> GetHitObjects(SelectedHitObjectMode selectionMode) {
            var reader = EditorReaderStuff.GetFullEditorReaderOrNot(false);

            if (reader == null)
                return new List<HitObject>();

            var hitObjects = EditorReaderStuff.GetHitObjects(reader);

            var approachTime = Beatmap.GetApproachTime(reader.ApproachRate);

            switch (selectionMode) {
                case SelectedHitObjectMode.AllwaysAllVisible:
                    return hitObjects.Where(o => editorTime > o.Time - approachTime && editorTime < o.EndTime + approachTime).ToList();
                case SelectedHitObjectMode.VisibleOrSelected:
                    var thereAreSelected = hitObjects.Any(o => o.IsSelected);
                    return hitObjects.Where(o => thereAreSelected ? o.IsSelected : editorTime > o.Time - approachTime && editorTime < o.EndTime + approachTime).ToList();
                case SelectedHitObjectMode.OnlySelected:
                    return hitObjects.Where(o => o.IsSelected).ToList();
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private void FetchHeldHitObject() {
            if (!NativeInput.IsLeftMouseButtonDown()) {
                heldHitObject = null;
                heldHitObjects = Array.Empty<HitObject>();
                return;
            }

            var reader = EditorReaderStuff.GetFullEditorReaderOrNot();

            if (reader == null) {
                heldHitObject = null;
                heldHitObjects = Array.Empty<HitObject>();
                return;
            }

            var selectedHitObjects = EditorReaderStuff.GetHitObjects(reader).Where(o => o.IsSelected).ToArray();

            if (selectedHitObjects.Length == 0) {
                heldHitObject = null;
                heldHitObjects = Array.Empty<HitObject>();
                return;
            }

            var mousePos = GetCursorPosition();
            var circleRadius = Beatmap.GetHitObjectRadius(reader.CircleSize);

            HitObject closest = null;
            double bestDist = double.PositiveInfinity;
            foreach (var ho in selectedHitObjects) {
                var dist = Vector2.Distance(ho.Pos, mousePos);
                if (dist < bestDist) {
                    bestDist = dist;
                    closest = ho;
                }
            }

            if (closest != null && bestDist <= circleRadius) {
                heldHitObject = closest;
                heldHitObjects = selectedHitObjects;
            } else {
                heldHitObject = null;
                heldHitObjects = Array.Empty<HitObject>();
            }
        }

        private void UpdateRelevantObjects() {
            var hitObjects = GetHitObjects(Preferences.SelectedHitObjectMode);

            var comparer = new HitObjectComparer(true);
            var rootLayer = LayerCollection.GetRootLayer();
            var existingHitObjects = LayerCollection.GetRootRelevantHitObjects();
            var added = hitObjects.Where(o => !existingHitObjects.Select(x => x.HitObject).Contains(o, comparer)).ToArray();
            var removed = existingHitObjects.Where(o => !hitObjects.Contains(o.HitObject, comparer)).ToArray();

            foreach (var relevantHitObject in removed) {
                relevantHitObject.Dispose();
            }

            rootLayer.Add(added.Select(o => new RelevantHitObject(o)));

            if (added.Length == 0 && removed.Length == 0) {
                return;
            }

            overlay?.InvalidateOverlay();
        }

        [Flags]
        private enum DrawableFetchPriority {
            Selected = 1,
            Locked = 2,
            Inheritable = 4,
        }

        private IRelevantDrawable GetNearestDrawable(Vector2 cursorPos, DrawableFetchPriority specialPriority = 0, HitObject[] heldHitObjects = null, double range = double.PositiveInfinity) {
            var drawables = LayerCollection.GetAllRelevantDrawables();

            var comparer = new HitObjectComparer(checkPosition: false);

            IRelevantDrawable nearest = null;
            var smallestDistance = double.PositiveInfinity;
            foreach (var o in drawables) {
                var dist = o.DistanceTo(cursorPos);

                if (dist > range) {
                    continue;
                }

                dist -= RelevancyBias * MathHelper.Clamp(o.Relevancy, 0, 1);

                if (o is RelevantPoint) {
                    dist -= PointsBias;
                }

                if (specialPriority.HasFlag(DrawableFetchPriority.Selected) && o.IsSelected ||
                    specialPriority.HasFlag(DrawableFetchPriority.Locked) && o.IsLocked ||
                    specialPriority.HasFlag(DrawableFetchPriority.Inheritable) && o.IsInheritable) {
                    dist -= SpecialBias;
                }

                if (heldHitObjects != null && o.ParentObjects.Count > 0 && o.ParentObjects.All(p =>
                        p is RelevantHitObject rho && heldHitObjects.Any(hho => comparer.Equals(rho.HitObject, hho)))) {
                    continue;
                }

                if (!(dist < smallestDistance)) continue;
                smallestDistance = dist;
                nearest = o;
            }

            return nearest;
        }

        private Vector2 GetCursorPosition() {
            if (!NativeInput.TryGetCursorPosition(out var cursorPoint)) {
                return Vector2.Zero;
            }

            return coordinateConverter.ScreenToEditorCoordinate(cursorPoint);
        }

        private static bool IsHotkeyDown(Hotkey hotkey) {
            return NativeInput.IsHotkeyDown(hotkey);
        }

        #endregion

        #region hotkey loop ticks

        private void AutoSnapTimerTick(object sender, EventArgs e) {
            if (!IsHotkeyDown(Preferences.SnapHotkey)) {
                if (HotkeyUpRedrawsOverlay)
                    overlay?.InvalidateOverlay();
                autoSnapTimer.Stop();
                return;
            }

            var cursorPos = GetCursorPosition();
            var nearest = GetNearestDrawable(cursorPos + heldHitObjectMouseOffset, heldHitObjects: heldHitObjects);

            if (nearest != lastSnappedRelevantObject && SnapChangeRedrawsOverlay) {
                lastSnappedRelevantObject = nearest;
                overlay?.InvalidateOverlay();
            }

            if (nearest == null) return;

            var nearestPoint = coordinateConverter.EditorToScreenCoordinate(
                nearest.NearestPoint(cursorPos + heldHitObjectMouseOffset) - heldHitObjectMouseOffset);
            NativeInput.TrySetCursorPosition(nearestPoint);
        }

        private void SelectTimerTick(object sender, EventArgs e) {
            if (!IsHotkeyDown(Preferences.SelectHotkey)) {
                selectTimer.Stop();
                lastSelectedRelevantDrawables.Clear();
                return;
            }

            var cursorPos = GetCursorPosition();
            var nearest = GetNearestDrawable(cursorPos, DrawableFetchPriority.Selected, range: SelectionRange);

            if (nearest == null) return;

            if (lastSelectedRelevantDrawables.Contains(nearest)) return;

            if (lastSelectedRelevantDrawables.Count == 0) {
                selectedToggle = !nearest.IsSelected;
            }

            nearest.IsSelected = selectedToggle;

            lastSelectedRelevantDrawables.Add(nearest);

            overlay?.InvalidateOverlay();
        }

        private void LockTimerTick(object sender, EventArgs e) {
            if (!IsHotkeyDown(Preferences.LockHotkey)) {
                lockTimer.Stop();
                lastLockedRelevantDrawables.Clear();
                unlockedSomething = false;
                return;
            }

            var cursorPos = GetCursorPosition();
            var nearest = GetNearestDrawable(cursorPos, DrawableFetchPriority.Locked, range: SelectionRange);

            if (nearest == null) return;

            if (lastLockedRelevantDrawables.Contains(nearest)) return;

            if (lastLockedRelevantDrawables.Count == 0) {
                lockedToggle = !nearest.IsLocked;
            }

            if (lockedToggle) {
                if (!nearest.IsLocked) {
                    LayerCollection.GetRootLayer().Add(nearest.GetLockedRelevantObject());
                }
            } else {
                if (nearest.IsLocked && !unlockedSomething) {
                    nearest.Dispose();
                    unlockedSomething = true;
                }
            }

            lastLockedRelevantDrawables.Add(nearest);

            overlay?.InvalidateOverlay();
        }

        private void InheritTimerTick(object sender, EventArgs e) {
            if (!IsHotkeyDown(Preferences.InheritHotkey)) {
                inheritTimer.Stop();
                lastInheritRelevantDrawables.Clear();
                return;
            }

            var cursorPos = GetCursorPosition();
            var nearest = GetNearestDrawable(cursorPos, range: SelectionRange);

            if (nearest == null) return;

            if (lastInheritRelevantDrawables.Contains(nearest)) return;

            if (lastInheritRelevantDrawables.Count == 0) {
                inheritableToggle = !nearest.IsInheritable;
            }

            nearest.IsInheritable = inheritableToggle;

            lastInheritRelevantDrawables.Add(nearest);

            overlay?.InvalidateOverlay();
        }

        #endregion

        #region change listeners

        private void ProjectOnPropertyChanged(object sender, PropertyChangedEventArgs e) {
            if (e.PropertyName != "CurrentPreferences") return;

            SubscribeToPreferences();
            UpdateEverything();
        }

        private void SubscribeToPreferences() {
            if (ReferenceEquals(subscribedPreferences, Preferences))
                return;

            if (subscribedPreferences != null) {
                subscribedPreferences.PropertyChanged -= PreferencesOnPropertyChanged;
            }

            subscribedPreferences = Preferences;

            if (subscribedPreferences != null) {
                subscribedPreferences.PropertyChanged += PreferencesOnPropertyChanged;
            }
        }

        private void PreferencesOnPropertyChanged(object sender, PropertyChangedEventArgs e) {
            switch (e.PropertyName) {
                case "OffsetLeft":
                    coordinateConverter.EditorBoxOffset.Left = Preferences.OffsetLeft;
                    break;
                case "OffsetTop":
                    coordinateConverter.EditorBoxOffset.Top = Preferences.OffsetTop;
                    break;
                case "OffsetRight":
                    coordinateConverter.EditorBoxOffset.Right = Preferences.OffsetRight;
                    break;
                case "OffsetBottom":
                    coordinateConverter.EditorBoxOffset.Bottom = Preferences.OffsetBottom;
                    break;
                case "AcceptableDifference":
                    LayerCollection.AcceptableDifference = Preferences.AcceptableDifference;
                    break;
                case "DebugEnabled":
                    overlay?.SetBorder(Preferences.DebugEnabled);
                    break;
                case "VisiblePlayfieldBoundary":
                    overlay?.InvalidateOverlay();
                    break;
                case "InceptionLevel":
                    LayerCollection.SetInceptionLevel(Preferences.InceptionLevel);
                    overlay?.InvalidateOverlay();
                    break;
            }
        }

        private void OnSettingsChanged(object sender, PropertyChangedEventArgs e) {
            if (e.PropertyName != "OsuConfigPath") return;
            SetConfigWatcherPath(SettingsManager.Settings.OsuConfigPath);
            coordinateConverter.ReadConfig();
        }

        private void OnGeneratorSettingsPropertyChanged(object sender, PropertyChangedEventArgs e) {
            var settings = (GeneratorSettings)sender;
            var generator = settings.Generator;

            switch (e.PropertyName) {
                case "IsActive":
                    if (state == State.Active) {
                        if (settings.IsActive) {
                            LayerCollection.GetRootLayer().GenerateNewObjects(true);
                        } else {
                            foreach (var objectLayerObject in LayerCollection.ObjectLayers.SelectMany(objectLayer => objectLayer.Objects.Values)) {
                                for (var i = 0; i < objectLayerObject.Count; i++) {
                                    if (objectLayerObject[i].Generator != generator) continue;
                                    objectLayerObject[i].Dispose();
                                    i--;
                                }
                            }
                        }

                        overlay?.InvalidateOverlay();
                    }

                    break;
                default:
                    if (state == State.Active) {
                        foreach (var objectLayerObject in LayerCollection.ObjectLayers.SelectMany(objectLayer => objectLayer.Objects.Values)) {
                            for (var i = 0; i < objectLayerObject.Count; i++) {
                                if (objectLayerObject[i].Generator != generator) continue;
                                objectLayerObject[i].Dispose();
                                i--;
                            }
                        }

                        LayerCollection.GetRootLayer().GenerateNewObjects(true);

                        overlay?.InvalidateOverlay();
                    }

                    break;
            }
        }

        #endregion

        #region osu config watcher

        private void SetConfigWatcherPath(string path) {
            try {
                configWatcher.Path = Path.GetDirectoryName(path);
                configWatcher.Filter = Path.GetFileName(path);
            } catch (Exception ex) {
                Console.WriteLine(@"Can't set ConfigWatcher Path/Filter: " + ex.Message);
            }
        }

        private void OnChangedConfigWatcher(object sender, FileSystemEventArgs e) {
            Dispatcher.UIThread.Post(() => coordinateConverter.ReadConfig());
        }

        #endregion

        #region UI helpers

        private bool UserFilter(RelevantObjectsGenerator generator) {
            if (string.IsNullOrEmpty(Filter))
                return true;
            return generator.Name.IndexOf(Filter, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void SetFilter(string value) {
            Set(ref filter, value ?? "", nameof(Filter));
            UpdateGeneratorGroups();
        }

        private void UpdateGeneratorGroups() {
            foreach (var group in GeneratorGroups) {
                group.SetGenerators(Generators.Where(o => o.GeneratorType == group.GeneratorType && UserFilter(o)));
            }
        }

        #endregion

        #region command makers

        private void InitializeCommands() {
            GeneratorSettingsCommand = new CommandImplementation(async o => {
                if (o is not RelevantObjectsGenerator generator) return;
                try {
                    var settingsWindow = new GeneratorSettingsWindow(generator.Settings);
                    await settingsWindow.ShowDialog(MainWindow.AppWindow);
                } catch (Exception ex) {
                    ex.Show();
                }
            });
            SelectedToggleCommand = new CommandImplementation(_ => {
                var virtualObjects = LayerCollection.GetAllRelevantDrawables();
                if (IsShiftDown()) {
                    foreach (var relevantObject in virtualObjects) {
                        relevantObject.AutoPropagate = false;
                        relevantObject.IsSelected = true;
                        relevantObject.AutoPropagate = true;
                    }
                } else if (IsControlDown()) {
                    foreach (var relevantObject in virtualObjects) {
                        relevantObject.AutoPropagate = false;
                        relevantObject.IsSelected = false;
                        relevantObject.AutoPropagate = true;
                    }
                } else {
                    foreach (var relevantObject in virtualObjects) {
                        relevantObject.AutoPropagate = false;
                        relevantObject.IsSelected = !relevantObject.IsSelected;
                        relevantObject.AutoPropagate = true;
                    }
                }
                LayerCollection.GetRootLayer().GenerateNewObjects(true);
                overlay?.InvalidateOverlay();
            });
            LockedToggleCommand = new CommandImplementation(_ => {
                var virtualObjects = LayerCollection.GetAllRelevantDrawables();
                var lockedObjectsToDispose = new List<IRelevantObject>();
                var lockedObjectsToAdd = new List<IRelevantObject>();
                if (IsShiftDown()) {
                    lockedObjectsToAdd.AddRange(from relevantObject in virtualObjects where !relevantObject.IsLocked select relevantObject.GetLockedRelevantObject());
                } else if (IsControlDown()) {
                    lockedObjectsToDispose.AddRange(virtualObjects.Where(relevantObject => relevantObject.IsLocked));
                } else {
                    foreach (var relevantObject in virtualObjects) {
                        if (relevantObject.IsLocked) {
                            lockedObjectsToDispose.Add(relevantObject);
                        } else {
                            lockedObjectsToAdd.Add(relevantObject.GetLockedRelevantObject());
                        }
                    }
                }

                LayerCollection.GetRootLayer().Add(lockedObjectsToAdd.Select(o => o.GetLockedRelevantObject()));
                foreach (var relevantObject in lockedObjectsToDispose) {
                    relevantObject.Dispose();
                }
                LayerCollection.GetRootLayer().GenerateNewObjects(true);
                overlay?.InvalidateOverlay();
            });
            InheritableToggleCommand = new CommandImplementation(_ => {
                var virtualObjects = LayerCollection.GetAllRelevantDrawables();
                if (IsShiftDown()) {
                    foreach (var relevantObject in virtualObjects) {
                        relevantObject.AutoPropagate = false;
                        relevantObject.IsInheritable = true;
                        relevantObject.AutoPropagate = true;
                    }
                } else if (IsControlDown()) {
                    foreach (var relevantObject in virtualObjects) {
                        relevantObject.AutoPropagate = false;
                        relevantObject.IsInheritable = false;
                        relevantObject.AutoPropagate = true;
                    }
                } else {
                    foreach (var relevantObject in virtualObjects) {
                        relevantObject.AutoPropagate = false;
                        relevantObject.IsInheritable = !relevantObject.IsInheritable;
                        relevantObject.AutoPropagate = true;
                    }
                }
                LayerCollection.GetRootLayer().GenerateNewObjects(true);
                overlay?.InvalidateOverlay();
            });
        }

        private static bool IsShiftDown() {
            return NativeInput.IsKeyDown(Keys.LeftShift) || NativeInput.IsKeyDown(Keys.RightShift);
        }

        private static bool IsControlDown() {
            return NativeInput.IsKeyDown(Keys.LeftCtrl) || NativeInput.IsKeyDown(Keys.RightCtrl);
        }

        #endregion

        #region serialization stuff

        public void UpdateEverything() {
            coordinateConverter.EditorBoxOffset.Left = Preferences.OffsetLeft;
            coordinateConverter.EditorBoxOffset.Top = Preferences.OffsetTop;
            coordinateConverter.EditorBoxOffset.Right = Preferences.OffsetRight;
            coordinateConverter.EditorBoxOffset.Bottom = Preferences.OffsetBottom;
            LayerCollection.AcceptableDifference = Preferences.AcceptableDifference;
            LayerCollection.SetInceptionLevel(Preferences.InceptionLevel);
            if (overlay != null) {
                overlay.SetBorder(Preferences.DebugEnabled);
                overlay.InvalidateOverlay();
            }
        }

        public void SetProject(SnappingToolsProject newProject) {
            Project?.Dispose();

            LoadNewProject(newProject);
        }

        private void LoadNewProject(SnappingToolsProject newProject) {
            Project = newProject;
            Project.SetGenerators(Generators);
            Project.Activate();
            Project.PropertyChanged += ProjectOnPropertyChanged;
            SubscribeToPreferences();
            UpdateEverything();
        }

        public SnappingToolsProject GetProject() {
            return Project.GetThis();
        }

        public RelevantObjectCollection GetLockedObjects() {
            return LayerCollection.GetRootLayer().Objects.ObjectsWhere(o => o.IsLocked);
        }

        public void SetLockedObjects(RelevantObjectCollection objects) {
            LayerCollection.GetRootLayer().Objects.MergeWith(objects);

            overlay?.InvalidateOverlay();
        }

        #endregion

        #region tool management helpers

        public void Dispose() {
            updateTimer.Stop();
            autoSnapTimer.Stop();
            selectTimer.Stop();
            lockTimer.Stop();
            inheritTimer.Stop();
            DisposeOverlay();
            configWatcher?.Dispose();
            windowTracker?.Dispose();
            windowTracker = null;
        }

        public void Activate() {
            updateTimer.IsEnabled = true;

            try {
                configWatcher.EnableRaisingEvents = true;
            } catch (Exception ex) {
                CoreMessages.ShowWarning("Can not enable filesystem watcher. osu! config path is probably incorrect. Please set the correct path in the Preferences or your overlay might have the wrong position.", "Warning");
                ex.Show();
            }

            state = State.LookingForProcess;

            Project?.Activate();
        }

        public void Deactivate() {
            if (Preferences.KeepRunning) return;

            updateTimer.IsEnabled = false;

            try {
                configWatcher.EnableRaisingEvents = false;
            } catch (Exception ex) {
                CoreMessages.ShowWarning("Can not enable filesystem watcher. osu! config path is probably incorrect. Please set the correct path in the Preferences or your overlay might have the wrong position.", "Warning");
                ex.Show();
            }

            state = State.Disabled;
            DisposeOverlay();

            Project?.Deactivate();
        }

        #endregion
    }
}
