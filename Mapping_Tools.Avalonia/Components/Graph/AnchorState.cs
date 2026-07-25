using Mapping_Tools.Classes.MathUtil;
using Mapping_Tools.Components.Graph.Interpolation;
using Mapping_Tools.Components.Graph.Interpolation.Interpolators;

namespace Mapping_Tools.Components.Graph {
    public class AnchorState : IGraphAnchor {
        public Vector2 Pos { get; set; }

        public IGraphInterpolator Interpolator { get; set; } = new LinearInterpolator();

        public double Tension { get; set; }

        public Anchor GetAnchor() {
            return new Anchor(null, Pos, Interpolator) {Tension = Tension};
        }
    }
}
