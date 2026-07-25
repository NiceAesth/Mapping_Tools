using System;
using Mapping_Tools.Classes.SystemTools;
using Mapping_Tools.Classes.Tools.PatternGallery;

namespace Mapping_Tools.Viewmodels {
    public class OsuPatternDetailsVm : BindableBase {
        private string name;

        public string Name {
            get => name;
            set => Set(ref name, value);
        }

        public DateTime CreationTime { get; }

        public DateTime LastUsedTime { get; }

        public int UseCount { get; }

        public int ObjectCount { get; }

        public TimeSpan Duration { get; }

        public double BeatLength { get; }

        public string FileName { get; }

        public OsuPatternDetailsVm(OsuPattern pattern) {
            Name = pattern.Name;
            CreationTime = pattern.CreationTime;
            LastUsedTime = pattern.LastUsedTime;
            UseCount = pattern.UseCount;
            FileName = pattern.FileName;
            ObjectCount = pattern.ObjectCount;
            Duration = pattern.Duration;
            BeatLength = pattern.BeatLength;
        }
    }
}
