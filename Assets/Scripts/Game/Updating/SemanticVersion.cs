using System;

namespace Okey.Game.Updating
{
    /// <summary>
    /// Immutable Semantic Versioning (SemVer 2.0) value object supporting Unity two-part ("1.0")
    /// and GitHub tag ("v1.0.0", "v1.2.0-beta.1") formats.
    /// </summary>
    public readonly struct SemanticVersion : IComparable<SemanticVersion>, IComparable, IEquatable<SemanticVersion>
    {
        public int Major { get; }
        public int Minor { get; }
        public int Patch { get; }
        public string Prerelease { get; }
        public bool IsPrerelease => !string.IsNullOrEmpty(Prerelease);

        public SemanticVersion(int major, int minor, int patch = 0, string prerelease = "")
        {
            if (major < 0) throw new ArgumentOutOfRangeException(nameof(major));
            if (minor < 0) throw new ArgumentOutOfRangeException(nameof(minor));
            if (patch < 0) throw new ArgumentOutOfRangeException(nameof(patch));
            Major = major;
            Minor = minor;
            Patch = patch;
            Prerelease = string.IsNullOrWhiteSpace(prerelease) ? string.Empty : prerelease.Trim();
        }

        public static bool TryParse(string raw, out SemanticVersion version)
        {
            version = default;
            if (string.IsNullOrWhiteSpace(raw)) return false;

            string text = raw.Trim();
            if (text.StartsWith("release-", StringComparison.OrdinalIgnoreCase))
                text = text.Substring("release-".Length).Trim();
            if (text.Length > 0 && (text[0] == 'v' || text[0] == 'V'))
                text = text.Substring(1).Trim();
            if (text.Length == 0) return false;

            int plusIndex = text.IndexOf('+');
            if (plusIndex >= 0) text = text.Substring(0, plusIndex);

            string prerelease = string.Empty;
            int dashIndex = text.IndexOf('-');
            if (dashIndex >= 0)
            {
                prerelease = text.Substring(dashIndex + 1).Trim();
                text = text.Substring(0, dashIndex);
                if (prerelease.Length == 0) return false;
            }

            string[] parts = text.Split('.');
            if (parts.Length < 1 || parts.Length > 4) return false;
            if (!TryParseSegment(parts[0], out int major)) return false;
            int minor = 0;
            int patch = 0;
            if (parts.Length >= 2 && !TryParseSegment(parts[1], out minor)) return false;
            if (parts.Length >= 3 && !TryParseSegment(parts[2], out patch)) return false;
            if (parts.Length == 4 && !TryParseSegment(parts[3], out _)) return false;

            version = new SemanticVersion(major, minor, patch, prerelease);
            return true;
        }

        static bool TryParseSegment(string segment, out int value)
        {
            value = 0;
            if (string.IsNullOrEmpty(segment)) return false;
            for (int i = 0; i < segment.Length; i++)
                if (segment[i] < '0' || segment[i] > '9') return false;
            return int.TryParse(segment, out value) && value >= 0;
        }

        public int CompareTo(SemanticVersion other)
        {
            int c = Major.CompareTo(other.Major);
            if (c != 0) return c;
            c = Minor.CompareTo(other.Minor);
            if (c != 0) return c;
            c = Patch.CompareTo(other.Patch);
            if (c != 0) return c;

            string a = Prerelease ?? string.Empty;
            string b = other.Prerelease ?? string.Empty;
            if (a.Length == 0 && b.Length == 0) return 0;
            if (a.Length == 0) return 1;  // Stable release > prerelease
            if (b.Length == 0) return -1;

            string[] aParts = a.Split('.');
            string[] bParts = b.Split('.');
            int count = Math.Min(aParts.Length, bParts.Length);
            for (int i = 0; i < count; i++)
            {
                bool aNum = int.TryParse(aParts[i], out int ai);
                bool bNum = int.TryParse(bParts[i], out int bi);
                if (aNum && bNum)
                {
                    int nc = ai.CompareTo(bi);
                    if (nc != 0) return nc;
                }
                else if (aNum != bNum)
                {
                    return aNum ? -1 : 1;
                }
                else
                {
                    int sc = string.Compare(aParts[i], bParts[i], StringComparison.Ordinal);
                    if (sc != 0) return sc;
                }
            }
            return aParts.Length.CompareTo(bParts.Length);
        }

        public int CompareTo(object obj) =>
            obj is SemanticVersion other ? CompareTo(other) : throw new ArgumentException("SemanticVersion bekleniyor.", nameof(obj));

        public bool Equals(SemanticVersion other) => CompareTo(other) == 0;
        public override bool Equals(object obj) => obj is SemanticVersion other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Major, Minor, Patch, Prerelease ?? string.Empty);

        public static bool operator ==(SemanticVersion left, SemanticVersion right) => left.Equals(right);
        public static bool operator !=(SemanticVersion left, SemanticVersion right) => !left.Equals(right);
        public static bool operator <(SemanticVersion left, SemanticVersion right) => left.CompareTo(right) < 0;
        public static bool operator >(SemanticVersion left, SemanticVersion right) => left.CompareTo(right) > 0;
        public static bool operator <=(SemanticVersion left, SemanticVersion right) => left.CompareTo(right) <= 0;
        public static bool operator >=(SemanticVersion left, SemanticVersion right) => left.CompareTo(right) >= 0;

        public string ToTagString() => "v" + ToString();
        public override string ToString() =>
            string.IsNullOrEmpty(Prerelease) ? $"{Major}.{Minor}.{Patch}" : $"{Major}.{Minor}.{Patch}-{Prerelease}";
    }
}
