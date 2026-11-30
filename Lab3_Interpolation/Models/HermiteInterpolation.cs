using System.Collections.Generic;

namespace Lab3_Interpolation.Models;

public sealed class HermiteInterpolation : Interpolation
{
    public override string Name => "Кубічна інтерполяція Ерміта";

    public override double Calculate(IReadOnlyList<PointD> points, double x)
    {
        ValidatePoints(points);

        int i = FindSegmentIndex(points, x);
        double x0 = points[i].X;
        double y0 = points[i].Y;
        double x1 = points[i + 1].X;
        double y1 = points[i + 1].Y;

        double dx = x1 - x0;
        double t = (x - x0) / dx;

        double m0 = EstimateDerivative(points, i);
        double m1 = EstimateDerivative(points, i + 1);

        double t2 = t * t;
        double t3 = t2 * t;

        double h00 = 2 * t3 - 3 * t2 + 1;
        double h10 = t3 - 2 * t2 + t;
        double h01 = -2 * t3 + 3 * t2;
        double h11 = t3 - t2;

        return h00 * y0 + h10 * dx * m0 + h01 * y1 + h11 * dx * m1;
    }

    private static double EstimateDerivative(IReadOnlyList<PointD> points, int index)
    {
        int n = points.Count;

        if (index == 0)
            return (points[1].Y - points[0].Y) / (points[1].X - points[0].X);

        if (index == n - 1)
            return (points[n - 1].Y - points[n - 2].Y) / (points[n - 1].X - points[n - 2].X);

        return (points[index + 1].Y - points[index - 1].Y) / (points[index + 1].X - points[index - 1].X);
    }
}