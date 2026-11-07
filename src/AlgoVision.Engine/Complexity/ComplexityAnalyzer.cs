namespace AlgoVision.Engine.Complexity;

public class ComplexityAnalyzer
{
    public static List<(int N, double Value)> GenerateTheoreticalCurve(string complexityNotation, int[] dataSizes)
    {
        var points = new List<(int N, double Value)>();
        var norm = complexityNotation.Trim().ToUpperInvariant();

        foreach (var n in dataSizes)
        {
            double val = 0;
            if (norm.Contains("LOG N") && norm.Contains("N LOG N"))
            {
                val = n * Math.Log2(Math.Max(1, n));
            }
            else if (norm.Contains("N²") || norm.Contains("N^2"))
            {
                val = (double)n * n;
            }
            else if (norm.Contains("LOG N"))
            {
                val = Math.Log2(Math.Max(1, n));
            }
            else if (norm.Contains("N"))
            {
                val = n;
            }
            else
            {
                val = 1;
            }

            points.Add((n, val));
        }

        return points;
    }
}
