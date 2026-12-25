using CommunityToolkit.Maui.Storage;
using SeiveIT.Entities;
using SeiveIT.Utilities;
using System.Globalization;

namespace SeiveIT.Services.Export
{
    public static class Exporter
    {
        const string Pdf = "PDF report";
        const string Csv = "CSV table (opens in Excel)";

        public static async Task Prompt(Page page, string? title, Func<Task<Report>> load)
        {
            var choice = await page.DisplayActionSheet("Export", "Cancel", null, Pdf, Csv);
            if (choice != Pdf && choice != Csv)
                return;
            try
            {
                var report = await load();
                if (choice == Csv && report.Outcrops.All(o => o.Result is null))
                {
                    await page.DisplayAlert("Nothing to export", "There is no saved sieve data to put in a table yet.", "OK");
                    return;
                }
                var content = choice == Pdf ? await PdfReport.Create(report) : CsvReport.Create(report);
                await Deliver(FileName(title, choice == Pdf ? "pdf" : "csv"), content);
            }
            catch (Exception e)
            {
                await page.DisplayAlert("Could not export", e.Message, "OK");
            }
        }

        public static async Task<Report> LoadProject(Project project)
        {
            var reports = new List<OutcropReport>();
            foreach (var outcrop in await App.serviceManager.OutcropService.GetByProject(project.Id))
            {
                var data = await App.serviceManager.RawDataService.Get(project.Id, outcrop.Id);
                if (data.Count == 0)
                    reports.Add(new OutcropReport(outcrop, null, "No sieve data saved."));
                else if (SieveAnalysis.TryRun(data.Select(d => (d.PhiScale, ToDouble(d.Weight))), out var result, out var error))
                    reports.Add(new OutcropReport(outcrop, result, null));
                else
                    reports.Add(new OutcropReport(outcrop, null, error));
            }
            return new Report(project, reports, true);
        }

        static double ToDouble(float value) =>
            double.Parse(value.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);

        static async Task Deliver(string fileName, byte[] content)
        {
            if (DeviceInfo.Idiom == DeviceIdiom.Desktop)
            {
                using var stream = new MemoryStream(content);
                var saved = await FileSaver.Default.SaveAsync(fileName, stream, CancellationToken.None);
                if (!saved.IsSuccessful && saved.Exception is not OperationCanceledException)
                    saved.EnsureSuccess();
                return;
            }

            var folder = Path.Combine(FileSystem.CacheDirectory, "exports");
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, fileName);
            await File.WriteAllBytesAsync(path, content);
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = fileName,
                File = new ShareFile(path),
                PresentationSourceBounds = DeviceInfo.Idiom == DeviceIdiom.Tablet ? new Rect(0, 20, 0, 0) : Rect.Zero
            });
        }

        static string FileName(string? title, string extension)
        {
            var name = string.Concat((title ?? string.Empty).Select(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_' ? c : '_')).Trim();
            if (name.Length > 60)
                name = name[..60].Trim();
            return $"{(name.Length == 0 ? "SieveIT export" : name)}.{extension}";
        }
    }
}
