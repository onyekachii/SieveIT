using OxyPlot;
using OxyPlot.SkiaSharp;
using SeiveIT.Utilities;
using SkiaSharp;

namespace SeiveIT.Services.Export
{
    public sealed class PdfReport : IDisposable
    {
        const float PageWidth = 595, PageHeight = 842, Margin = 40;
        const float ContentWidth = PageWidth - 2 * Margin;
        const float Bottom = PageHeight - Margin - 16;

        static readonly SKColor TextColor = new(0x14, 0x21, 0x1F);
        static readonly SKColor MutedColor = new(0x41, 0x52, 0x4E);
        static readonly SKColor LineColor = new(0x9D, 0xAD, 0xA8);
        static readonly SKColor HeaderColor = new(0xC3, 0xD0, 0xCC);
        static readonly SKColor ZebraColor = new(0xED, 0xF2, 0xF0);

        readonly SKDocument _document;
        readonly SKPaint _regular;
        readonly SKPaint _bold;
        SKCanvas _canvas = null!;
        float _y;
        int _page;

        PdfReport(Stream output, SKTypeface regular, SKTypeface bold)
        {
            _document = SKDocument.CreatePdf(output);
            _regular = new SKPaint { Typeface = regular, IsAntialias = true };
            _bold = new SKPaint { Typeface = bold, IsAntialias = true };
        }

        public static async Task<byte[]> Create(Report report)
        {
            using var regular = await LoadFont("OpenSans-Regular.ttf");
            using var bold = await LoadFont("OpenSans-Semibold.ttf");
            return await Task.Run(() =>
            {
                using var output = new MemoryStream();
                using (var pdf = new PdfReport(output, regular, bold))
                    pdf.Write(report);
                return output.ToArray();
            });
        }

        static async Task<SKTypeface> LoadFont(string name)
        {
            try
            {
                using var stream = await FileSystem.OpenAppPackageFileAsync(name);
                using var copy = new MemoryStream();
                await stream.CopyToAsync(copy);
                using var data = SKData.CreateCopy(copy.ToArray());
                return SKTypeface.FromData(data) ?? SKTypeface.CreateDefault();
            }
            catch (IOException)
            {
                return SKTypeface.CreateDefault();
            }
        }

        void Write(Report report)
        {
            NewPage();
            if (report.IsWholeProject && report.Project is { } project)
            {
                Paragraph(project.Title, _bold, 20, TextColor);
                Fact("Date", project.Date?.ToString("dd MMM, yyyy"));
                Fact("Latitude", CoordinateRange.Display(project.Latitude));
                Fact("Longitude", CoordinateRange.Display(project.Longitude));
                Fact("Notes", project.Notes);
                _y += 12;
                Paragraph(report.Outcrops.Count == 0 ? "No outcrops recorded" : "Outcrops", _bold, 13, TextColor);
                foreach (var item in report.Outcrops)
                    Paragraph(string.Join(" \u00B7 ", new[] { item.Outcrop.Title, item.Outcrop.Formation, item.Outcrop.Basin }
                        .Where(v => !string.IsNullOrWhiteSpace(v))), _regular, 10, TextColor);
            }

            foreach (var item in report.Outcrops)
            {
                if (report.IsWholeProject)
                    NewPage();
                WriteOutcrop(item, report);
            }
            EndPage();
            _document.Close();
        }

        void WriteOutcrop(OutcropReport item, Report report)
        {
            var outcrop = item.Outcrop;
            Paragraph(outcrop.Title, _bold, 18, TextColor);
            (string Name, string? Value)[] facts =
            [
                ("Project", report.Project?.Title),
                ("Formation", outcrop.Formation),
                ("Basin", outcrop.Basin),
                ("Altitude", outcrop.Altitude?.ToString()),
                ("Latitude", Coordinate.Format(outcrop.Latitude)),
                ("Longitude", Coordinate.Format(outcrop.Longitude)),
                ("Date", outcrop.Date?.ToString("dd MMM, yyyy")),
            ];
            Paragraph(string.Join(" \u00B7 ", facts.Where(f => !string.IsNullOrWhiteSpace(f.Value)).Select(f => $"{f.Name}: {f.Value}")),
                _regular, 10, MutedColor);
            _y += 10;

            if (item.Result is null)
            {
                Paragraph(item.Problem, _regular, 10, MutedColor);
                return;
            }

            Table(item.Result);
            Charts(item.Result);
            Results(item.Result);
        }

        void Table(SieveResult result)
        {
            string[] headers = ["Phi \u03C6", "mm", "Weight g", "Individual %", "Cumulative %", "Passing %"];
            TableRow(headers, _bold, HeaderColor);
            for (int i = 0; i < result.Rows.Count; i++)
            {
                if (_y + 14 > Bottom)
                {
                    NewPage();
                    TableRow(headers, _bold, HeaderColor);
                }
                var row = result.Rows[i];
                TableRow([$"{row.Phi:0.##}", $"{row.Mm:F3}", $"{row.Weight:0.###}", $"{row.Individual:F3}", $"{row.Cumulative:F3}", $"{row.Passing:F3}"],
                    _regular, i % 2 == 1 ? ZebraColor : SKColors.White);
            }
            TableRow(["Total", "", $"{result.Total:0.###}", $"{result.Cumulative[^1]:F0}", "", ""], _bold, HeaderColor);
            _y += 14;
        }

        void TableRow(string[] cells, SKPaint font, SKColor background)
        {
            const float height = 14;
            using var fill = new SKPaint { Color = background };
            _canvas.DrawRect(Margin, _y, ContentWidth, height, fill);
            float width = ContentWidth / cells.Length;
            font.TextSize = 8.5f;
            font.Color = TextColor;
            for (int i = 0; i < cells.Length; i++)
                _canvas.DrawText(cells[i], Margin + (i + 1) * width - 8 - font.MeasureText(cells[i]), _y + 10, font);
            _y += height;
        }

        void Charts(SieveResult result)
        {
            const float gap = 12, height = 185;
            const float width = (ContentWidth - gap) / 2;
            EnsureSpace(height);
            Chart(SieveCharts.Create(result.Phi, result.Cumulative, true), Margin, width, height);
            Chart(SieveCharts.Create(result.Phi, result.Cumulative, false), Margin + width + gap, width, height);
            _y += height + 14;
        }

        void Chart(PlotModel? model, float x, float width, float height)
        {
            if (model is null)
                return;
            model.TitleFontSize = 9;
            model.DefaultFontSize = 7;
            foreach (var series in model.Series.OfType<OxyPlot.Series.LineSeries>())
                series.StrokeThickness = 1.2;
            foreach (var series in model.Series.OfType<OxyPlot.Series.ScatterSeries>())
                series.MarkerSize = 2;

            _canvas.Save();
            _canvas.Translate(x, _y);
            using (var context = new SkiaRenderContext { SkCanvas = _canvas, RenderTarget = RenderTarget.VectorGraphic })
            {
                IPlotModel plot = model;
                plot.Update(true);
                plot.Render(context, new OxyRect(0, 0, width, height));
            }
            _canvas.Restore();
        }

        void Results(SieveResult result)
        {
            const float gap = 20;
            const float width = (ContentWidth - gap) / 2;
            var left = Lines(result.Grading, width);
            var right = Lines(result.FolkWard, width);
            EnsureSpace(20 + Math.Max(left.Count, right.Count) * 12);
            float top = _y;
            float leftEnd = Column("Grading", left, Margin, top);
            float rightEnd = Column("Folk & Ward", right, Margin + width + gap, top);
            _y = Math.Max(leftEnd, rightEnd);
        }

        float Column(string title, List<string> lines, float x, float y)
        {
            Draw(title, x, y + 12, _bold, 12, TextColor);
            y += 20;
            foreach (var line in lines)
            {
                Draw(line, x, y + 9, _regular, 9, TextColor);
                y += 12;
            }
            return y;
        }

        List<string> Lines(string text, float width)
        {
            _regular.TextSize = 9;
            return text.TrimEnd().Split('\n').SelectMany(line => Wrap(line, _regular, width)).ToList();
        }

        void Fact(string name, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
                Paragraph($"{name}: {value}", _regular, 10, MutedColor);
        }

        void Paragraph(string? text, SKPaint font, float size, SKColor color)
        {
            font.TextSize = size;
            foreach (var line in (text ?? string.Empty).ReplaceLineEndings("\n").Split('\n').SelectMany(l => Wrap(l, font, ContentWidth)).ToList())
            {
                EnsureSpace(size * 1.4f);
                Draw(line, Margin, _y + size, font, size, color);
                _y += size * 1.4f;
            }
        }

        static IEnumerable<string> Wrap(string text, SKPaint font, float width)
        {
            var line = string.Empty;
            foreach (var word in text.Split(' '))
            {
                var next = line.Length == 0 ? word : $"{line} {word}";
                if (font.MeasureText(next) <= width)
                {
                    line = next;
                    continue;
                }
                if (line.Length > 0)
                    yield return line;
                line = word;
                while (font.MeasureText(line) > width)
                {
                    int fit = Math.Max(1, (int)font.BreakText(line, width));
                    yield return line[..fit];
                    line = line[fit..];
                }
            }
            yield return line;
        }

        void Draw(string text, float x, float y, SKPaint font, float size, SKColor color)
        {
            font.TextSize = size;
            font.Color = color;
            _canvas.DrawText(text, x, y, font);
        }

        void EnsureSpace(float height)
        {
            if (_y + height > Bottom)
                NewPage();
        }

        void NewPage()
        {
            if (_page > 0)
                EndPage();
            _canvas = _document.BeginPage(PageWidth, PageHeight);
            _page++;
            _y = Margin;
        }

        void EndPage()
        {
            float y = PageHeight - Margin;
            using var line = new SKPaint { Color = LineColor, StrokeWidth = 0.5f };
            _canvas.DrawLine(Margin, y - 12, PageWidth - Margin, y - 12, line);
            Draw("SieveIT", Margin, y, _regular, 8, MutedColor);
            var number = $"Page {_page}";
            Draw(number, PageWidth - Margin - _regular.MeasureText(number), y, _regular, 8, MutedColor);
            _document.EndPage();
        }

        public void Dispose()
        {
            _regular.Dispose();
            _bold.Dispose();
            _document.Dispose();
        }
    }
}
