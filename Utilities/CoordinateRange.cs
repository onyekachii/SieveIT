using System.Text.RegularExpressions;

namespace SeiveIT.Utilities
{
    public static partial class CoordinateRange
    {
        [GeneratedRegex(@"^(-?[^-]+)?-(-?[^-]+)?$")]
        private static partial Regex Pattern();

        public static string Format(string? lower, string? higher) => $"{lower?.Trim()}-{higher?.Trim()}";

        public static (string? Lower, string? Higher) Parse(string? stored)
        {
            if (string.IsNullOrWhiteSpace(stored))
                return (null, null);
            var match = Pattern().Match(stored);
            if (!match.Success)
                return (stored, null);
            return (Part(match.Groups[1]), Part(match.Groups[2]));
        }

        public static string? Display(string? stored)
        {
            var (lower, higher) = Parse(stored);
            return lower is not null && higher is not null ? $"{lower} to {higher}" : lower ?? higher;
        }

        static string? Part(Group group) => string.IsNullOrWhiteSpace(group.Value) ? null : group.Value.Trim();
    }
}
