using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OxyPlot.Axes;
using OxyPlot;
using OxyPlot.Series;
using SeiveIT.Entities;
using SeiveIT.Models;
using SeiveIT.Services.Interface;
using System.Collections.ObjectModel;
using System.Text;
using System.ComponentModel;
using MathNet.Numerics.Interpolation;
using SeiveIT.Utilities;

namespace SeiveIT.ViewModels
{
    public partial class RawDataListViewModel : ObservableObject
    {
        IServiceManager _serviceManager = App.serviceManager;
        public long Pid { get; set; }
        public long Oid { get; set; }
        public ObservableCollection<RawDataViewModel> Rows { get; set; }
        public List<RawDataViewModel> RemovedRows { get; set; } = new List<RawDataViewModel>();
        [ObservableProperty]
        double _totalWeight;
        [ObservableProperty]
        double _totalInd;
        [ObservableProperty]
        PlotModel _plotModeler;
        [ObservableProperty]
        PlotModel _plotModeler2;
        [ObservableProperty]
        string _finalResult;
        [ObservableProperty]
        string _finalResult2;
        [ObservableProperty]
        bool _hasCheckedRows;


        public RawDataListViewModel(long pid, long oid)
        {
            Pid = pid;
            Oid = oid;            
            Load();
        }

        private void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            HasCheckedRows = Rows.Any(r => r.IsChecked);
        }

        // Plots the measured points (red) and the smooth curve (teal) that the percentiles are read from.
        // Phi plot: curve fitted in phi. mm plot: curve fitted in mm on a log axis.
        // phi = sorted ascending, cumRetained = cumulative % retained.
        private PlotModel CreatePlotModel(IReadOnlyList<double> phi, IReadOnlyList<double> cumRetained, bool forEngineer)
        {
            try
            {
                var title = forEngineer ? "Cummulative Passing vs mm" : "Cummulative Weight vs Phi";
                var plotModel = new PlotModel { Title = title };
                double[] xs = phi.Select(p => forEngineer ? SieveMath.PhiToMm(p) : p).ToArray();
                double[] ys = cumRetained.Select(c => forEngineer ? Math.Max(0, 100 - c) : c).ToArray();
                double min = xs.Min(), max = xs.Max();
                plotModel.Axes.Add(new LinearAxis
                {
                    Position = AxisPosition.Left,
                    Title = forEngineer ? "cummulative passing" : "cummulative weight",
                    Minimum = 0,
                    Maximum = 100,
                    MinorGridlineStyle = LineStyle.LongDashDot,
                    MajorGridlineStyle = LineStyle.Solid,
                });
                if (forEngineer)
                {
                    plotModel.Axes.Add(new LogarithmicAxis
                    {
                        Position = AxisPosition.Bottom,
                        Title = "mm scale",
                        Base = 10,
                        Minimum = min,
                        Maximum = max,
                        MajorGridlineStyle = LineStyle.Solid,
                        MinorGridlineStyle = LineStyle.Dot
                    });
                }
                else
                {
                    plotModel.Axes.Add(new LinearAxis
                    {
                        Position = AxisPosition.Bottom,
                        Title = "phi scale",
                        Minimum = min,
                        Maximum = max,
                        MajorGridlineStyle = LineStyle.Solid,
                        MinorGridlineStyle = LineStyle.Dot
                    });
                }

                var series = new LineSeries
                {
                    StrokeThickness = 2,
                    Color = OxyColors.Teal
                };

                var originalSeries = new ScatterSeries
                {
                    MarkerType = MarkerType.Circle,
                    MarkerSize = 4,
                    MarkerFill = OxyColors.Red
                };

                for (int i = 0; i < xs.Length; i++)
                {
                    originalSeries.Points.Add(new ScatterPoint(xs[i], ys[i]));
                }

                var curve = SieveMath.Curve(xs, ys);
                const int steps = 200;
                for (int i = 0; i <= steps; i++)
                {
                    double x = min + (max - min) * i / steps;
                    series.Points.Add(new DataPoint(x, curve.Interpolate(x)));
                }

                plotModel.Series.Add(originalSeries);
                plotModel.Series.Add(series);
                return plotModel;
            }
            catch(Exception ex)
            {
                return null;
            }
        }

        void Load()
        {
            List<SeiveData> data = Task.Run(async ()=> await _serviceManager.RawDataService.Get(Pid, Oid)).Result;
            if (data.Count > 0)
            {
                Rows = new ObservableCollection<RawDataViewModel>(data.OrderBy(d => d.PhiScale).Select(r => new RawDataViewModel
                {
                    PhiScale = r.PhiScale,
                    MiliScale = Math.Round( Math.Pow(2, -r.PhiScale), 3, MidpointRounding.AwayFromZero ),
                    Weight = r.Weight.ToString(),
                    Id = r.Id
                }));
                // Selection tracking (enables the Remove button) must not depend on Run() succeeding:
                // if saved data fails validation, the user has to be able to remove the offending rows.
                foreach (var item in Rows)
                {
                    item.PropertyChanged += OnPropertyChanged;
                }
                Run();
            }
            else
            {
                Rows = new ObservableCollection<RawDataViewModel>(RawData.GetRows()
                .Select(r => new RawDataViewModel
                {
                    MiliScale = Math.Round(Math.Pow(2, -r.PhiScale), 3, MidpointRounding.AwayFromZero),
                    CummWeight = r.CummWeight,
                    IndWeight = r.IndWeight,
                    PhiScale = r.PhiScale,
                    RowNumber = r.RolNum,
                    Weight = r.Weight.ToString(),
                    CummPassing = r.CummPassing                    
                }));
                foreach (var item in Rows)
                {
                    item.PropertyChanged += OnPropertyChanged;
                }
            }
        }

        [RelayCommand]
        void Run()
        {
            try
            {
                if(Rows.Any(r => string.IsNullOrWhiteSpace(r.Weight)))
                {
                    Shell.Current.DisplayAlert("Invalid data", $"Weights cannot be empty: Check weights input", "OK");
                    return;
                }
                if (Rows.Count < 2)
                {
                    Shell.Current.DisplayAlert("Invalid data", "At least two sieve rows are needed for the analysis.", "OK");
                    return;
                }

                var weights = new Dictionary<RawDataViewModel, double>();
                foreach (var row in Rows)
                {
                    if (!double.TryParse(row.Weight, out var w) || double.IsNaN(w) || double.IsInfinity(w) || w < 0)
                    {
                        Shell.Current.DisplayAlert("Invalid data", $"'{row.Weight}' is not a valid weight. Weights must be numbers that are zero or greater.", "OK");
                        return;
                    }
                    weights[row] = w;
                }

                double total = weights.Values.Sum();
                if (total <= 0)
                {
                    Shell.Current.DisplayAlert("Invalid data", "The total weight must be greater than zero.", "OK");
                    return;
                }

                // Cumulative values must be built coarse -> fine (ascending phi) whatever order the rows
                // are shown in (rows can be added at the top, or phi values edited).
                var ordered = Rows.OrderBy(r => r.PhiScale).ToList();
                var duplicatePhi = ordered.GroupBy(r => r.PhiScale).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
                if (duplicatePhi.Count > 0)
                {
                    Shell.Current.DisplayAlert("Invalid data",
                        $"These phi values appear more than once: {string.Join(", ", duplicatePhi)}. Tick the duplicate rows, press Remove, then Save and Run again.", "OK");
                    return;
                }

                // Full precision is used for every calculation; rounding is for display only.
                TotalWeight = Math.Round(total, 1);
                double cum = 0;
                var phiValues = new List<double>();
                var cumValues = new List<double>();
                foreach (var row in ordered)
                {
                    double ind = 100 * weights[row] / total;
                    cum += ind;
                    row.MiliScale = Math.Round(SieveMath.PhiToMm(row.PhiScale), 3, MidpointRounding.AwayFromZero);
                    row.IndWeight = Math.Round(ind, 3);
                    row.CummWeight = Math.Round(cum, 3);
                    row.CummPassing = Math.Round(Math.Max(0, 100 - cum), 3);
                    phiValues.Add(row.PhiScale);
                    cumValues.Add(cum);
                }
                TotalInd = Math.Round(cum);
                BuildLogVsCummPassing(phiValues, cumValues);
                BuildLogVsCummWeight(phiValues, cumValues);
            }
            catch (Exception ex)
            {
                Shell.Current.DisplayAlert("An error occured", ex.Message, "OK");
                return;
            }
        }

        static string NotDeterminable(IEnumerable<string> missing, IReadOnlyList<double> cum)
        {
            double minPassing = Math.Max(0, 100 - cum[cum.Count - 1]);
            double maxPassing = Math.Max(0, 100 - cum[0]);
            return $"Could not determine {string.Join(", ", missing)}: the measured data does not reach that percentile " +
                   $"(measured % passing only spans {minPassing:F1}% to {maxPassing:F1}%). " +
                   "Values are never extrapolated beyond the sieves used; check the weights, and that the coarsest and finest sieves (or pan) cover the whole sample.";
        }

        void BuildLogVsCummPassing(IReadOnlyList<double> phi, IReadOnlyList<double> cum)
        {
            PlotModeler = CreatePlotModel(phi, cum, true);
            var missing = new List<string>();
            double D(double percentPassing)
            {
                if (SieveMath.TryDiameterMm(phi, cum, percentPassing, out var mm))
                    return mm;
                missing.Add($"D{percentPassing}");
                return double.NaN;
            }
            var d10 = D(10);
            var d30 = D(30);
            var d60 = D(60);
            if (missing.Count > 0)
            {
                FinalResult = NotDeterminable(missing, cum);
                return;
            }
            var cc = Math.Pow(d30, 2) / (d10 * d60);
            var cu = d60 / d10;
            // USCS / ASTM D2487: Cu >= 4 (gravel) or >= 6 (sand), and 1 <= Cc <= 3
            bool isWellGradedGravel = cu >= 4 && cc >= 1 && cc <= 3;
            bool isWellGradedSand = cu >= 6 && cc >= 1 && cc <= 3;
            bool isUniformGraded = cu == 1 && cc == 1;
            StringBuilder results = new StringBuilder();

            results.Append($"Coefficient of Curvature: {cc:F2}\n");
            results.Append($"Uniformity: {cu:F2}\n");
            results.Append($"D10: {d10:G4} mm\n");
            results.Append($"D30: {d30:G4} mm\n");
            results.Append($"D60: {d60:G4} mm\n\n");
            results.Append($"Based on calculations, Sample is characteristic of:\n");
            if (isWellGradedGravel)
                results.Append("well graded gravel and/or ");
            else
                results.Append($"poorly graded gravel and/or ");
            if (isWellGradedSand)
                results.Append("well graded sand. ");
            else
                results.Append($"poorly graded sand. ");
            if (isUniformGraded)
                results.Append("Uniform grading is conclusive.");
            FinalResult = results.ToString();
        }
        void BuildLogVsCummWeight(IReadOnlyList<double> phi, IReadOnlyList<double> cum)
        {
            PlotModeler2 = CreatePlotModel(phi, cum, false);
            if (PlotModeler2 is null)
                return;

            // Folk & Ward (1957) percentiles are phi values: phiN = phi at which N % (by weight) is coarser.
            var missing = new List<string>();
            double P(double percent)
            {
                if (SieveMath.TryPhiAtCumulative(phi, cum, percent, out var v))
                    return v;
                missing.Add($"φ{percent}");
                return double.NaN;
            }
            var d95 = P(95);
            var d84 = P(84);
            var d75 = P(75);
            var d50 = P(50);
            var d25 = P(25);
            var d16 = P(16);
            var d5 = P(5);
            if (missing.Count > 0)
            {
                FinalResult2 = NotDeterminable(missing, cum).Replace("measured % passing", "measured cumulative weight");
                return;
            }
            var graphicMeanSize = (d84 + d50 + d16) / 3;
            var standardDeviation = ((d84 - d16) / 4) + ((d95 - d5) / 6.6);
            double part1 = (d16 + d84 - 2.0 * d50) / (2.0 * (d84 - d16));
            double part2 = (d5 + d95 - 2.0 * d50) / (2.0 * (d95 - d5));
            var inclusiveGraphicSkewness = part1 + part2;
            var graphicKurtosis = (d95 - d5) / (2.44 * (d75 - d25));
            if (double.IsNaN(graphicMeanSize) || double.IsInfinity(inclusiveGraphicSkewness) || double.IsNaN(inclusiveGraphicSkewness)
                || double.IsInfinity(graphicKurtosis) || double.IsNaN(graphicKurtosis))
            {
                FinalResult2 = "The statistics could not be computed from this data (a percentile range collapsed to zero width). Check the weights.";
                return;
            }

            StringBuilder results = new StringBuilder();

            results.Append($"Graphic Mean Size: {graphicMeanSize:F2} φ ({SieveMath.PhiToMm(graphicMeanSize):G3} mm)\n");
            results.Append($"Inclusive Graphic Standard Deviation: {standardDeviation:F2} φ\n");
            results.Append($"Inclusive Graphic Skewness: {inclusiveGraphicSkewness:F2}\n");
            results.Append($"Graphic Kurtosis: {graphicKurtosis:F2}\n");
            results.Append($"φ95: {d95:F2}\n");
            results.Append($"φ84: {d84:F2}\n");
            results.Append($"φ75: {d75:F2}\n");
            results.Append($"φ50: {d50:F2}\n");
            results.Append($"φ25: {d25:F2}\n");
            results.Append($"φ16: {d16:F2}\n");
            results.Append($"φ5: {d5:F2}\n\n");
            results.Append($"Sample is characteristic of:\n");
            results.Append($"{WentworthClassification(graphicMeanSize)}, Overall {SortClassification(standardDeviation)}, {DepositionVelocity(inclusiveGraphicSkewness)} and {KurtosisClassification(graphicKurtosis)}. ");

            FinalResult2 = results.ToString();
        }
        string WentworthClassification(double mean){
            if (mean < -1)
                return "Gravel";
            else if (mean >= -1 && mean < 0)
                return "Very Coarse Sand";
            else if (mean >= 0 && mean < 1)
                return "Coarse Sand";
            else if (mean >= 1 && mean < 2)
                return "Medium Sand";
            else if (mean >= 2 && mean < 3)
                return "Fine Sand";
            else if (mean >= 3 && mean < 4)
                return "Very Fine Sand";
            else if (mean >= 4 && mean < 8)
                return "Silt";
            else
                return "Clay";
            //            Wentworth Grain Size Scale Wentworth, C.K. (1922).A scale of grade and class terms for clastic sediments.
            //            Journal of Geology, 30(5), 377–392.
            //            https://www.journals.uchicago.edu/doi/10.1086/622910
        }
        string SortClassification(double sd)
        {
            if (sd < 0.35)
                return "Very Well Sorted";
            else if (sd >= 0.35 && sd < 0.5)
                return "Well Sorted";
            else if (sd >= 0.5 && sd < 0.71)
                return "Moderately Well Sorted";
            else if (sd >= 0.71 && sd < 1)
                return "Moderately Sorted";
            else if (sd >= 1 && sd < 2)
                return "Poorly Sorted";
            else if (sd >= 2 && sd < 4)
                return "Very Poorly Sorted";
            else
                return "Extremely Poorly Sorted";
            //            Folk, R.L., &Ward, W.C. (1957).Brazos River bar: a study in the significance of grain size parameters.
            //            Journal of Sedimentary Petrology, 27(1), 3–26.
            //            https://chooser.crossref.org/?doi=10.1306%2F74D70646-2B21-11D7-8648000102C1865D
        }
        string DepositionVelocity(double skew)
        {
            if (skew >= -1 && skew < -0.3)
                return "very significant episodes of higher flow energy from Very Coarse-skewed";
            else if (skew >= -0.3 && skew < -0.1)
                return "occasional high-energy burst from Coarse-skewed";
            else if (skew >= -0.1 && skew <= 0.1)
                return "Near Symmetrical Skew (Balanced distribution)";
            else if (skew >= 0.1 && skew < 0.3)
                return "occasional low-energy from Fine-skewed (Most grains are coarse/medium, but with an extra share of finer particles)";
            else if (skew >= 0.3 && skew <= 1)
                return "very significant episodes of lower flow energy from Very Fine-skewed (Dominated by coarser grains, but with a strong tail of much finer grains)";
            return string.Empty;
//            Folk, R.L., &Ward, W.C. (1957).Brazos River bar: a study in the significance of grain size parameters.
//            Journal of Sedimentary Petrology, 27(1), 3–26.
//            https://pubs.geoscienceworld.org/sepm/jsedres/article-abstract/27/1/3/95232/Brazos-River-bar-Texas-a-study-in-the-significance?redirectedFrom=fulltext
        }
        string KurtosisClassification(double kurtosis)
        {
            if (kurtosis < 0.67)
                return "Very Platykurtic (flat-topped curve)";
            else if (kurtosis >= 0.67 && kurtosis < 0.90)
                return "Platykurtic (broad, flat peak)";
            else if (kurtosis >= 0.90 && kurtosis <= 1.11)
                return "Mesokurtic (normal-like distribution)";
            else if (kurtosis > 1.11 && kurtosis <= 1.50)
                return "Leptokurtic (peaked curve)";
            else if (kurtosis > 1.50 && kurtosis <= 3.00)
                return "Very Leptokurtic (strongly peaked)";
            else
                return "Extremely Leptokurtic (extremely sharp peak)";

            // Folk, R. L., & Ward, W. C. (1957).
            // Brazos River bar: a study in the significance of grain size parameters.
            // Journal of Sedimentary Petrology, 27(1), 3–26.
        }

        [RelayCommand]
        async Task Save()
        {
            try
            {
                var rows = Rows.ToList();
                var data = rows.Select(r => new SeiveData
                {
                    Id = r.Id,
                    PhiScale = r.PhiScale,
                    Weight = float.Parse(r.Weight),
                    OutcropId = Oid,
                    ProjectId = Pid,
                }).ToList();
                await _serviceManager.RawDataService.UpsertSeiveData(data);
                // Newly inserted rows now have database ids. Keep them on the rows, otherwise the next
                // Save inserts every row again and the saved data is duplicated.
                for (int i = 0; i < rows.Count; i++)
                    rows[i].Id = data[i].Id;

                // Rows that were never saved have no id and nothing to delete.
                var removeData = RemovedRows.Where(r => r.Id > 0).Select(r => new SeiveData { Id = r.Id }).ToList();
                if (removeData.Count >= 1)
                    await _serviceManager.RawDataService.DeleteAll(removeData);
                RemovedRows.Clear();
                await Toast.Make("Project saved").Show();
                //await Shell.Current.GoToAsync($"project?id={proj.Id}");
            }
            catch (SQLite.SQLiteException e)
            {
                var a = e.GetType();
                string errMsg = e.Message.Contains("UNIQUE constraint failed") ? "Title already exists" : "Unable to Save data, send us a mail";
                await Toast.Make(errMsg).Show();
            }
            catch (Exception e)
            {
                await Toast.Make("An error has occured, send us a mail").Show();
            }
        }

        [RelayCommand]
        void RemoveRows()
        {
            for (int i = Rows.Count - 1; i >= 0; i--)
            {
                if (Rows[i].IsChecked)
                {
                    RemovedRows.Add(Rows[i]);
                    Rows.RemoveAt(i);
                }
            }
        }

        [RelayCommand]
        void AddRow(bool Up)
        {
            var row = new RawDataViewModel();
            row.PropertyChanged += OnPropertyChanged;
            if(Up)
                Rows.Insert(0, row);
            else
                Rows.Add(row);

        }
    }
}