// Copyright (c) Vek 2021
// Vek licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Linq.Expressions;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using NUnit.Framework;

namespace Vek.UnitTests;

[TestFixture]
public class DataGridColumnBandTests : BunitTest
{
    /// <summary>
    /// Nested bands merge adjacent headers while unbanded and shallower columns span remaining header rows.
    /// </summary>
    [Test]
    public void NestedBands_CalculateColumnAndRowSpans()
    {
        var component = Context.Render<VekDataGrid<BandItem>>(parameters => parameters
            .Add(grid => grid.Items, new[] { new BandItem("Ada", 37, "Active", "Engineering") })
            .Add(grid => grid.Columns, builder =>
            {
                builder.OpenComponent<DataGridColumnBand<BandItem>>(0);
                builder.AddAttribute(1, nameof(DataGridColumnBand<BandItem>.Title), "Person");
                builder.AddAttribute(2, nameof(DataGridColumnBand<BandItem>.ChildContent), (RenderFragment)(bandBuilder =>
                {
                    bandBuilder.OpenComponent<DataGridColumnBand<BandItem>>(0);
                    bandBuilder.AddAttribute(1, nameof(DataGridColumnBand<BandItem>.Title), "Identity");
                    bandBuilder.AddAttribute(2, nameof(DataGridColumnBand<BandItem>.ChildContent), (RenderFragment)(columnBuilder =>
                    {
                        OpenPropertyColumn(columnBuilder, 0, item => item.Name, "Name");
                        OpenPropertyColumn(columnBuilder, 3, item => item.Age, "Age");
                    }));
                    bandBuilder.CloseComponent();
                    OpenPropertyColumn(bandBuilder, 3, item => item.Status, "Status");
                }));
                builder.CloseComponent();
                OpenPropertyColumn(builder, 3, item => item.Department, "Department");
            }));

        var rows = component.FindAll("thead tr.vek-datagrid-header-band-row");
        var nameColumn = component.Instance.RenderedColumns.Single(column => column.Title == "Name");
        nameColumn.HeaderBand?.Title.Should().Be("Identity");
        nameColumn.HeaderBand?.ParentBand?.Title.Should().Be("Person");
        component.Instance.HeaderBandDepth.Should().Be(2);
        component.FindComponents<DataGridHeaderBandRow>().Should().HaveCount(3);
        rows.Should().HaveCount(3);
        rows[0].QuerySelector("th[scope=colgroup]")!.TextContent.Should().Be("Person");
        rows[0].QuerySelector("th[scope=colgroup]")!.GetAttribute("colspan").Should().Be("3");
        rows[0].QuerySelector("th[scope=col]")!.TextContent.Should().Contain("Department");
        rows[0].QuerySelector("th[scope=col]")!.GetAttribute("rowspan").Should().Be("3");
        rows[1].QuerySelector("th[scope=colgroup]")!.TextContent.Should().Be("Identity");
        rows[1].QuerySelector("th[scope=colgroup]")!.GetAttribute("colspan").Should().Be("2");
        rows[1].QuerySelector("th[scope=col]")!.TextContent.Should().Contain("Status");
        rows[1].QuerySelector("th[scope=col]")!.GetAttribute("rowspan").Should().Be("2");
        rows[2].QuerySelectorAll("th[scope=col]").Should().HaveCount(2);
    }

    /// <summary>
    /// A header band containing pinned columns inherits the sticky position of its first column.
    /// </summary>
    [Test]
    public void PinnedColumns_KeepTheirBandHeaderSticky()
    {
        var component = Context.Render<VekDataGrid<BandItem>>(parameters => parameters
            .Add(grid => grid.Items, new[] { new BandItem("Ada", 37, "Active", "Engineering") })
            .Add(grid => grid.Columns, builder =>
            {
                builder.OpenComponent<DataGridColumnBand<BandItem>>(0);
                builder.AddAttribute(1, nameof(DataGridColumnBand<BandItem>.Title), "Pinned");
                builder.AddAttribute(2, nameof(DataGridColumnBand<BandItem>.ChildContent), (RenderFragment)(columnBuilder =>
                {
                    OpenPinnedPropertyColumn(columnBuilder, 0, item => item.Name, "Name");
                    OpenPinnedPropertyColumn(columnBuilder, 3, item => item.Status, "Status");
                }));
                builder.CloseComponent();
            }));

        var bandHeader = component.Find("thead th[scope=colgroup]");
        bandHeader.ClassList.Should().Contain("sticky-left");
        bandHeader.GetAttribute("style").Should().Contain("left:");
    }

    private static void OpenPropertyColumn<TValue>(RenderTreeBuilder builder, int sequence, Expression<Func<BandItem, TValue>> property, string title)
    {
        builder.OpenComponent<PropertyColumn<BandItem, TValue>>(sequence);
        builder.AddAttribute(sequence + 1, nameof(PropertyColumn<BandItem, TValue>.Property), property);
        builder.AddAttribute(sequence + 2, nameof(PropertyColumn<BandItem, TValue>.Title), title);
        builder.CloseComponent();
    }

    private static void OpenPinnedPropertyColumn<TValue>(RenderTreeBuilder builder, int sequence, Expression<Func<BandItem, TValue>> property, string title)
    {
        builder.OpenComponent<PropertyColumn<BandItem, TValue>>(sequence);
        builder.AddAttribute(sequence + 1, nameof(PropertyColumn<BandItem, TValue>.Property), property);
        builder.AddAttribute(sequence + 2, nameof(PropertyColumn<BandItem, TValue>.Title), title);
        builder.AddAttribute(sequence + 3, nameof(PropertyColumn<BandItem, TValue>.FixedStyle), DataGridFixedStyle.Left);
        builder.CloseComponent();
    }

    private sealed record BandItem(string Name, int Age, string Status, string Department);
}
