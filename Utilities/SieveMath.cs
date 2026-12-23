using MathNet.Numerics.Interpolation;

namespace SeiveIT.Utilities
{
    public static class SieveMath
    {
        public static double PhiToMm(double phi) => Math.Pow(2, -phi);

        public static IInterpolation Curve(IReadOnlyList<double> x, IReadOnlyList<double> y)
        {
            var xs = x.ToArray();
            var ys = y.ToArray();
            Array.Sort(xs, ys);
            return xs.Length >= 3
                ? CubicSpline.InterpolateNaturalSorted(xs, ys)
                : LinearSpline.InterpolateSorted(xs, ys);
        }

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

        public static bool TryPhiAtCumulative(IReadOnlyList<double> phi, IReadOnlyList<double> cumRetained, double percent, out double result)
            => TryInvert(phi, cumRetained, percent, out result);

        public static bool TryDiameterMm(IReadOnlyList<double> phi, IReadOnlyList<double> cumRetained, double percentPassing, out double mm)
        {
            var sizes = phi.Select(PhiToMm).ToArray();
            var passing = cumRetained.Select(c => Math.Max(0, 100 - c)).ToArray();
            return TryInvert(sizes, passing, percentPassing, out mm);
        }
    }
}
