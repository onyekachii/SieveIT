using System.Globalization;

namespace SeiveIT.Controls
{
    public static class Sizing
    {
        public static readonly double Scale = DeviceInfo.Platform == DevicePlatform.MacCatalyst ? 1 / 0.77 : 1;
        public static readonly bool IsTouch = DeviceInfo.Idiom != DeviceIdiom.Desktop;
        public static double CompactWidth => 860 * Scale;

        public static double Dp(double value) => Math.Round(value * Scale, 1);

        public static Thickness Inset(string value)
        {
            var parts = value.Split(',').Select(p => Dp(double.Parse(p, CultureInfo.InvariantCulture))).ToArray();
            return parts.Length switch
            {
                1 => new Thickness(parts[0]),
                2 => new Thickness(parts[0], parts[1]),
                _ => new Thickness(parts[0], parts[1], parts[2], parts[3])
            };
        }

        public static Size Popup(double width, double height)
        {
            if (IsTouch)
                height += 70;
            var window = Application.Current?.Windows.FirstOrDefault();
            if (window is null || window.Width <= 0 || window.Height <= 0)
                return new Size(Dp(width), Dp(height));
            return new Size(Math.Min(Dp(width), window.Width - 24), Math.Min(Dp(height), window.Height - 120));
        }

        public static ColumnDefinitionCollection Columns(string value)
        {
            var columns = new ColumnDefinitionCollection();
            foreach (var part in value.Split(',').Select(p => p.Trim()))
            {
                var width = part.EndsWith('*')
                    ? new GridLength(part.Length == 1 ? 1 : double.Parse(part[..^1], CultureInfo.InvariantCulture), GridUnitType.Star)
                    : new GridLength(Dp(double.Parse(part, CultureInfo.InvariantCulture)));
                columns.Add(new ColumnDefinition(width));
            }
            return columns;
        }
    }

    [ContentProperty(nameof(Value))]
    [AcceptEmptyServiceProvider]
    public class DpExtension : IMarkupExtension<object>
    {
        public double Value { get; set; }
        public double Touch { get; set; }

        public object ProvideValue(IServiceProvider serviceProvider) =>
            Sizing.Dp(Sizing.IsTouch && Touch > 0 ? Touch : Value);
    }

    [ContentProperty(nameof(Value))]
    [AcceptEmptyServiceProvider]
    public class InsetExtension : IMarkupExtension<object>
    {
        public string Value { get; set; } = "0";
        public string? Phone { get; set; }

        public object ProvideValue(IServiceProvider serviceProvider) =>
            Sizing.Inset(Phone is not null && DeviceInfo.Idiom == DeviceIdiom.Phone ? Phone : Value);
    }
}
