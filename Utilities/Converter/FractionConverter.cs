using System.Globalization;

namespace SeiveIT.Utilities.Converter
{
    public class FractionConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var (name, token) = Classify(System.Convert.ToDouble(value ?? 0, CultureInfo.InvariantCulture));
            if (targetType == typeof(string))
                return name;
            return Application.Current!.Resources.TryGetValue(token, out var color) ? color : null;
        }

        static (string Name, string Token) Classify(double phi) => phi switch
        {
            <= -1 => ("Gravel", "FractionGravel"),
            <= 0 => ("Very coarse sand", "FractionSand"),
            <= 1 => ("Coarse sand", "FractionSand"),
            <= 2 => ("Medium sand", "FractionSand"),
            <= 3 => ("Fine sand", "FractionSand"),
            <= 4 => ("Very fine sand", "FractionSand"),
            <= 8 => ("Silt", "FractionFines"),
            _ => ("Clay", "FractionFines")
        };

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
