namespace Workshop.Evals;

/// <summary>Small samples lie. These helpers say how much.</summary>
public static class Stats
{
    /// <summary>Wilson 95% interval for a pass rate. Works for small samples and for rates near 0 or 1.</summary>
    public static (double Low, double High) Interval(int passed, int total)
    {
        if (total == 0) return (0, 1);
        const double z = 1.96;
        double p = (double)passed / total, z2 = z * z / total;
        double center = (p + z2 / 2) / (1 + z2);
        double half = z * Math.Sqrt(p * (1 - p) / total + z2 / (4 * total)) / (1 + z2);
        return (Math.Max(0, center - half), Math.Min(1, center + half));
    }

    public static string Rate(int passed, int total)
    {
        var (low, high) = Interval(passed, total);
        return $"{passed}/{total} = {(total == 0 ? 0 : 100.0 * passed / total):0}% (95% interval {100 * low:0}-{100 * high:0}%)";
    }

    /// <summary>
    /// Exact sign test on paired results (McNemar): only cases where the two versions differ count.
    /// Returns the chance of a split at least this uneven if both versions were equally good.
    /// </summary>
    public static double PairedPValue(int wins, int losses)
    {
        int n = wins + losses, k = Math.Min(wins, losses);
        if (n == 0) return 1;
        double sum = 0, term = 1; // term = C(n, i)
        for (int i = 0; i <= k; i++)
        {
            sum += term;
            term = term * (n - i) / (i + 1);
        }
        return Math.Min(1, 2 * sum / Math.Pow(2, n));
    }
}
