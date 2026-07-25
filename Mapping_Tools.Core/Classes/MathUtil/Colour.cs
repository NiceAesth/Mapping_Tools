using System;
using System.ComponentModel;
using System.Globalization;

namespace Mapping_Tools.Classes.MathUtil {
    [TypeConverter(typeof(ColourTypeConverter))]
    public struct Colour : IEquatable<Colour> {
        public byte A { get; set; }
        public byte R { get; set; }
        public byte G { get; set; }
        public byte B { get; set; }

        public static Colour FromRgb(byte r, byte g, byte b) {
            return new Colour { A = 255, R = r, G = g, B = b };
        }

        public static Colour FromArgb(byte a, byte r, byte g, byte b) {
            return new Colour { A = a, R = r, G = g, B = b };
        }

        public static Colour Parse(string value) {
            if (value == null) {
                throw new ArgumentNullException(nameof(value));
            }

            var str = value.Trim();
            if (!str.StartsWith("#", StringComparison.Ordinal)) {
                throw new FormatException($"Invalid colour string: {value}");
            }

            str = str.Substring(1);
            switch (str.Length) {
                case 6:
                    return FromRgb(
                        byte.Parse(str.Substring(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture),
                        byte.Parse(str.Substring(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture),
                        byte.Parse(str.Substring(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                case 8:
                    return FromArgb(
                        byte.Parse(str.Substring(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture),
                        byte.Parse(str.Substring(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture),
                        byte.Parse(str.Substring(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture),
                        byte.Parse(str.Substring(6, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                default:
                    throw new FormatException($"Invalid colour string: {value}");
            }
        }

        public static Colour White => FromRgb(255, 255, 255);

        public override string ToString() {
            return $"#{A:X2}{R:X2}{G:X2}{B:X2}";
        }

        public bool Equals(Colour other) {
            return A == other.A && R == other.R && G == other.G && B == other.B;
        }

        public override bool Equals(object obj) {
            return obj is Colour other && Equals(other);
        }

        public override int GetHashCode() {
            return (A << 24) | (R << 16) | (G << 8) | B;
        }

        public static bool operator ==(Colour left, Colour right) {
            return left.Equals(right);
        }

        public static bool operator !=(Colour left, Colour right) {
            return !left.Equals(right);
        }
    }

    public class ColourTypeConverter : TypeConverter {
        public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) {
            return sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value) {
            if (value is string str) {
                return Colour.Parse(str);
            }
            return base.ConvertFrom(context, culture, value);
        }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType) {
            if (destinationType == typeof(string) && value is Colour colour) {
                return colour.ToString();
            }
            return base.ConvertTo(context, culture, value, destinationType);
        }
    }
}
