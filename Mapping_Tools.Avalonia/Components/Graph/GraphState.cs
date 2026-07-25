using System.Collections.Generic;

namespace Mapping_Tools.Components.Graph {
    /// <summary>
    /// This class is meant to contain all the defining information for a <see cref="Graph"/> instance.
    /// You can use this for serialization or to transport information of a <see cref="Graph"/> between threads.
    /// </summary>
    public class GraphState {
        public List<AnchorState> Anchors { get; set; }

        public double MinX { get; set; }

        public double MinY { get; set; }

        public double MaxX { get; set; } = 1;

        public double MaxY { get; set; } = 1;

        public double GetValue(double x) {
            return AnchorCollection.GetValue(x, Anchors);
        }

        public double GetDerivative(double x) {
            return AnchorCollection.GetDerivative(x, Anchors);
        }

        public double GetIntegral(double t1, double t2) {
            return AnchorCollection.GetIntegral(t1, t2, Anchors);
        }
    }
}
