using System.Collections.Generic;

namespace Lab3_Interpolation.Models;

public sealed class LinearInterpolation : Interpolation
{
    public override string Name => "Лінійна інтерполяція";

    public override double Calculate(IReadOnlyList<PointD> points, double x)
    {
        ValidatePoints(points);

        int i = FindSegmentIndex(points, x);
        double x0 = points[i].X;
        double y0 = points[i].Y;
        double x1 = points[i + 1].X;
        double y1 = points[i + 1].Y;

        double t = (x - x0) / (x1 - x0);
        return y0 + t * (y1 - y0);
    }
}