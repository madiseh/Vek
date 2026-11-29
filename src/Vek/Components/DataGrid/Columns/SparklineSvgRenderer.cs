// Copyright (c) Vek 2021
// Vek licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Vek;

/// <summary>
/// Provides high-performance inline SVG rendering for sparklines and micro-charts with zero external dependencies.
/// </summary>
public static class SparklineSvgRenderer
{
    private const string DefaultPrimaryToken = "var(--vek-palette-primary, #594ae2)";
    private const string DefaultSecondaryToken = "var(--vek-palette-secondary, #ff4081)";
    private const string DefaultSuccessToken = "var(--vek-palette-success, #00c853)";
    private const string DefaultErrorToken = "var(--vek-palette-error, #f44336)";
    private const string DefaultNeutralToken = "var(--vek-palette-lines-default, #bdbdbd)";

    /// <summary>
    /// Renders an inline SVG sparkline micro-chart into the provided <see cref="RenderTreeBuilder"/>.
    /// </summary>
    public static void RenderSparkline(
        RenderTreeBuilder builder,
        ref int sequence,
        SparklineType type,
        IEnumerable<double>? data,
        double width,
        double height,
        string? color,
        string? fillColor,
        bool showMarkers,
        double markerRadius,
        string? minMarkerColor,
        string? maxMarkerColor,
        string? positiveColor,
        string? negativeColor,
        string? zeroColor,
        double strokeWidth,
        string? customAriaLabel)
    {
        if (builder is null)
        {
            throw new ArgumentNullException(nameof(builder));
        }

        var points = data?.ToList() ?? new List<double>();
        var effectiveWidth = width > 0 ? width : 120.0;
        var effectiveHeight = height > 0 ? height : 28.0;

        var ariaLabel = !string.IsNullOrWhiteSpace(customAriaLabel)
            ? customAriaLabel
            : $"{type} sparkline with {points.Count} data points";

        builder.OpenElement(sequence++, "svg");
        builder.AddAttribute(sequence++, "class", $"vek-sparkline vek-sparkline-{type.ToString().ToLowerInvariant()}");
        builder.AddAttribute(sequence++, "viewBox", string.Create(CultureInfo.InvariantCulture, $"0 0 {effectiveWidth} {effectiveHeight}"));
        builder.AddAttribute(sequence++, "width", effectiveWidth.ToString(CultureInfo.InvariantCulture));
        builder.AddAttribute(sequence++, "height", effectiveHeight.ToString(CultureInfo.InvariantCulture));
        builder.AddAttribute(sequence++, "role", "img");
        builder.AddAttribute(sequence++, "aria-label", ariaLabel);
        builder.AddAttribute(sequence++, "style", "display:inline-block;vertical-align:middle;overflow:visible;");

        if (points.Count > 0)
        {
            switch (type)
            {
                case SparklineType.Line:
                    RenderLineChart(builder, ref sequence, points, effectiveWidth, effectiveHeight, color, strokeWidth, showMarkers, markerRadius, minMarkerColor, maxMarkerColor);
                    break;
                case SparklineType.Area:
                    RenderAreaChart(builder, ref sequence, points, effectiveWidth, effectiveHeight, color, fillColor, strokeWidth, showMarkers, markerRadius, minMarkerColor, maxMarkerColor);
                    break;
                case SparklineType.Bar:
                    RenderBarChart(builder, ref sequence, points, effectiveWidth, effectiveHeight, color, positiveColor, negativeColor, zeroColor);
                    break;
                case SparklineType.WinLoss:
                    RenderWinLossChart(builder, ref sequence, points, effectiveWidth, effectiveHeight, positiveColor, negativeColor, zeroColor);
                    break;
            }
        }

        builder.CloseElement();
    }

    private static void RenderLineChart(
        RenderTreeBuilder builder,
        ref int sequence,
        List<double> points,
        double width,
        double height,
        string? color,
        double strokeWidth,
        bool showMarkers,
        double markerRadius,
        string? minMarkerColor,
        string? maxMarkerColor)
    {
        var stroke = !string.IsNullOrWhiteSpace(color) ? color : DefaultPrimaryToken;
        var coordinates = CalculateCoordinates(points, width, height, markerRadius > 0 ? markerRadius : 2.5);

        if (coordinates.Count > 1)
        {
            var pointsBuilder = new StringBuilder();
            for (var i = 0; i < coordinates.Count; i++)
            {
                if (i > 0)
                {
                    pointsBuilder.Append(' ');
                }
                pointsBuilder.Append(coordinates[i].X.ToString("0.##", CultureInfo.InvariantCulture));
                pointsBuilder.Append(',');
                pointsBuilder.Append(coordinates[i].Y.ToString("0.##", CultureInfo.InvariantCulture));
            }

            builder.OpenElement(sequence++, "polyline");
            builder.AddAttribute(sequence++, "fill", "none");
            builder.AddAttribute(sequence++, "stroke", stroke);
            builder.AddAttribute(sequence++, "stroke-width", strokeWidth.ToString(CultureInfo.InvariantCulture));
            builder.AddAttribute(sequence++, "stroke-linecap", "round");
            builder.AddAttribute(sequence++, "stroke-linejoin", "round");
            builder.AddAttribute(sequence++, "points", pointsBuilder.ToString());
            builder.CloseElement();
        }
        else if (coordinates.Count == 1)
        {
            builder.OpenElement(sequence++, "circle");
            builder.AddAttribute(sequence++, "cx", coordinates[0].X.ToString("0.##", CultureInfo.InvariantCulture));
            builder.AddAttribute(sequence++, "cy", coordinates[0].Y.ToString("0.##", CultureInfo.InvariantCulture));
            builder.AddAttribute(sequence++, "r", (markerRadius > 0 ? markerRadius : 2.5).ToString(CultureInfo.InvariantCulture));
            builder.AddAttribute(sequence++, "fill", stroke);
            builder.CloseElement();
        }

        if (showMarkers && coordinates.Count > 0)
        {
            RenderMarkers(builder, ref sequence, points, coordinates, markerRadius, minMarkerColor, maxMarkerColor, stroke);
        }
    }

    private static void RenderAreaChart(
        RenderTreeBuilder builder,
        ref int sequence,
        List<double> points,
        double width,
        double height,
        string? color,
        string? fillColor,
        double strokeWidth,
        bool showMarkers,
        double markerRadius,
        string? minMarkerColor,
        string? maxMarkerColor)
    {
        var stroke = !string.IsNullOrWhiteSpace(color) ? color : DefaultPrimaryToken;
        var padding = markerRadius > 0 ? markerRadius : 2.5;
        var coordinates = CalculateCoordinates(points, width, height, padding);

        if (coordinates.Count > 1)
        {
            var baselineY = height - padding;
            var pathBuilder = new StringBuilder();
            pathBuilder.Append(CultureInfo.InvariantCulture, $"M {coordinates[0].X:0.##},{coordinates[0].Y:0.##}");

            for (var i = 1; i < coordinates.Count; i++)
            {
                pathBuilder.Append(CultureInfo.InvariantCulture, $" L {coordinates[i].X:0.##},{coordinates[i].Y:0.##}");
            }

            pathBuilder.Append(CultureInfo.InvariantCulture, $" L {coordinates[^1].X:0.##},{baselineY:0.##}");
            pathBuilder.Append(CultureInfo.InvariantCulture, $" L {coordinates[0].X:0.##},{baselineY:0.##} Z");

            var effectiveFill = !string.IsNullOrWhiteSpace(fillColor)
                ? fillColor
                : stroke;

            builder.OpenElement(sequence++, "path");
            builder.AddAttribute(sequence++, "d", pathBuilder.ToString());
            builder.AddAttribute(sequence++, "fill", effectiveFill);
            if (string.IsNullOrWhiteSpace(fillColor))
            {
                builder.AddAttribute(sequence++, "fill-opacity", "0.25");
            }
            builder.AddAttribute(sequence++, "stroke", "none");
            builder.CloseElement();

            // Render top boundary stroke line
            var pointsBuilder = new StringBuilder();
            for (var i = 0; i < coordinates.Count; i++)
            {
                if (i > 0)
                {
                    pointsBuilder.Append(' ');
                }
                pointsBuilder.Append(coordinates[i].X.ToString("0.##", CultureInfo.InvariantCulture));
                pointsBuilder.Append(',');
                pointsBuilder.Append(coordinates[i].Y.ToString("0.##", CultureInfo.InvariantCulture));
            }

            builder.OpenElement(sequence++, "polyline");
            builder.AddAttribute(sequence++, "fill", "none");
            builder.AddAttribute(sequence++, "stroke", stroke);
            builder.AddAttribute(sequence++, "stroke-width", strokeWidth.ToString(CultureInfo.InvariantCulture));
            builder.AddAttribute(sequence++, "stroke-linecap", "round");
            builder.AddAttribute(sequence++, "stroke-linejoin", "round");
            builder.AddAttribute(sequence++, "points", pointsBuilder.ToString());
            builder.CloseElement();
        }
        else if (coordinates.Count == 1)
        {
            builder.OpenElement(sequence++, "circle");
            builder.AddAttribute(sequence++, "cx", coordinates[0].X.ToString("0.##", CultureInfo.InvariantCulture));
            builder.AddAttribute(sequence++, "cy", coordinates[0].Y.ToString("0.##", CultureInfo.InvariantCulture));
            builder.AddAttribute(sequence++, "r", padding.ToString(CultureInfo.InvariantCulture));
            builder.AddAttribute(sequence++, "fill", stroke);
            builder.CloseElement();
        }

        if (showMarkers && coordinates.Count > 0)
        {
            RenderMarkers(builder, ref sequence, points, coordinates, markerRadius, minMarkerColor, maxMarkerColor, stroke);
        }
    }

    private static void RenderBarChart(
        RenderTreeBuilder builder,
        ref int sequence,
        List<double> points,
        double width,
        double height,
        string? color,
        string? positiveColor,
        string? negativeColor,
        string? zeroColor)
    {
        var count = points.Count;
        if (count == 0)
        {
            return;
        }

        var defaultPos = !string.IsNullOrWhiteSpace(positiveColor)
            ? positiveColor
            : (!string.IsNullOrWhiteSpace(color) ? color : DefaultPrimaryToken);
        var defaultNeg = !string.IsNullOrWhiteSpace(negativeColor) ? negativeColor : DefaultErrorToken;
        var defaultZero = !string.IsNullOrWhiteSpace(zeroColor) ? zeroColor : DefaultNeutralToken;

        var minVal = points.Min();
        var maxVal = points.Max();

        // Baseline calculation
        double baselineVal = 0.0;
        if (minVal >= 0)
        {
            baselineVal = 0.0;
        }
        else if (maxVal <= 0)
        {
            baselineVal = 0.0;
        }

        var effectiveMin = Math.Min(minVal, 0.0);
        var effectiveMax = Math.Max(maxVal, 0.0);
        var range = effectiveMax - effectiveMin;
        if (range <= 0.000001)
        {
            range = 1.0;
        }

        var barGap = 1.5;
        var totalGapWidth = barGap * (count - 1);
        var barWidth = Math.Max(1.0, (width - totalGapWidth) / count);

        var baselineY = height - ((baselineVal - effectiveMin) / range * height);
        baselineY = Math.Clamp(baselineY, 0, height);

        for (var i = 0; i < count; i++)
        {
            var val = points[i];
            var x = i * (barWidth + barGap);

            double barY;
            double barHeight;
            string barFill;

            if (val > 0)
            {
                var topY = height - ((val - effectiveMin) / range * height);
                barY = topY;
                barHeight = Math.Max(1.0, baselineY - topY);
                barFill = defaultPos;
            }
            else if (val < 0)
            {
                var bottomY = height - ((val - effectiveMin) / range * height);
                barY = baselineY;
                barHeight = Math.Max(1.0, bottomY - baselineY);
                barFill = defaultNeg;
            }
            else
            {
                barY = Math.Max(0, baselineY - 1.0);
                barHeight = 2.0;
                barFill = defaultZero;
            }

            builder.OpenElement(sequence++, "rect");
            builder.AddAttribute(sequence++, "x", x.ToString("0.##", CultureInfo.InvariantCulture));
            builder.AddAttribute(sequence++, "y", barY.ToString("0.##", CultureInfo.InvariantCulture));
            builder.AddAttribute(sequence++, "width", barWidth.ToString("0.##", CultureInfo.InvariantCulture));
            builder.AddAttribute(sequence++, "height", barHeight.ToString("0.##", CultureInfo.InvariantCulture));
            builder.AddAttribute(sequence++, "fill", barFill);
            builder.AddAttribute(sequence++, "rx", "0.5");
            builder.CloseElement();
        }
    }

    private static void RenderWinLossChart(
        RenderTreeBuilder builder,
        ref int sequence,
        List<double> points,
        double width,
        double height,
        string? positiveColor,
        string? negativeColor,
        string? zeroColor)
    {
        var count = points.Count;
        if (count == 0)
        {
            return;
        }

        var posColor = !string.IsNullOrWhiteSpace(positiveColor) ? positiveColor : DefaultSuccessToken;
        var negColor = !string.IsNullOrWhiteSpace(negativeColor) ? negativeColor : DefaultErrorToken;
        var tieColor = !string.IsNullOrWhiteSpace(zeroColor) ? zeroColor : DefaultNeutralToken;

        var barGap = 1.5;
        var totalGapWidth = barGap * (count - 1);
        var barWidth = Math.Max(1.0, (width - totalGapWidth) / count);

        var midY = height / 2.0;
        var halfBarHeight = Math.Max(2.0, (height / 2.0) - 2.0);

        for (var i = 0; i < count; i++)
        {
            var val = points[i];
            var x = i * (barWidth + barGap);

            double barY;
            double barHeight;
            string barFill;

            if (val > 0)
            {
                barY = midY - halfBarHeight;
                barHeight = halfBarHeight;
                barFill = posColor;
            }
            else if (val < 0)
            {
                barY = midY;
                barHeight = halfBarHeight;
                barFill = negColor;
            }
            else
            {
                barY = midY - 1.0;
                barHeight = 2.0;
                barFill = tieColor;
            }

            builder.OpenElement(sequence++, "rect");
            builder.AddAttribute(sequence++, "x", x.ToString("0.##", CultureInfo.InvariantCulture));
            builder.AddAttribute(sequence++, "y", barY.ToString("0.##", CultureInfo.InvariantCulture));
            builder.AddAttribute(sequence++, "width", barWidth.ToString("0.##", CultureInfo.InvariantCulture));
            builder.AddAttribute(sequence++, "height", barHeight.ToString("0.##", CultureInfo.InvariantCulture));
            builder.AddAttribute(sequence++, "fill", barFill);
            builder.AddAttribute(sequence++, "rx", "0.5");
            builder.CloseElement();
        }
    }

    private static void RenderMarkers(
        RenderTreeBuilder builder,
        ref int sequence,
        List<double> points,
        List<(double X, double Y)> coordinates,
        double markerRadius,
        string? minMarkerColor,
        string? maxMarkerColor,
        string defaultColor)
    {
        var radius = markerRadius > 0 ? markerRadius : 2.5;
        var minVal = points.Min();
        var maxVal = points.Max();

        var minFill = !string.IsNullOrWhiteSpace(minMarkerColor) ? minMarkerColor : DefaultErrorToken;
        var maxFill = !string.IsNullOrWhiteSpace(maxMarkerColor) ? maxMarkerColor : DefaultSuccessToken;

        for (var i = 0; i < points.Count; i++)
        {
            var val = points[i];
            var isMin = Math.Abs(val - minVal) < 0.000001;
            var isMax = Math.Abs(val - maxVal) < 0.000001;

            string fill;
            if (isMax)
            {
                fill = maxFill;
            }
            else if (isMin)
            {
                fill = minFill;
            }
            else
            {
                fill = defaultColor;
            }

            builder.OpenElement(sequence++, "circle");
            builder.AddAttribute(sequence++, "cx", coordinates[i].X.ToString("0.##", CultureInfo.InvariantCulture));
            builder.AddAttribute(sequence++, "cy", coordinates[i].Y.ToString("0.##", CultureInfo.InvariantCulture));
            builder.AddAttribute(sequence++, "r", radius.ToString(CultureInfo.InvariantCulture));
            builder.AddAttribute(sequence++, "fill", fill);
            builder.CloseElement();
        }
    }

    private static List<(double X, double Y)> CalculateCoordinates(List<double> points, double width, double height, double padding)
    {
        var coordinates = new List<(double X, double Y)>(points.Count);
        if (points.Count == 0)
        {
            return coordinates;
        }

        if (points.Count == 1)
        {
            coordinates.Add((width / 2.0, height / 2.0));
            return coordinates;
        }

        var minVal = points.Min();
        var maxVal = points.Max();
        var range = maxVal - minVal;
        if (range <= 0.000001)
        {
            range = 1.0;
        }

        var availableWidth = Math.Max(1.0, width - (2 * padding));
        var availableHeight = Math.Max(1.0, height - (2 * padding));
        var stepX = availableWidth / (points.Count - 1);

        for (var i = 0; i < points.Count; i++)
        {
            var x = padding + (i * stepX);
            var normalizedY = (points[i] - minVal) / range;
            var y = height - padding - (normalizedY * availableHeight);
            coordinates.Add((x, y));
        }

        return coordinates;
    }
}
