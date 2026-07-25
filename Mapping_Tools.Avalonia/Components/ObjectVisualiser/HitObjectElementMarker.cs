using Avalonia.Media;

namespace Mapping_Tools.Components.ObjectVisualiser {
    public class HitObjectElementMarker {
        public double Progress { get; set; }
        public double Size { get; set; }
        public IBrush Brush { get; set; }

        public HitObjectElementMarker(double progress, double size, IBrush brush) {
            Progress = progress;
            Size = size;
            Brush = brush;
        }
    }
}
