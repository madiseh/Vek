// Copyright (c) Vek 2021
// Vek licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Rendering;
using NUnit.Framework;
using Vek.UnitTests;

namespace Vek.UnitTests.Components.DataGrid;

#nullable enable

[TestFixture]
public class SparklineColumnTests : BunitTest
{
    public record StockItem(string Symbol, double CurrentPrice, List<double> History);

    private static readonly StockItem[] SampleStocks =
    [
        new("AAPL", 150.0, [140.0, 142.5, 145.0, 143.0, 150.0]),
        new("MSFT", 280.0, [290.0, 285.0, 282.0, 278.0, 280.0]),
        new("GOOGL", 100.0, [-2.0, -1.0, 0.0, 1.0, 2.0]),
        new("EMPTY", 50.0, []),
    ];

    [Test]
    public void SparklineColumn_RendersSvgWithLineTypeByDefault()
    {
        var comp = Context.Render<VekDataGrid<StockItem>>(parameters => parameters
            .Add(p => p.Items, SampleStocks.Take(1))
            .Add(p => p.Columns, builder =>
            {
                builder.OpenComponent<PropertyColumn<StockItem, string>>(0);
                builder.AddAttribute(1, nameof(PropertyColumn<StockItem, string>.Property), (Expression<Func<StockItem, string>>)(x => x.Symbol));
                builder.CloseComponent();

                builder.OpenComponent<SparklineColumn<StockItem>>(2);
                builder.AddAttribute(3, nameof(SparklineColumn<StockItem>.ValuesFunc), (Func<StockItem, IEnumerable<double>?>)(x => x.History));
                builder.AddAttribute(4, nameof(SparklineColumn<StockItem>.Title), "Trend");
                builder.CloseComponent();
            }));

        var svg = comp.Find("svg.vek-sparkline");
        svg.Should().NotBeNull();
        svg.ClassList.Should().Contain("vek-sparkline-line");
        svg.GetAttribute("width").Should().Be("120");
        svg.GetAttribute("height").Should().Be("28");
        svg.GetAttribute("role").Should().Be("img");

        var polyline = comp.Find("svg polyline");
        polyline.Should().NotBeNull();
        polyline.GetAttribute("points").Should().NotBeNullOrWhiteSpace();
        polyline.GetAttribute("stroke").Should().Be("var(--vek-palette-primary, #594ae2)");
    }

    [Test]
    public void SparklineColumn_RendersAreaTypeWithFill()
    {
        var comp = Context.Render<VekDataGrid<StockItem>>(parameters => parameters
            .Add(p => p.Items, SampleStocks.Take(1))
            .Add(p => p.Columns, builder =>
            {
                builder.OpenComponent<SparklineColumn<StockItem>>(0);
                builder.AddAttribute(1, nameof(SparklineColumn<StockItem>.ValuesFunc), (Func<StockItem, IEnumerable<double>?>)(x => x.History));
                builder.AddAttribute(2, nameof(SparklineColumn<StockItem>.SparklineType), SparklineType.Area);
                builder.AddAttribute(3, nameof(SparklineColumn<StockItem>.Color), "#00aa00");
                builder.AddAttribute(4, nameof(SparklineColumn<StockItem>.FillColor), "#00aa0033");
                builder.CloseComponent();
            }));

        var svg = comp.Find("svg.vek-sparkline");
        svg.ClassList.Should().Contain("vek-sparkline-area");

        var path = comp.Find("svg path");
        path.Should().NotBeNull();
        path.GetAttribute("fill").Should().Be("#00aa0033");

        var polyline = comp.Find("svg polyline");
        polyline.Should().NotBeNull();
        polyline.GetAttribute("stroke").Should().Be("#00aa00");
    }

    [Test]
    public void SparklineColumn_RendersBarTypeWithCustomDimensions()
    {
        var comp = Context.Render<VekDataGrid<StockItem>>(parameters => parameters
            .Add(p => p.Items, SampleStocks.Take(1))
            .Add(p => p.Columns, builder =>
            {
                builder.OpenComponent<SparklineColumn<StockItem>>(0);
                builder.AddAttribute(1, nameof(SparklineColumn<StockItem>.ValuesFunc), (Func<StockItem, IEnumerable<double>?>)(x => x.History));
                builder.AddAttribute(2, nameof(SparklineColumn<StockItem>.SparklineType), SparklineType.Bar);
                builder.AddAttribute(3, nameof(SparklineColumn<StockItem>.ChartWidth), 100.0);
                builder.AddAttribute(4, nameof(SparklineColumn<StockItem>.ChartHeight), 35.0);
                builder.CloseComponent();
            }));

        var svg = comp.Find("svg.vek-sparkline");
        svg.ClassList.Should().Contain("vek-sparkline-bar");
        svg.GetAttribute("width").Should().Be("100");
        svg.GetAttribute("height").Should().Be("35");

        var rects = comp.FindAll("svg rect");
        rects.Count.Should().Be(5);
    }

    [Test]
    public void SparklineColumn_RendersWinLossType()
    {
        var comp = Context.Render<VekDataGrid<StockItem>>(parameters => parameters
            .Add(p => p.Items, SampleStocks.Skip(2).Take(1)) // GOOGL has [-2.0, -1.0, 0.0, 1.0, 2.0]
            .Add(p => p.Columns, builder =>
            {
                builder.OpenComponent<SparklineColumn<StockItem>>(0);
                builder.AddAttribute(1, nameof(SparklineColumn<StockItem>.ValuesFunc), (Func<StockItem, IEnumerable<double>?>)(x => x.History));
                builder.AddAttribute(2, nameof(SparklineColumn<StockItem>.SparklineType), SparklineType.WinLoss);
                builder.AddAttribute(3, nameof(SparklineColumn<StockItem>.PositiveColor), "green");
                builder.AddAttribute(4, nameof(SparklineColumn<StockItem>.NegativeColor), "red");
                builder.AddAttribute(5, nameof(SparklineColumn<StockItem>.ZeroColor), "gray");
                builder.CloseComponent();
            }));

        var svg = comp.Find("svg.vek-sparkline");
        svg.ClassList.Should().Contain("vek-sparkline-winloss");

        var rects = comp.FindAll("svg rect");
        rects.Count.Should().Be(5);
        rects[0].GetAttribute("fill").Should().Be("red");
        rects[1].GetAttribute("fill").Should().Be("red");
        rects[2].GetAttribute("fill").Should().Be("gray");
        rects[3].GetAttribute("fill").Should().Be("green");
        rects[4].GetAttribute("fill").Should().Be("green");
    }

    [Test]
    public void SparklineColumn_ShowsMarkersWithMinMaxHighlights()
    {
        var comp = Context.Render<VekDataGrid<StockItem>>(parameters => parameters
            .Add(p => p.Items, SampleStocks.Take(1)) // AAPL: [140.0, 142.5, 145.0, 143.0, 150.0]
            .Add(p => p.Columns, builder =>
            {
                builder.OpenComponent<SparklineColumn<StockItem>>(0);
                builder.AddAttribute(1, nameof(SparklineColumn<StockItem>.ValuesFunc), (Func<StockItem, IEnumerable<double>?>)(x => x.History));
                builder.AddAttribute(2, nameof(SparklineColumn<StockItem>.SparklineType), SparklineType.Line);
                builder.AddAttribute(3, nameof(SparklineColumn<StockItem>.ShowMarkers), true);
                builder.AddAttribute(4, nameof(SparklineColumn<StockItem>.MinMarkerColor), "blue");
                builder.AddAttribute(5, nameof(SparklineColumn<StockItem>.MaxMarkerColor), "gold");
                builder.CloseComponent();
            }));

        var circles = comp.FindAll("svg circle");
        circles.Count.Should().Be(5);

        // Min value is index 0 (140.0) -> blue
        circles[0].GetAttribute("fill").Should().Be("blue");
        // Max value is index 4 (150.0) -> gold
        circles[4].GetAttribute("fill").Should().Be("gold");
    }

    [Test]
    public void SparklineColumn_EmptyData_RendersEmptySvgWithAriaLabel()
    {
        var comp = Context.Render<VekDataGrid<StockItem>>(parameters => parameters
            .Add(p => p.Items, SampleStocks.Skip(3).Take(1)) // EMPTY item
            .Add(p => p.Columns, builder =>
            {
                builder.OpenComponent<SparklineColumn<StockItem>>(0);
                builder.AddAttribute(1, nameof(SparklineColumn<StockItem>.ValuesFunc), (Func<StockItem, IEnumerable<double>?>)(x => x.History));
                builder.AddAttribute(2, nameof(SparklineColumn<StockItem>.AriaLabelFunc), (Func<StockItem, string?>)(x => $"Trend for {x.Symbol}"));
                builder.CloseComponent();
            }));

        var svg = comp.Find("svg.vek-sparkline");
        svg.Should().NotBeNull();
        svg.GetAttribute("aria-label").Should().Be("Trend for EMPTY");
        comp.FindAll("svg polyline").Should().BeEmpty();
        comp.FindAll("svg rect").Should().BeEmpty();
    }
}
