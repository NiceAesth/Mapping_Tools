using System;
using Avalonia;
using Avalonia.Controls;

namespace Mapping_Tools.Views {
    [HiddenTool]
    public abstract class MappingTool : UserControl, IDisposable {
        public static readonly StyledProperty<bool> IsActiveProperty =
            AvaloniaProperty.Register<MappingTool, bool>(nameof(IsActive));

        public bool IsActive {
            get => GetValue(IsActiveProperty);
            set => SetValue(IsActiveProperty, value);
        }

        public virtual void Activate() {
            IsActive = true;
        }

        public virtual void Deactivate() {
            IsActive = false;
        }

        public virtual void Dispose() {
            IsActive = false;
        }
    }
}
