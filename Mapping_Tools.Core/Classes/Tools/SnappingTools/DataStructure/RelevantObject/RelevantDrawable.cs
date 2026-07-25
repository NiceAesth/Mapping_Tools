using Mapping_Tools.Classes.MathUtil;
using Mapping_Tools.Classes.Tools.SnappingTools.Serialization;

namespace Mapping_Tools.Classes.Tools.SnappingTools.DataStructure.RelevantObject {
    public abstract class RelevantDrawable : RelevantObject, IRelevantDrawable {
        public abstract string PreferencesName { get; }

        public abstract double DistanceTo(Vector2 point);

        public abstract Vector2 NearestPoint(Vector2 point);

        public abstract bool Intersection(IRelevantObject other, out Vector2[] intersections);

        public RelevantObjectPreferences GetRelevantObjectPreferences(SnappingToolsPreferences preferences) {
            return preferences.GetReleventObjectPreferences(PreferencesName);
        }
    }
}
