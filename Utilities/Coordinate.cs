using System.Globalization;

namespace SeiveIT.Utilities
{
    public static class Coordinate
    {
        public static string? Format(double? value) => value?.ToString("0.######", CultureInfo.InvariantCulture);

        /// <summary>Reads a decimal number typed with a point or a comma. Blank is allowed and gives null.</summary>
        public static bool TryParse(string? text, double limit, out double? value)
        {
            value = null;
            if (string.IsNullOrWhiteSpace(text))
                return true;
            var normal = text.Trim().Replace(',', '.').Replace('\u2212', '-');
            if (!double.TryParse(normal, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number)
                || !(Math.Abs(number) <= limit))
                return false;
            value = number;
            return true;
        }
    }
}
