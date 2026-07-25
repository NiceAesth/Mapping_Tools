using System.Collections.Generic;
using Avalonia.Layout;

namespace Mapping_Tools.Components.Graph.Markers {
    public interface IMarkerGenerator {
        IEnumerable<GraphMarker> GenerateMarkers(double start, double end, Orientation orientation, int maxMarkers);
    }
}
