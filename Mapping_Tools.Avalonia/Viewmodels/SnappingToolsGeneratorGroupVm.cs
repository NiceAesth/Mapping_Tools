using System.Collections.Generic;
using System.Collections.ObjectModel;
using Mapping_Tools.Classes.SystemTools;
using Mapping_Tools.Classes.Tools.SnappingTools.DataStructure.RelevantObjectGenerators;
using Mapping_Tools.Classes.Tools.SnappingTools.DataStructure.RelevantObjectGenerators.GeneratorTypes;

namespace Mapping_Tools.Viewmodels {
    public class SnappingToolsGeneratorGroupVm : BindableBase {
        private bool isExpanded = true;
        private bool isVisible = true;
        private string itemCountText;

        public GeneratorType GeneratorType { get; }

        public string Name => GeneratorType.ToString();

        public ObservableCollection<RelevantObjectsGenerator> Generators { get; }

        public bool IsExpanded {
            get => isExpanded;
            set => Set(ref isExpanded, value);
        }

        public bool IsVisible {
            get => isVisible;
            set => Set(ref isVisible, value);
        }

        public string ItemCountText {
            get => itemCountText;
            private set => Set(ref itemCountText, value);
        }

        public SnappingToolsGeneratorGroupVm(GeneratorType generatorType) {
            GeneratorType = generatorType;
            Generators = new ObservableCollection<RelevantObjectsGenerator>();
            UpdateItemCount();
        }

        public void SetGenerators(IEnumerable<RelevantObjectsGenerator> generators) {
            Generators.Clear();
            foreach (var generator in generators) {
                Generators.Add(generator);
            }

            IsVisible = Generators.Count > 0;
            UpdateItemCount();
        }

        private void UpdateItemCount() {
            ItemCountText = $"{Generators.Count} item(s)";
        }
    }

    public class SnappingToolsGeneratorGroupComparer : IComparer<SnappingToolsGeneratorGroupVm> {
        public int Compare(SnappingToolsGeneratorGroupVm x, SnappingToolsGeneratorGroupVm y) {
            if (x == null && y == null) {
                return 0;
            }

            if (x == null) {
                return -1;
            }

            if (y == null) {
                return 1;
            }

            return x.GeneratorType.CompareTo(y.GeneratorType);
        }
    }
}
