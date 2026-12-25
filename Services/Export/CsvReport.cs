using System.Globalization;
using System.Text;
using SeiveIT.Utilities;

namespace SeiveIT.Services.Export
{
    public static class CsvReport
    {
        public static byte[] Create(Report report)
        {
            var csv = new StringBuilder();
            AddLine(csv, "Project", "Outcrop", "Formation", "Basin", "Altitude", "Latitude", "Longitude", "Date",
                "Phi", "mm", "Weight (g)", "Individual %", "Cumulative %", "Passing %");
            foreach (var item in report.Outcrops)
            {
                if (item.Result is null)
                    continue;
                foreach (var row in item.Result.Rows)
                    AddLine(csv, report.Project?.Title, item.Outcrop.Title, item.Outcrop.Formation, item.Outcrop.Basin,
                        item.Outcrop.Altitude?.ToString(CultureInfo.InvariantCulture),
                        Coordinate.Format(item.Outcrop.Latitude), Coordinate.Format(item.Outcrop.Longitude),
                        item.Outcrop.Date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                        Number(row.Phi), Number(row.Mm), Number(row.Weight),
                        Number(row.Individual), Number(row.Cumulative), Number(row.Passing));
            }
            return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(csv.ToString())];
        }

        static string Number(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);

        static void AddLine(StringBuilder csv, params string?[] values) =>
            csv.AppendJoin(',', values.Select(Escape)).Append("\r\n");

        static string Escape(string? value)
        {
            value ??= string.Empty;
            return value.IndexOfAny([',', '"', '\r', '\n']) < 0 ? value : $"\"{value.Replace("\"", "\"\"")}\"";
        }
    }
}
