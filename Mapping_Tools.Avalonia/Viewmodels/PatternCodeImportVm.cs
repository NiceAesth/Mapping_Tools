using System;
using System.Collections.Generic;
using System.Linq;
using Mapping_Tools.Classes.BeatmapHelper.Enums;
using Mapping_Tools.Classes.SystemTools;

namespace Mapping_Tools.Viewmodels {
    public class PatternCodeImportVm : BindableBase {
        private string name = string.Empty;
        private string hitObjects = string.Empty;
        private string timingPoints = string.Empty;
        private double globalSv = 1.4;
        private GameMode gameMode = GameMode.Standard;

        public string Name {
            get => name;
            set => Set(ref name, value);
        }

        public string HitObjects {
            get => hitObjects;
            set => Set(ref hitObjects, value);
        }

        public string TimingPoints {
            get => timingPoints;
            set => Set(ref timingPoints, value);
        }

        public double GlobalSv {
            get => globalSv;
            set => Set(ref globalSv, value);
        }

        public GameMode GameMode {
            get => gameMode;
            set => Set(ref gameMode, value);
        }

        public IEnumerable<GameMode> GameModes => Enum.GetValues(typeof(GameMode)).Cast<GameMode>();
    }
}
