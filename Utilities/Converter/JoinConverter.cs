using System.Globalization;

namespace SeiveIT.Utilities.Converter
{
    public class JoinConverter : IMultiValueConverter
    {
        public object Convert(object[]? values, Type targetType, object? parameter, CultureInfo culture)
        {
            var parts = (values ?? [])
                .Select(v => v is DateTime date ? date.ToString("dd MMM, yyyy", culture) : v as string)
                .Where(v => !string.IsNullOrWhiteSpace(v));
            return string.Join(" \u00B7 ", parts);
        }

        public object[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
