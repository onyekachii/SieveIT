using MathNet.Numerics.Interpolation;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;

namespace SeiveIT.Utilities
{
    public static class SieveCharts
    {
        public static PlotModel? Create(IReadOnlyList<double> phi, IReadOnlyList<double> cumRetained, bool forEngineer)
        {
            try
            {
                var title = forEngineer ? "Cumulative Passing vs mm" : "Cumulative Weight vs Phi";
                var plotModel = new PlotModel { Title = title };
                double[] xs = phi.Select(p => forEngineer ? SieveMath.PhiToMm(p) : p).ToArray();
                double[] ys = cumRetained.Select(c => forEngineer ? Math.Max(0, 100 - c) : c).ToArray();
                double min = xs.Min(), max = xs.Max();
                plotModel.Axes.Add(new LinearAxis
                {
                    Position = AxisPosition.Left,
                    Title = forEngineer ? "cumulative passing" : "cumulative weight",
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
                    Color = ChartTheme.Curve
                };

                var originalSeries = new ScatterSeries
                {
                    MarkerType = MarkerType.Circle,
                    MarkerSize = 4,
                    MarkerFill = ChartTheme.Point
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
                ChartTheme.Apply(plotModel);
                return plotModel;
            }
            catch(Exception ex)
            {
                return null;
            }
        }
    }
}
