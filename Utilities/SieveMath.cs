using MathNet.Numerics.Interpolation;

namespace SeiveIT.Utilities
{
    /// <summary>
    /// Pure grain-size calculations, kept free of UI so they can be read and tested in isolation.
    ///
    /// Conventions
    ///  - phi = -log2(d in mm), so d(mm) = 2^(-phi). Phi increases as grains get finer.
    ///  - Rows are ordered coarse -> fine (ascending phi). Cumulative % is % retained,
    ///    i.e. the % of the sample COARSER than that sieve; % passing = 100 - cumulative %.
    ///  - Percentiles are read from a smooth curve through the measured points (a natural cubic
    ///    spline), the computational form of the hand-drawn smooth cumulative curve used in the
    ///    graphic method of Folk &amp; Ward (1957). Folk &amp; Ward statistics are read in phi;
    ///    D10/D30/D60 are read in mm. The plotted curve is the same curve the values are read from.
    ///  - No extrapolation: a percentile outside the measured range is reported as
    ///    not determinable rather than estimated.
    /// </summary>
    public static class SieveMath
    {
        public static double PhiToMm(double phi) => Math.Pow(2, -phi);

        /// <summary>
        /// Smooth curve through (x, y). x may be in any order (sorted internally).
        /// With fewer than three points a straight line is used.
        /// </summary>
        public static IInterpolation Curve(IReadOnlyList<double> x, IReadOnlyList<double> y)
        {
            var xs = x.ToArray();
            var ys = y.ToArray();
            Array.Sort(xs, ys);
            return xs.Length >= 3
                ? CubicSpline.InterpolateNaturalSorted(xs, ys)
                : LinearSpline.InterpolateSorted(xs, ys);
        }

        /// <summary>
        /// x at which the smooth curve through (x, y) equals <paramref name="target"/>, scanning from the
        /// smallest x. Returns false if target lies outside the measured y range (no extrapolation).
        /// </summary>
        static bool TryInvert(IReadOnlyList<double> x, IReadOnlyList<double> y, double target, out double result)
        {
            result = double.NaN;
            if (x.Count < 2 || y.Count != x.Count)
                return false;

            const double tol = 1e-9;
            if (target < y.Min() - tol || target > y.Max() + tol)
                return false;

            var curve = Curve(x, y);
            double lo = x.Min(), hi = x.Max();
            const int steps = 4000;
            double px = lo, py = curve.Interpolate(lo);
            if (Math.Abs(py - target) <= tol) { result = px; return true; }
            for (int i = 1; i <= steps; i++)
            {
                double cx = lo + (hi - lo) * i / steps;
                double cy = curve.Interpolate(cx);
                if ((py - target) * (cy - target) <= 0)
                {
                    result = Math.Abs(cy - py) < 1e-15 ? cx : px + (target - py) * (cx - px) / (cy - py);
                    return true;
                }
                px = cx; py = cy;
            }
            return false;
        }

        /// <summary>
        /// Phi at which the cumulative % retained equals <paramref name="percent"/> (the Folk and Ward
        /// percentiles phi5 ... phi95). <paramref name="phi"/> ascending, <paramref name="cumRetained"/> non-decreasing.
        /// </summary>
        public static bool TryPhiAtCumulative(IReadOnlyList<double> phi, IReadOnlyList<double> cumRetained, double percent, out double result)
            => TryInvert(phi, cumRetained, percent, out result);

        /// <summary>
        /// Particle size in mm at which <paramref name="percentPassing"/> % of the sample is finer
        /// (e.g. 10 -> D10), read from the smooth curve of % passing against size in mm.
        /// </summary>
        public static bool TryDiameterMm(IReadOnlyList<double> phi, IReadOnlyList<double> cumRetained, double percentPassing, out double mm)
        {
            var sizes = phi.Select(PhiToMm).ToArray();
            var passing = cumRetained.Select(c => Math.Max(0, 100 - c)).ToArray();
            return TryInvert(sizes, passing, percentPassing, out mm);
        }
    }
}
