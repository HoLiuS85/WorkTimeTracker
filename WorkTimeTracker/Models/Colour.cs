using System;
using System.Windows.Media;

namespace WorkTimeTracker
{
    public struct Colour : IEquatable<Colour>
    {
        public byte A;
        public byte R;
        public byte G;
        public byte B;

        public Colour(byte a, byte r, byte g, byte b)
        {
            A = a;
            R = r;
            G = g;
            B = b;
        }

        public Colour(Color color)
            : this(color.A, color.R, color.G, color.B)
        {
        }

        public Colour(System.Drawing.Color color)
            : this(color.A, color.R, color.G, color.B)
        {
        }

        public static implicit operator Colour(Color color)
        {
            return new Colour(color);
        }

        public static implicit operator Color(Colour colour)
        {
            return Color.FromArgb(colour.A, colour.R, colour.G, colour.B);
        }

        public bool Equals(Colour other)
        {
            return A == other.A && R == other.R && G == other.G && B == other.B;
        }

        public override bool Equals(object obj)
        {
            return obj is Colour other && Equals(other);
        }

        public override int GetHashCode()
        {
            return (A << 24) | (R << 16) | (G << 8) | B;
        }

        public static bool operator ==(Colour left, Colour right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(Colour left, Colour right)
        {
            return !left.Equals(right);
        }

        public override string ToString()
        {
            return Color.FromArgb(A, R, G, B).ToString();
        }
    }
}

