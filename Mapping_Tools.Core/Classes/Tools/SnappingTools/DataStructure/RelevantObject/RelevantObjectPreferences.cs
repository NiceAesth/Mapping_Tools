using System;
using System.Collections.Generic;
using System.Linq;
using Mapping_Tools.Classes.MathUtil;
using Mapping_Tools.Classes.SystemTools;

namespace Mapping_Tools.Classes.Tools.SnappingTools.DataStructure.RelevantObject {
    public class RelevantObjectPreferences : BindableBase, ICloneable {
        #region private storage
        private string name;
        private Colour color;
        private double opacity;
        private double thickness;
        private DashStylesEnum dashstyle;
        private double size;

        private bool hasSizeOption;
        #endregion
        public string Name {
            get => name;
            set => Set(ref name, value);
        }

        public Colour Color {
            get => color;
            set => Set(ref color, value);
        }
        public double Opacity {
            get => opacity;
            set => Set(ref opacity, value);
        }
        public double Thickness {
            get => thickness;
            set => Set(ref thickness, value);
        }
        public DashStylesEnum Dashstyle {
            get => dashstyle;
            set => Set(ref dashstyle, value);
        }

        public double Size {
            get => size;
            set => Set(ref size, value);
        }

        public bool HasSizeOption {
            get => hasSizeOption;
            set => Set(ref hasSizeOption, value);
        }

        public static IEnumerable<DashStylesEnum> DashStylesEnumerable => Enum.GetValues(typeof(DashStylesEnum)).Cast<DashStylesEnum>();

        public object Clone() {
            return MemberwiseClone();
        }
    }
}