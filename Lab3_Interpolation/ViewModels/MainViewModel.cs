using Lab3_Interpolation.Models;
using Lab3_Interpolation.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;

namespace Lab3_Interpolation.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private const double XMin = 0.0;
    private const double XMax = 2.0 * Math.PI;
    private const double CanvasWidth = 760.0;
    private const double MainCanvasHeight = 320.0;
    private const double ErrorCanvasHeight = 160.0;
    private const double Padding = 25.0;

    // Поліморфний масив реалізацій інтерполяції (Завдання 5)
    private readonly Interpolation[] _interpolators =
    [
        new LinearInterpolation(),
        new HermiteInterpolation()
    ];

    private double _h1 = 1.0;
    private double _h2 = 0.05;
    private bool _isNonUniformGrid;
    private bool _showReference = true;
    private bool _showNodes = true;
    private bool _showLinear = true;
    private bool _showHermite = true;

    private string _validationMessage = string.Empty;
    private string _verificationReport = string.Empty;

    private PointCollection _referencePoints = [];
    private PointCollection _linearPoints = [];
    private PointCollection _hermitePoints = [];
    private PointCollection _linearErrorPoints = [];
    private PointCollection _hermiteErrorPoints = [];
    private List<Point> _nodeScreenPoints = [];

    public event PropertyChangedEventHandler? PropertyChanged;

    public MainViewModel()
    {
        Recalculate();
    }

    public double H1
    {
        get => _h1;
        set
        {
            if (SetField(ref _h1, value))
                Recalculate();
        }
    }

    public double H2
    {
        get => _h2;
        set
        {
            if (SetField(ref _h2, value))
                Recalculate();
        }
    }

    public bool IsNonUniformGrid
    {
        get => _isNonUniformGrid;
        set
        {
            if (SetField(ref _isNonUniformGrid, value))
                Recalculate();
        }
    }

    public bool ShowReference
    {
        get => _showReference;
        set => SetField(ref _showReference, value);
    }

    public bool ShowNodes
    {
        get => _showNodes;
        set => SetField(ref _showNodes, value);
    }

    public bool ShowLinear
    {
        get => _showLinear;
        set => SetField(ref _showLinear, value);
    }

    public bool ShowHermite
    {
        get => _showHermite;
        set => SetField(ref _showHermite, value);
    }

    public string ValidationMessage
    {
        get => _validationMessage;
        private set => SetField(ref _validationMessage, value);
    }

    public string VerificationReport
    {
        get => _verificationReport;
        private set => SetField(ref _verificationReport, value);
    }

    public PointCollection ReferencePoints
    {
        get => _referencePoints;
        private set => SetField(ref _referencePoints, value);
    }

    public PointCollection LinearPoints
    {
        get => _linearPoints;
        private set => SetField(ref _linearPoints, value);
    }

    public PointCollection HermitePoints
    {
        get => _hermitePoints;
        private set => SetField(ref _hermitePoints, value);
    }

    public PointCollection LinearErrorPoints
    {
        get => _linearErrorPoints;
        private set => SetField(ref _linearErrorPoints, value);
    }

    public PointCollection HermiteErrorPoints
    {
        get => _hermiteErrorPoints;
        private set => SetField(ref _hermiteErrorPoints, value);
    }

    public List<Point> NodeScreenPoints
    {
        get => _nodeScreenPoints;
        private set => SetField(ref _nodeScreenPoints, value);
    }

    // Еталонна функція f(x) = sin(x)
    private static double TargetFunction(double x) => Math.Sin(x);

    private void Recalculate()
    {
        // Валідація кроку h2 < h1 (Завдання 4)
        if (H1 <= 0 || H2 <= 0)
        {
            ValidationMessage = "Помилка: кроки h₁ та h₂ повинні бути більшими за 0.";
            return;
        }

        if (H2 >= H1)
        {
            ValidationMessage = $"Помилка: крок інтерполяції h₂ ({H2:F3}) має бути меншим за крок вузлів h₁ ({H1:F3})!";
            return;
        }

        ValidationMessage = string.Empty;

        try
        {
            // 1. Формування масиву опорних точок A1 з кроком h1
            var arrayA1 = GenerateNodes(XMin, XMax, H1, IsNonUniformGrid);
            double actualMaxX = arrayA1[^1].X;

            // 2. Обчислення масиву A2 з дрібнішим кроком h2 через поліморфний масив Interpolation[]
            var interpolatedSeries = new List<List<PointD>>(_interpolators.Length);
            var errorSeries = new List<List<PointD>>(_interpolators.Length);

            foreach (var interpolator in _interpolators)
            {
                var pointsA2 = new List<PointD>();
                var errors = new List<PointD>();

                for (double x = XMin; x <= actualMaxX + 1e-9; x += H2)
                {
                    double clampedX = Math.Min(x, actualMaxX);
                    double approxY = interpolator.Calculate(arrayA1, clampedX);
                    double exactY = TargetFunction(clampedX);

                    pointsA2.Add(new PointD(clampedX, approxY));
                    errors.Add(new PointD(clampedX, Math.Abs(exactY - approxY)));
                }

                interpolatedSeries.Add(pointsA2);
                errorSeries.Add(errors);
            }

            // Еталонна крива з дрібним кроком для гладкого малювання
            var refList = new List<PointD>();
            for (double x = XMin; x <= actualMaxX; x += 0.02)
            {
                refList.Add(new PointD(x, TargetFunction(x)));
            }
            refList.Add(new PointD(actualMaxX, TargetFunction(actualMaxX)));

            // 3. Перевірка правильності у вузлах інтерполяції
            VerifyNodesAccuracy(arrayA1);

            // 4. Перетворення математичних координат у координати WPF Canvas
            double yMin = -1.3;
            double yMax = 1.3;

            ReferencePoints = ToScreenPoints(refList, XMin, actualMaxX, yMin, yMax, CanvasWidth, MainCanvasHeight);
            LinearPoints = ToScreenPoints(interpolatedSeries[0], XMin, actualMaxX, yMin, yMax, CanvasWidth, MainCanvasHeight);
            HermitePoints = ToScreenPoints(interpolatedSeries[1], XMin, actualMaxX, yMin, yMax, CanvasWidth, MainCanvasHeight);

            var nodesScreen = new List<Point>(arrayA1.Count);
            foreach (var node in arrayA1)
            {
                nodesScreen.Add(MapToScreen(node, XMin, actualMaxX, yMin, yMax, CanvasWidth, MainCanvasHeight));
            }
            NodeScreenPoints = nodesScreen;

            // Масштабування графіка похибки
            double maxError = 0.001;
            foreach (var series in errorSeries)
            {
                foreach (var pt in series)
                {
                    if (pt.Y > maxError) maxError = pt.Y;
                }
            }

            LinearErrorPoints = ToScreenPoints(errorSeries[0], XMin, actualMaxX, 0, maxError * 1.1, CanvasWidth, ErrorCanvasHeight);
            HermiteErrorPoints = ToScreenPoints(errorSeries[1], XMin, actualMaxX, 0, maxError * 1.1, CanvasWidth, ErrorCanvasHeight);
        }
        catch (Exception ex)
        {
            ValidationMessage = ex.Message;
        }
    }

    private static List<PointD> GenerateNodes(double start, double end, double step, bool nonUniform)
    {
        var nodes = new List<PointD>();
        var rng = new Random(42);

        double x = start;
        while (x < end)
        {
            nodes.Add(new PointD(x, TargetFunction(x)));
            double currentStep = nonUniform ? step * (0.6 + rng.NextDouble() * 0.8) : step;
            x += currentStep;
        }
        nodes.Add(new PointD(end, TargetFunction(end)));

        return nodes;
    }

    private void VerifyNodesAccuracy(IReadOnlyList<PointD> nodes)
    {
        double maxLinearNodeErr = 0;
        double maxHermiteNodeErr = 0;

        foreach (var node in nodes)
        {
            double errLin = Math.Abs(_interpolators[0].Calculate(nodes, node.X) - node.Y);
            double errHer = Math.Abs(_interpolators[1].Calculate(nodes, node.X) - node.Y);

            if (errLin > maxLinearNodeErr) maxLinearNodeErr = errLin;
            if (errHer > maxHermiteNodeErr) maxHermiteNodeErr = errHer;
        }

        VerificationReport = $"Вузлів A1: {nodes.Count} | Макс. похибка у вузлах — Лінійна: {maxLinearNodeErr:E2}, Ерміта: {maxHermiteNodeErr:E2}";
    }

    private static PointCollection ToScreenPoints(
        IReadOnlyList<PointD> data,
        double xMin, double xMax,
        double yMin, double yMax,
        double width, double height)
    {
        var collection = new PointCollection(data.Count);
        foreach (var pt in data)
        {
            collection.Add(MapToScreen(pt, xMin, xMax, yMin, yMax, width, height));
        }
        return collection;
    }

    private static Point MapToScreen(
        PointD pt,
        double xMin, double xMax,
        double yMin, double yMax,
        double width, double height)
    {
        double usableW = width - 2 * Padding;
        double usableH = height - 2 * Padding;

        double screenX = Padding + (pt.X - xMin) / (xMax - xMin) * usableW;
        double screenY = height - Padding - (pt.Y - yMin) / (yMax - yMin) * usableH;

        return new Point(screenX, screenY);
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}