namespace SeiveIT.Utilities
{
    /// <summary>
    /// Pure grain-size calculations, kept free of UI so they can be read and tested in isolation.
    ///
    /// Conventions
    ///  - phi = -log2(d in mm), so d(mm) = 2^(-phi). Phi increases as grains get finer.
    ///  - Rows are ordered coarse -> fine (ascending phi). Cumulative % is % retained,
    ///    i.e. the % of the sample COARSER than that sieve; % passing = 100 - cumulative %.
    ///  - A percentile is found by straight-line interpolation between the two measured
    ///    points that bracket it. Because phi is log2 of size, this is straight-line
    ///    interpolation on a semi-log (log size) chart, the usual way to read D10/D30/D60.
    ///  - No extrapolation: a percentile outside the measured range is reported as
    ///    not determinable rather than estimated.
    /// </summary>
    public static class SieveMath
    {
        public static double PhiToMm(double phi) => Math.Pow(2, -phi);

        /// <summary>
        /// Phi at which the cumulative % retained equals <paramref name="percent"/>.
        /// <paramref name="phi"/> must be strictly ascending and <paramref name="cumRetained"/>
        /// non-decreasing. Returns false if the percentile lies outside the measured range.
        /// </summary>
        public static bool TryPhiAtCumulative(IReadOnlyList<double> phi, IReadOnlyList<double> cumRetained, double percent, out double result)
        {
            result = double.NaN;
            int n = phi.Count;
            if (n < 2 || cumRetained.Count != n)
                return false;

            const double tol = 1e-9;
            if (percent < cumRetained[0] - tol || percent > cumRetained[n - 1] + tol)
                return false;

            for (int i = 0; i < n - 1; i++)
            {
                double c1 = cumRetained[i], c2 = cumRetained[i + 1];
                if (percent >= c1 - tol && percent <= c2 + tol)
                {
                    if (c2 - c1 < tol)          // flat segment (a sieve with no material)
                    {
                        result = phi[i];
                        return true;
                    }
                    double t = Math.Clamp((percent - c1) / (c2 - c1), 0, 1);
                    result = phi[i] + t * (phi[i + 1] - phi[i]);
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Particle size in mm at which <paramref name="percentPassing"/> % of the sample is finer
        /// (e.g. 10 -> D10). Equivalent to the phi at cumulative % retained = 100 - passing.
        /// </summary>
        public static bool TryDiameterMm(IReadOnlyList<double> phi, IReadOnlyList<double> cumRetained, double percentPassing, out double mm)
        {
            mm = double.NaN;
            if (!TryPhiAtCumulative(phi, cumRetained, 100 - percentPassing, out var p))
                return false;
            mm = PhiToMm(p);
            return true;
        }
    }
}
