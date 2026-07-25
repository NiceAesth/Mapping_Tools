using System;
using System.IO;
using Avalonia;
using Mapping_Tools.Classes.MathUtil;
using Mapping_Tools.Classes.SystemTools;

namespace Mapping_Tools.Classes.Tools.SnappingTools {
    public class CoordinateConverter {
        private double FilebarHeight => 24 * GetDpiMultiplier().Y;

        private double WindowChromeHeight => 24 * GetDpiMultiplier().Y;

        public Box2 EditorBoxOffset = new Box2(0, 1, 0, 1);

        public Vector2 PositionSnapOffset => new Vector2(0.5, 0.5);

        private string[] configLines;

        public Vector2 OsuWindowPosition = Vector2.Zero;

        public Vector2 OsuResolution;

        public bool Fullscreen;

        public bool Letterboxing;

        public Vector2 LetterboxingPosition;

        public Vector2 EditorResolution => OsuResolution - new Vector2(0, FilebarHeight);

        public readonly Vector2 EditorGridResolution = new Vector2(512, 384);

        public CoordinateConverter() {
            Fullscreen = true;
            OsuResolution = new Vector2(1920, 1080);
            Letterboxing = true;
            LetterboxingPosition = new Vector2(0.5, 0.5);
            Initialize();
        }

        public void Initialize() {
            ReadConfig();
        }

        public void ReadConfig() {
            try {
                configLines = File.ReadAllLines(SettingsManager.Settings.OsuConfigPath);

                Fullscreen = FindConfigValue("Fullscreen") == "1";
                if (Fullscreen) {
                    OsuResolution = new Vector2(double.Parse(FindConfigValue("WidthFullscreen")),
                        double.Parse(FindConfigValue("HeightFullscreen")));
                } else {
                    OsuResolution = new Vector2(double.Parse(FindConfigValue("Width")),
                        double.Parse(FindConfigValue("Height")));
                }

                Letterboxing = FindConfigValue("Letterboxing") == "1";
                LetterboxingPosition = new Vector2(double.Parse(FindConfigValue("LetterboxPositionX")),
                    double.Parse(FindConfigValue("LetterboxPositionY")));
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
            }
        }

        private string FindConfigValue(string key) {
            if (configLines == null) {
                throw new Exception("The osu! user config has not been read.");
            }

            foreach (var line in configLines) {
                var split = line.Split('=');
                if (split[0].Trim() == key) {
                    return split[1].Trim();
                }
            }
            throw new Exception($"Can't find the key {key} in osu! user config.");
        }

        public Vector2 ToDpi(Vector2 coord) {
            var multiplier = GetDpiMultiplier();
            return new Vector2(coord.X / multiplier.X, coord.Y / multiplier.Y) + new Vector2(0.1, 0.1);
        }

        public Vector2 GetDpiMultiplier() {
            var window = MainWindow.AppWindow;
            if (window == null)
                return Vector2.One;

            try {
                var origin = window.PointToScreen(new Avalonia.Point(0, 0));
                var probe = window.PointToScreen(new Avalonia.Point(1000, 1000));
                var x = (probe.X - origin.X) / 1000d;
                var y = (probe.Y - origin.Y) / 1000d;
                if (x > 0 && y > 0) {
                    return new Vector2(x, y);
                }
            } catch (Exception ex) {
                Console.WriteLine(ex.Message);
            }

            var scaling = window.RenderScaling;
            return scaling > 0 ? new Vector2(scaling, scaling) : Vector2.One;
        }

        public static Box2 GetScreenBox() {
            var screen = MainWindow.AppWindow?.Screens?.Primary;
            if (screen == null) {
                return new Box2(0, 0, 1920, 1080);
            }

            var bounds = screen.Bounds;
            return new Box2(bounds.X, bounds.Y, bounds.X + bounds.Width, bounds.Y + bounds.Height);
        }

        private bool OsuFillsScreen {
            get {
                var screenBox = GetScreenBox();
                return Fullscreen || Letterboxing || OsuResolution == new Vector2(screenBox.Right, screenBox.Bottom);
            }
        }

        public Box2 GetOsuWindowBox() {
            var chromeAddition = OsuFillsScreen ? Vector2.Zero : new Vector2(2, 2 + WindowChromeHeight);
            return Letterboxing ? GetScreenBox() :
                OsuFillsScreen ? new Box2(Vector2.Zero, OsuResolution) :
                new Box2(OsuWindowPosition, OsuWindowPosition + OsuResolution + chromeAddition);
        }

        public Box2 GetOsuWindowBoxWithoutChrome() {
            var osuWindow = GetOsuWindowBox();
            if (OsuFillsScreen) return osuWindow;

            osuWindow.Top += 1 + WindowChromeHeight;
            osuWindow.Left += 1;
            osuWindow.Right -= 1;
            osuWindow.Bottom -= 1;
            return osuWindow;
        }

        public Box2 GetEditorBox() {
            var osuWindow = GetOsuWindowBoxWithoutChrome();
            osuWindow.Top += FilebarHeight;
            if (!Letterboxing) {
                return AddBox2(osuWindow, EditorBoxOffset);
            }

            var letterboxMultiplier = LetterboxingPosition / 200 + new Vector2(0.5, 0.5);
            var blackSpaceSize = new Vector2(osuWindow.Width, osuWindow.Height) - EditorResolution;
            var letterboxOffset = letterboxMultiplier * blackSpaceSize;
            var letterboxOffset2 = (Vector2.One - letterboxMultiplier) * blackSpaceSize;

            osuWindow.Left += letterboxOffset.X;
            osuWindow.Top += letterboxOffset.Y;
            osuWindow.Right -= letterboxOffset2.X;
            osuWindow.Bottom -= letterboxOffset2.Y;

            return AddBox2(osuWindow, EditorBoxOffset);
        }

        private static Box2 AddBox2(Box2 thisBox2, Box2 otherBox2) {
            return new Box2(
                thisBox2.Left + otherBox2.Left,
                thisBox2.Top + otherBox2.Top,
                thisBox2.Right + otherBox2.Right,
                thisBox2.Bottom + otherBox2.Bottom);
        }

        public Box2 GetEditorGridBox() {
            var editor = GetEditorBox();

            var ratio = editor.Height / 480;

            var gridDimensions = new Vector2(512, 384) * ratio;
            var emptySpace = new Vector2(editor.Width, editor.Height) - gridDimensions;
            var gridOffset = new Vector2(emptySpace.X / 2, emptySpace.Y / 4 * 3);

            editor.Left += gridOffset.X;
            editor.Top += gridOffset.Y;
            editor.Right = editor.Left + gridDimensions.X;
            editor.Bottom = editor.Top + gridDimensions.Y;

            return editor;
        }

        public Vector2 ScreenToEditorCoordinate(Vector2 coord) {
            var editorGridBox = GetEditorGridBox();
            var ratioX = editorGridBox.Width / EditorGridResolution.X;
            var ratioY = editorGridBox.Height / EditorGridResolution.Y;

            return new Vector2((coord.X - PositionSnapOffset.X - editorGridBox.Left) / ratioX, (coord.Y - PositionSnapOffset.Y - editorGridBox.Top) / ratioY);
        }

        public Vector2 EditorToScreenCoordinate(Vector2 coord) {
            var editorGridBox = GetEditorGridBox();
            var ratioX = editorGridBox.Width / EditorGridResolution.X;
            var ratioY = editorGridBox.Height / EditorGridResolution.Y;

            return new Vector2(coord.X * ratioX + editorGridBox.Left, coord.Y * ratioY + editorGridBox.Top) + PositionSnapOffset;
        }

        public Vector2 EditorToRelativeCoordinate(Vector2 coord) {
            var editor = GetEditorBox();

            var ratio = editor.Height / 480;

            var gridDimensions = new Vector2(512, 384) * ratio;
            var emptySpace = new Vector2(editor.Width, editor.Height) - gridDimensions;
            var gridOffset = new Vector2(emptySpace.X / 2, emptySpace.Y / 4 * 3);

            var editorGridBox = GetEditorGridBox();
            var ratioX = editorGridBox.Width / EditorGridResolution.X;
            var ratioY = editorGridBox.Height / EditorGridResolution.Y;

            return new Vector2(coord.X * ratioX, coord.Y * ratioY) + gridOffset;
        }

        public Vector2 ScaleByRatio(Vector2 thing) {
            var editorGridBox = GetEditorGridBox();
            var ratioX = editorGridBox.Width / EditorGridResolution.X;
            var ratioY = editorGridBox.Height / EditorGridResolution.Y;

            return new Vector2(thing.X * ratioX, thing.Y * ratioY);
        }

        public override string ToString() {
            return $"{GetScreenBox()}, {OsuWindowPosition}, {OsuResolution}, {Fullscreen}, {Letterboxing}, {LetterboxingPosition}";
        }
    }
}
