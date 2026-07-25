using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Editor_Reader;
using Mapping_Tools.Classes;
using Mapping_Tools.Classes.BeatmapHelper;
using Mapping_Tools.Classes.MathUtil;
using Mapping_Tools.Classes.SystemTools;
using Mapping_Tools.Classes.ToolHelpers;
using Mapping_Tools.Classes.Tools.SlideratorStuff;
using Mapping_Tools.Components.Domain;
using Newtonsoft.Json;
using SkiaSharp;
using HitObject = Mapping_Tools.Classes.BeatmapHelper.HitObject;

namespace Mapping_Tools.Viewmodels {
    public class SliderPicturatorVm : BindableBase {
        #region Properties

        private static readonly FilePickerFileType ImageFileType = new("Image files") {
            Patterns = new[] {
                "*.png", "*.PNG", "*.jpg", "*.JPG", "*.jpeg", "*.JPEG", "*.bmp", "*.BMP",
                "*.gif", "*.GIF", "*.webp", "*.WEBP", "*.ico", "*.ICO"
            },
            AppleUniformTypeIdentifiers = new[] { "public.image" },
            MimeTypes = new[] { "image/*" }
        };

        private CancellationTokenSource previewTokenSource;
        private readonly object previewTokenLock = new();

        private bool isProcessingPreview;
        [JsonIgnore]
        public bool IsProcessingPreview {
            get => isProcessingPreview;
            set => Set(ref isProcessingPreview, value);
        }

        [JsonIgnore]
        public string Path { get; set; }

        [JsonIgnore]
        public bool Quick { get; set; }

        private long viewportSize;
        public long ViewportSize {
            get => viewportSize;
            set => Set(ref viewportSize, value);
        }

        private int quality;
        public int Quality {
            get => quality;
            set {
                if (Set(ref quality, value)) {
                    RegeneratePreview();
                }
            }
        }

        private long segmentCount;
        public long SegmentCount {
            get => segmentCount;
            set => Set(ref segmentCount, value);
        }

        [JsonIgnore]
        public IEnumerable<long> ViewportSizes => new List<long> { 16384, 32768 };

        private double yResolution;
        public double YResolution {
            get => yResolution;
            set => Set(ref yResolution, value);
        }

        private double sliderStartX;
        public double SliderStartX {
            get => sliderStartX;
            set => Set(ref sliderStartX, value);
        }

        private double sliderStartY;
        public double SliderStartY {
            get => sliderStartY;
            set => Set(ref sliderStartY, value);
        }

        private double imageStartX;
        public double ImageStartX {
            get => imageStartX;
            set => Set(ref imageStartX, value);
        }

        private double imageStartY;
        public double ImageStartY {
            get => imageStartY;
            set => Set(ref imageStartY, value);
        }

        [JsonIgnore]
        public IEnumerable<Colour> AvailableColors {
            get {
                try {
                    var path = MainWindow.AppWindow.GetCurrentMaps()[0];
                    var beatmap = new BeatmapEditor(path).Beatmap;
                    var comboColors = beatmap.ComboColours;

                    if (comboColors.Count == 0) {
                        comboColors = ComboColour.GetDefaultComboColours().ToList();
                    }

                    var availableColors = comboColors.Select(comboColor => Colour.FromRgb(comboColor.Color.R, comboColor.Color.G, comboColor.Color.B));
                    if (beatmap.SpecialColours.ContainsKey("SliderTrackOverride")) {
                        var tempColor = beatmap.SpecialColours["SliderTrackOverride"].Color;
                        availableColors = availableColors.Append(Colour.FromRgb(tempColor.R, tempColor.G, tempColor.B));
                    }

                    return availableColors.ToList();
                } catch (Exception e) {
                    Console.WriteLine(e);
                    return Enumerable.Empty<Colour>();
                }
            }
        }

        private bool useMapComboColors;
        public bool UseMapComboColors {
            get => useMapComboColors;
            set {
                if (Set(ref useMapComboColors, value)) {
                    CurrentTrackColor = value ? ComboColor : Colour.FromRgb(TrackColorPickerColor.R, TrackColorPickerColor.G, TrackColorPickerColor.B);
                    RaisePropertyChanged(nameof(ShouldShowCcPicker));
                    RaisePropertyChanged(nameof(ShouldShowPalette));
                }
            }
        }

        private Colour currentTrackColor;
        public Colour CurrentTrackColor {
            get => currentTrackColor;
            set {
                if (Set(ref currentTrackColor, value)) {
                    RegeneratePreview();
                }
            }
        }

        private Colour comboColor;
        public Colour ComboColor {
            get => comboColor;
            set {
                if (Set(ref comboColor, value)) {
                    RaisePropertyChanged(nameof(PickedComboColor));

                    if (UseMapComboColors) {
                        CurrentTrackColor = value;
                    }
                }
            }
        }

        [JsonIgnore]
        public Colour PickedComboColor => ComboColor;

        private Colour trackColorPickerColor;
        public Colour TrackColorPickerColor {
            get => trackColorPickerColor;
            set {
                if (Set(ref trackColorPickerColor, value) && !UseMapComboColors) {
                    CurrentTrackColor = Colour.FromRgb(value.R, value.G, value.B);
                    RegeneratePreview();
                }
            }
        }

        private Colour borderColor;
        public Colour BorderColor {
            get => borderColor;
            set {
                if (Set(ref borderColor, value)) {
                    RegeneratePreview();
                }
            }
        }

        [JsonIgnore]
        public bool ShouldShowCcPicker => UseMapComboColors;

        [JsonIgnore]
        public bool ShouldShowPalette => !UseMapComboColors;

        private double timeCode;
        public double TimeCode {
            get => timeCode;
            set => Set(ref timeCode, value);
        }

        private double duration;
        public double Duration {
            get => duration;
            set => Set(ref duration, value);
        }

        [JsonIgnore]
        public CommandImplementation UploadFileCommand { get; }

        private SKBitmap bm;
        [JsonIgnore]
        public SKBitmap Bm {
            get => bm;
            set => Set(ref bm, value);
        }

        private Avalonia.Media.Imaging.Bitmap bmImage;
        [JsonIgnore]
        public Avalonia.Media.Imaging.Bitmap BmImage {
            get => bmImage;
            set => Set(ref bmImage, value);
        }

        private string pictureFile;
        public string PictureFile {
            get => pictureFile;
            set {
                Set(ref pictureFile, value);
                LoadPicture(value);
                RaisePropertyChanged(nameof(Bm));
                RegeneratePreview();
            }
        }

        private bool blackOn;
        public bool BlackOn {
            get => blackOn;
            set {
                if (Set(ref blackOn, value)) {
                    RegeneratePreview();
                }
            }
        }

        private bool borderOn;
        public bool BorderOn {
            get => borderOn;
            set {
                if (Set(ref borderOn, value)) {
                    RegeneratePreview();
                }
            }
        }

        private bool redOn;
        public bool RedOn {
            get => redOn;
            set {
                if (Set(ref redOn, value)) {
                    RegeneratePreview();
                }
            }
        }

        private bool greenOn;
        public bool GreenOn {
            get => greenOn;
            set {
                if (Set(ref greenOn, value)) {
                    RegeneratePreview();
                }
            }
        }

        private bool blueOn;
        public bool BlueOn {
            get => blueOn;
            set {
                if (Set(ref blueOn, value)) {
                    RegeneratePreview();
                }
            }
        }

        private bool alphaOn;
        public bool AlphaOn {
            get => alphaOn;
            set {
                if (Set(ref alphaOn, value)) {
                    RegeneratePreview();
                }
            }
        }

        private bool setBeatmapColors;
        public bool SetBeatmapColors {
            get => setBeatmapColors;
            set => Set(ref setBeatmapColors, value);
        }

        private HitObject selectedSlider;
        public HitObject SelectedSlider {
            get => selectedSlider;
            set {
                if (Set(ref selectedSlider, value)) {
                    RegeneratePreview();
                }
            }
        }

        [JsonIgnore]
        public CommandImplementation ImportCommand { get; }

        [JsonIgnore]
        public CommandImplementation RemoveCommand { get; }

        #endregion

        public SliderPicturatorVm() {
            MainWindow.AppWindow.OnUpdateCurrentBeatmap += HandleCurrentBeatmapUpdate;
            ViewportSize = 32768;
            TimeCode = 0;
            Duration = 1;
            YResolution = 1080;
            SliderStartX = 256;
            SliderStartY = 192;
            ImageStartX = 0;
            ImageStartY = 0;
            BlackOn = true;
            BorderOn = true;
            RedOn = true;
            GreenOn = true;
            BlueOn = true;
            AlphaOn = true;
            SetBeatmapColors = true;
            UseMapComboColors = false;
            ComboColor = Colour.FromRgb(0, 0, 0);
            SegmentCount = 0;
            Quality = 1;
            TrackColorPickerColor = Colour.FromArgb(255, 255, 255, 255);
            BorderColor = Colour.FromArgb(255, 255, 255, 255);
            BmImage = null;
            Bm = null;
            SelectedSlider = null;

            UploadFileCommand = new CommandImplementation(_ => SetFile());
            ImportCommand = new CommandImplementation(_ => Import(
                IOHelper.GetCurrentBeatmapOrCurrentBeatmap(false)
            ));
            RemoveCommand = new CommandImplementation(_ => SelectedSlider = null);
        }

        private void LoadPicture(string path) {
            var old = Bm;

            try {
                Bm = string.IsNullOrEmpty(path) || !File.Exists(path) ? null : SliderPicturator.LoadBitmap(path);
            } catch (Exception e) {
                Console.WriteLine(e);
                Bm = null;
            }

            old?.Dispose();
        }

        public void RegeneratePreview() {
            if (Bm == null) {
                return;
            }

            CancellationToken ct;
            lock (previewTokenLock) {
                if (previewTokenSource is not null) {
                    previewTokenSource.Cancel();
                    previewTokenSource.Dispose();
                }

                previewTokenSource = new CancellationTokenSource();
                ct = previewTokenSource.Token;
            }

            // Raise property changed for the load indicator in the preview
            IsProcessingPreview = true;
            SKBitmap image = Bm.Copy();
            SKColor ctc = new SKColor(CurrentTrackColor.R, CurrentTrackColor.G, CurrentTrackColor.B, CurrentTrackColor.A);
            SKColor bc = new SKColor(BorderColor.R, BorderColor.G, BorderColor.B);
            HitObject ss = SelectedSlider?.DeepCopy();
            bool blackOffArg = !BlackOn;
            bool borderOffArg = !BorderOn;
            bool opaqueOffArg = !AlphaOn;
            bool rArg = RedOn;
            bool gArg = GreenOn;
            bool bArg = BlueOn;
            int qualityArg = Quality;

            Task.Run(() => {
                (SKBitmap newBm, long segments) = SliderPicturator.Recolor(image, ctc, bc, new SKColor(0, 0, 0), ss,
                    blackOffArg, borderOffArg, opaqueOffArg, rArg, gArg, bArg, qualityArg);

                byte[] png = SliderPicturator.EncodePng(newBm);
                newBm.Dispose();
                image.Dispose();

                // Send the new preview to the main thread
                Dispatcher.UIThread.Invoke(() => {
                    using var stream = new MemoryStream(png);
                    var oldImage = BmImage;
                    BmImage = new Avalonia.Media.Imaging.Bitmap(stream);
                    oldImage?.Dispose();
                    SegmentCount = segments;
                    RaisePropertyChanged(nameof(BmImage));
                });
            }, ct).ContinueWith(task => {
                // Show the error if one occured while generating preview
                if (task.IsFaulted) {
                    task.Exception.Show();
                }

                // Stop the processing indicator
                Dispatcher.UIThread.Invoke(() => {
                    IsProcessingPreview = false;
                });
            }, ct);
        }

        private void HandleCurrentBeatmapUpdate(object sender, string currentBeatmaps) {
            RaisePropertyChanged(nameof(AvailableColors));
        }

        private void SetFile() {
            var path = UiThreadHelper.RunSync(async () => {
                var files = await MainWindow.AppWindow.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions {
                    Title = "Select an image",
                    AllowMultiple = false,
                    FileTypeFilter = new[] { ImageFileType }
                });
                return files.Count > 0 ? files[0].TryGetLocalPath() : null;
            });

            if (!string.IsNullOrEmpty(path)) {
                PictureFile = path;
            }
        }

        public void Import(string path) {
            try {
                EditorReader reader = EditorReaderStuff.GetFullEditorReaderOrNot(out var editorReaderException1);

                if (editorReaderException1 != null) {
                    throw new Exception("Could not fetch selected hit object.", editorReaderException1);
                }

                EditorReaderStuff.GetNewestVersionOrNot(path, reader, out var selected, out var editorReaderException2);
                List<HitObject> markedObjects = selected;

                if (editorReaderException2 != null) {
                    throw new Exception("Could not fetch selected hit object.", editorReaderException2);
                }

                if (markedObjects == null || markedObjects.Count(o => o.IsSlider) == 0) return;

                SelectedSlider = markedObjects.Find(s => s.IsSlider);
            } catch (Exception ex) {
                ex.Show();
            }
        }
    }
}
