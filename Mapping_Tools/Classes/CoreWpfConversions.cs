using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Mapping_Tools.Classes.MathUtil;
using Mapping_Tools.Classes.SystemTools;

namespace Mapping_Tools.Classes {
    public static class CoreWpfConversions {
        public static Color ToMediaColor(this Colour colour) {
            return Color.FromArgb(colour.A, colour.R, colour.G, colour.B);
        }

        public static Colour ToColour(this Color color) {
            return Colour.FromArgb(color.A, color.R, color.G, color.B);
        }

        public static Key ToWpfKey(this Keys key) {
            return (Key) (int) key;
        }

        public static Keys ToKeys(this Key key) {
            return (Keys) (int) key;
        }

        public static ModifierKeys ToWpfModifiers(this KeyModifiers modifiers) {
            return (ModifierKeys) (int) modifiers;
        }

        public static KeyModifiers ToKeyModifiers(this ModifierKeys modifiers) {
            return (KeyModifiers) (int) modifiers;
        }

        public static Rect ToWpfRect(this Rect2 rect) {
            return new Rect(rect.X, rect.Y, rect.Width, rect.Height);
        }

        public static Rect2 ToRect2(this Rect rect) {
            return new Rect2(rect.X, rect.Y, rect.Width, rect.Height);
        }
    }
}
