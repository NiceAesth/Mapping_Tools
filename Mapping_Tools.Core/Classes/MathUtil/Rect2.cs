using System;
using System.ComponentModel;
using System.Globalization;

namespace Mapping_Tools.Classes.MathUtil {
    [TypeConverter(typeof(Rect2TypeConverter))]
    public struct Rect2 : IEquatable<Rect2> {
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }

        public Rect2(double x, double y, double width, double height) {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public static Rect2 Parse(string value) {
            if (value == null) {
                throw new ArgumentNullException(nameof(value));
            }

            var split = value.Split(',');
            if (split.Length != 4) {
                throw new FormatException($"Invalid rect string: {value}");
            }

            return new Rect2(
                double.Parse(split[0], CultureInfo.InvariantCulture),
                double.Parse(split[1], CultureInfo.InvariantCulture),
                double.Parse(split[2], CultureInfo.InvariantCulture),
                double.Parse(split[3], CultureInfo.InvariantCulture));
        }

        public override string ToString() {
            return string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3}", X, Y, Width, Height);
        }

        public bool Equals(Rect2 other) {
            return X.Equals(other.X) && Y.Equals(other.Y) && Width.Equals(other.Width) && Height.Equals(other.Height);
        }

        public override bool Equals(object obj) {
            return obj is Rect2 other && Equals(other);
        }

        public override int GetHashCode() {
            return HashCode.Combine(X, Y, Width, Height);
        }

        public static bool operator ==(Rect2 left, Rect2 right) {
            return left.Equals(right);
        }

        public static bool operator !=(Rect2 left, Rect2 right) {
            return !left.Equals(right);
        }
    }

    public class Rect2TypeConverter : TypeConverter {
        public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) {
            return sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value) {
            if (value is string str) {
                return Rect2.Parse(str);
            }
            return base.ConvertFrom(context, culture, value);
        }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType) {
            if (destinationType == typeof(string) && value is Rect2 rect) {
                return rect.ToString();
            }
            return base.ConvertTo(context, culture, value, destinationType);
        }
    }
}
