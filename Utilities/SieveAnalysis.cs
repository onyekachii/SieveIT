using System.Text;

namespace SeiveIT.Utilities
{
    public record SieveRow(float Phi, double Mm, double Weight, double Individual, double Cumulative, double Passing);

    public record SieveResult(double Total, IReadOnlyList<SieveRow> Rows, IReadOnlyList<double> Phi, IReadOnlyList<double> Cumulative, string Grading, string FolkWard);

    public static class SieveAnalysis
    {
        public static bool TryRun(IEnumerable<(float Phi, double Weight)> data, out SieveResult result, out string error)
        {
            result = null!;
            error = string.Empty;
            var ordered = data.OrderBy(d => d.Phi).ToList();
            if (ordered.Count < 2)
            {
                error = "At least two sieve rows are needed for the analysis.";
                return false;
            }
            double total = ordered.Sum(d => d.Weight);
            if (total <= 0)
            {
                error = "The total weight must be greater than zero.";
                return false;
            }
            var duplicatePhi = ordered.GroupBy(d => d.Phi).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            if (duplicatePhi.Count > 0)
            {
                error = $"These phi values appear more than once: {string.Join(", ", duplicatePhi)}. Tick the duplicate rows, press Remove, then Save and Run again.";
                return false;
            }

            double cum = 0;
            var rows = new List<SieveRow>();
            var phi = new List<double>();
            var cumulative = new List<double>();
            foreach (var (size, weight) in ordered)
            {
                double ind = 100 * weight / total;
                cum += ind;
                rows.Add(new SieveRow(
                    size,
                    Math.Round(SieveMath.PhiToMm(size), 3, MidpointRounding.AwayFromZero),
                    weight,
                    Math.Round(ind, 3),
                    Math.Round(cum, 3),
                    Math.Round(Math.Max(0, 100 - cum), 3)));
                phi.Add(size);
                cumulative.Add(cum);
            }
            result = new SieveResult(total, rows, phi, cumulative, Grading(phi, cumulative), FolkWard(phi, cumulative));
            return true;
        }

        static string NotDeterminable(IEnumerable<string> missing, IReadOnlyList<double> cum, bool passing)
        {
            double min = passing ? Math.Max(0, 100 - cum[cum.Count - 1]) : cum[0];
            double max = passing ? Math.Max(0, 100 - cum[0]) : cum[cum.Count - 1];
            string measure = passing ? "% passing" : "cumulative weight";
            return $"Could not determine {string.Join(", ", missing)}: the measured data does not reach that percentile " +
                   $"(measured {measure} only spans {min:F1}% to {max:F1}%). " +
                   "Values are never extrapolated beyond the sieves used; check the weights, and that the coarsest and finest sieves (or pan) cover the whole sample.";
        }

        static string Grading(IReadOnlyList<double> phi, IReadOnlyList<double> cum)
        {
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
                return NotDeterminable(missing, cum, true);
            }
            var cc = Math.Pow(d30, 2) / (d10 * d60);
            var cu = d60 / d10;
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
            return results.ToString();
        }

        static string FolkWard(IReadOnlyList<double> phi, IReadOnlyList<double> cum)
        {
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
                return NotDeterminable(missing, cum, false);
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
                return "The statistics could not be computed from this data (a percentile range collapsed to zero width). Check the weights.";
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

            return results.ToString();
        }
        static string WentworthClassification(double mean){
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
        static string SortClassification(double sd)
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
        static string DepositionVelocity(double skew)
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
        static string KurtosisClassification(double kurtosis)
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
    }
}
