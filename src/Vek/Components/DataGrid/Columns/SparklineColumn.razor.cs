// Copyright (c) Vek 2021
// Vek licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using Vek.State;

namespace Vek;

/// <summary>
/// Renders an inline SVG micro-chart (Line, Area, Bar, WinLoss) for a data row in a <see cref="VekDataGrid{T}"/>.
/// </summary>
/// <typeparam name="T">The type of item represented by each row in the data grid.</typeparam>
public partial class SparklineColumn<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T> : Column<T>
{
    private readonly ParameterState<SparklineType> _sparklineTypeState;
    private readonly ParameterState<double> _chartWidthState;
    private readonly ParameterState<double> _chartHeightState;
    private readonly ParameterState<string?> _colorState;
    private readonly ParameterState<string?> _fillColorState;
    private readonly ParameterState<bool> _showMarkersState;
    private readonly ParameterState<double> _markerRadiusState;
    private readonly ParameterState<string?> _minMarkerColorState;
    private readonly ParameterState<string?> _maxMarkerColorState;
    private readonly ParameterState<string?> _positiveColorState;
    private readonly ParameterState<string?> _negativeColorState;
    private readonly ParameterState<string?> _zeroColorState;
    private readonly ParameterState<double> _strokeWidthState;

    /// <summary>
    /// Function to retrieve the numeric data points for this sparkline from each row item.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.DataGrid.Data)]
    public Func<T, IEnumerable<double>?>? ValuesFunc { get; set; }

    /// <summary>
    /// Function to retrieve an accessible ARIA label for the sparkline in a specific row.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.DataGrid.Behavior)]
    public Func<T, string?>? AriaLabelFunc { get; set; }

    /// <summary>
    /// The type of sparkline to render (Line, Area, Bar, WinLoss).
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="SparklineType.Line"/>.
    /// </remarks>
    [Parameter, ParameterState]
    [Category(CategoryTypes.DataGrid.Appearance)]
    public SparklineType SparklineType { get; set; } = SparklineType.Line;

    /// <summary>
    /// The rendered width in CSS pixels of the sparkline SVG.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>120.0</c>.
    /// </remarks>
    [Parameter, ParameterState]
    [Category(CategoryTypes.DataGrid.Appearance)]
    public double ChartWidth { get; set; } = 120.0;

    /// <summary>
    /// The rendered height in CSS pixels of the sparkline SVG.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>28.0</c>.
    /// </remarks>
    [Parameter, ParameterState]
    [Category(CategoryTypes.DataGrid.Appearance)]
    public double ChartHeight { get; set; } = 28.0;

    /// <summary>
    /// The primary stroke or bar color for the sparkline (CSS color or design token).
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c> (which resolves to <c>var(--vek-palette-primary)</c>).
    /// </remarks>
    [Parameter, ParameterState]
    [Category(CategoryTypes.DataGrid.Appearance)]
    public string? Color { get; set; }

    /// <summary>
    /// The fill color used in Area sparklines.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c> (which uses <see cref="Color"/> with 25% opacity).
    /// </remarks>
    [Parameter, ParameterState]
    [Category(CategoryTypes.DataGrid.Appearance)]
    public string? FillColor { get; set; }

    /// <summary>
    /// Whether to display circular markers at data points on Line and Area sparklines.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>false</c>.
    /// </remarks>
    [Parameter, ParameterState]
    [Category(CategoryTypes.DataGrid.Appearance)]
    public bool ShowMarkers { get; set; }

    /// <summary>
    /// The radius of point markers in CSS pixels.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>2.5</c>.
    /// </remarks>
    [Parameter, ParameterState]
    [Category(CategoryTypes.DataGrid.Appearance)]
    public double MarkerRadius { get; set; } = 2.5;

    /// <summary>
    /// The color highlight for the minimum data point marker.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c> (resolves to <c>var(--vek-palette-error)</c>).
    /// </remarks>
    [Parameter, ParameterState]
    [Category(CategoryTypes.DataGrid.Appearance)]
    public string? MinMarkerColor { get; set; }

    /// <summary>
    /// The color highlight for the maximum data point marker.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c> (resolves to <c>var(--vek-palette-success)</c>).
    /// </remarks>
    [Parameter, ParameterState]
    [Category(CategoryTypes.DataGrid.Appearance)]
    public string? MaxMarkerColor { get; set; }

    /// <summary>
    /// The color used for positive values in Bar and WinLoss sparklines.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c> (resolves to <c>var(--vek-palette-success)</c> for WinLoss, primary color for Bar).
    /// </remarks>
    [Parameter, ParameterState]
    [Category(CategoryTypes.DataGrid.Appearance)]
    public string? PositiveColor { get; set; }

    /// <summary>
    /// The color used for negative values in Bar and WinLoss sparklines.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c> (resolves to <c>var(--vek-palette-error)</c>).
    /// </remarks>
    [Parameter, ParameterState]
    [Category(CategoryTypes.DataGrid.Appearance)]
    public string? NegativeColor { get; set; }

    /// <summary>
    /// The color used for zero or tie values in Bar and WinLoss sparklines.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c> (resolves to <c>var(--vek-palette-lines-default)</c>).
    /// </remarks>
    [Parameter, ParameterState]
    [Category(CategoryTypes.DataGrid.Appearance)]
    public string? ZeroColor { get; set; }

    /// <summary>
    /// The stroke width in CSS pixels for Line and Area sparklines.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>1.5</c>.
    /// </remarks>
    [Parameter, ParameterState]
    [Category(CategoryTypes.DataGrid.Appearance)]
    public double StrokeWidth { get; set; } = 1.5;

    /// <inheritdoc />
    public override string PropertyName { get; } = Guid.NewGuid().ToString();

    /// <inheritdoc />
    protected internal override Type PropertyType => typeof(IEnumerable<double>);

    /// <inheritdoc />
    protected internal override object? CellContent(T item) => ValuesFunc?.Invoke(item);

    /// <inheritdoc />
    protected internal override object? PropertyFunc(T item) => ValuesFunc?.Invoke(item);

    /// <inheritdoc />
    protected internal override void SetProperty(object? item, object? value)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="SparklineColumn{T}"/> class.
    /// </summary>
    public SparklineColumn()
    {
        Tag = "sparkline-column";
        Sortable = false;
        Filterable = false;
        Editable = false;
        Groupable = false;

        using var scope = CreateRegisterScope();
        _sparklineTypeState = scope.RegisterParameter<SparklineType>(nameof(SparklineType))
            .WithParameter(() => SparklineType);
        _chartWidthState = scope.RegisterParameter<double>(nameof(ChartWidth))
            .WithParameter(() => ChartWidth);
        _chartHeightState = scope.RegisterParameter<double>(nameof(ChartHeight))
            .WithParameter(() => ChartHeight);
        _colorState = scope.RegisterParameter<string?>(nameof(Color))
            .WithParameter(() => Color);
        _fillColorState = scope.RegisterParameter<string?>(nameof(FillColor))
            .WithParameter(() => FillColor);
        _showMarkersState = scope.RegisterParameter<bool>(nameof(ShowMarkers))
            .WithParameter(() => ShowMarkers);
        _markerRadiusState = scope.RegisterParameter<double>(nameof(MarkerRadius))
            .WithParameter(() => MarkerRadius);
        _minMarkerColorState = scope.RegisterParameter<string?>(nameof(MinMarkerColor))
            .WithParameter(() => MinMarkerColor);
        _maxMarkerColorState = scope.RegisterParameter<string?>(nameof(MaxMarkerColor))
            .WithParameter(() => MaxMarkerColor);
        _positiveColorState = scope.RegisterParameter<string?>(nameof(PositiveColor))
            .WithParameter(() => PositiveColor);
        _negativeColorState = scope.RegisterParameter<string?>(nameof(NegativeColor))
            .WithParameter(() => NegativeColor);
        _zeroColorState = scope.RegisterParameter<string?>(nameof(ZeroColor))
            .WithParameter(() => ZeroColor);
        _strokeWidthState = scope.RegisterParameter<double>(nameof(StrokeWidth))
            .WithParameter(() => StrokeWidth);
    }
}
