using System;
using System.Collections.Generic;

namespace Lab3_Interpolation.Models;

public abstract class Interpolation
{
    public abstract string Name { get; }

    public abstract double Calculate(IReadOnlyList<PointD> points, double x);

    protected static void ValidatePoints(IReadOnlyList<PointD> points)
    {
        if (points is null)
            throw new ArgumentNullException(nameof(points));

        if (points.Count < 2)
            throw new ArgumentException("Потрібно щонайменше 2 опорні точки.", nameof(points));

        for (int i = 1; i < points.Count; i++)
        {
            if (points[i].X <= points[i - 1].X)
            {
                throw new ArgumentException(
                    $"Координати X повинні строго зростати (заборонено однакові X). Помилка на індексі {i}: {points[i - 1].X} >= {points[i].X}");
            }
        }
    }

    protected static int FindSegmentIndex(IReadOnlyList<PointD> points, double x)
    {
        if (x <= points[0].X) return 0;
        if (x >= points[^1].X) return points.Count - 2;

        int left = 0;
        int right = points.Count - 2;

        while (left <= right)
        {
            int mid = left + (right - left) / 2;
            if (x >= points[mid].X && x <= points[mid + 1].X)
                return mid;

            if (x < points[mid].X)
                right = mid - 1;
            else
                left = mid + 1;
        }

        return points.Count - 2;
    }
}
