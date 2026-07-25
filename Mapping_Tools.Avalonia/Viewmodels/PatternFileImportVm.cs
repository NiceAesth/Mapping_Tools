using Mapping_Tools.Classes.SystemTools;

namespace Mapping_Tools.Viewmodels {
    public class PatternFileImportVm : BindableBase {
        private string name = string.Empty;
        private string filePath = string.Empty;
        private string filter = string.Empty;
        private double startTime = -1;
        private double endTime = -1;

        public string Name {
            get => name;
            set => Set(ref name, value);
        }

        public string FilePath {
            get => filePath;
            set => Set(ref filePath, value);
        }

        public string Filter {
            get => filter;
            set => Set(ref filter, value);
        }

        public double StartTime {
            get => startTime;
            set => Set(ref startTime, value);
        }

        public double EndTime {
            get => endTime;
            set => Set(ref endTime, value);
        }
    }
}
