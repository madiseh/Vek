using System.Globalization;
using System.Linq.Expressions;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using NUnit.Framework;
using Vek.UnitTests;

namespace Vek.UnitTests.Components.DataGrid;

[TestFixture]
public class DataGridGroupFooterTests : BunitTest
{
    private sealed record Sale(string Department, string Team, decimal Revenue);

    private static readonly Sale[] Sales =
    [
        new("Engineering", "Platform", 10m),
        new("Engineering", "Platform", 20m),
        new("Engineering", "Applications", 5m),
        new("Operations", "Support", 30m)
    ];

    private static RenderFragment Columns => builder =>
    {
        builder.OpenComponent<PropertyColumn<Sale, string>>(0);
        builder.AddAttribute(1, nameof(PropertyColumn<Sale, string>.Property), (Expression<Func<Sale, string>>)(sale => sale.Department));
        builder.AddAttribute(2, nameof(Column<Sale>.Title), "Department");
        builder.AddAttribute(3, nameof(Column<Sale>.Groupable), true);
        builder.AddAttribute(4, nameof(Column<Sale>.Grouping), true);
        builder.AddAttribute(5, nameof(Column<Sale>.GroupByOrder), 0);
        builder.AddAttribute(6, nameof(Column<Sale>.GroupFooterTemplate), (RenderFragment<FooterContext<Sale>>)(context => content =>
            content.AddContent(0, $"Group items: {context.Items.Count()}")));
        builder.CloseComponent();

        builder.OpenComponent<PropertyColumn<Sale, string>>(7);
        builder.AddAttribute(8, nameof(PropertyColumn<Sale, string>.Property), (Expression<Func<Sale, string>>)(sale => sale.Team));
        builder.AddAttribute(9, nameof(Column<Sale>.Title), "Team");
        builder.AddAttribute(10, nameof(Column<Sale>.Groupable), true);
        builder.AddAttribute(11, nameof(Column<Sale>.Grouping), true);
        builder.AddAttribute(12, nameof(Column<Sale>.GroupByOrder), 1);
        builder.CloseComponent();

        builder.OpenComponent<PropertyColumn<Sale, decimal>>(13);
        builder.AddAttribute(14, nameof(PropertyColumn<Sale, decimal>.Property), (Expression<Func<Sale, decimal>>)(sale => sale.Revenue));
        builder.AddAttribute(15, nameof(Column<Sale>.AggregateDefinitions), new[]
        {
            new AggregateDefinition<Sale>
            {
                Type = AggregateType.Sum,
                DisplayFormat = "Sum {0:N0}",
                Culture = CultureInfo.InvariantCulture
            },
            new AggregateDefinition<Sale>
            {
                Type = AggregateType.Avg,
                DisplayFormat = "Average {0:N1}",
                Culture = CultureInfo.InvariantCulture
            }
        });
        builder.CloseComponent();
    };

    /// <summary>Renders the grouped sales grid with the requested group footer visibility.</summary>
    /// <param name="showGroupFooters">Whether group summary rows should be visible.</param>
    private IRenderedComponent<VekDataGrid<Sale>> RenderGrid(bool showGroupFooters)
    {
        return Context.Render<VekDataGrid<Sale>>(parameters => parameters
            .Add(grid => grid.Items, Sales)
            .Add(grid => grid.Groupable, true)
            .Add(grid => grid.GroupExpanded, true)
            .Add(grid => grid.ShowGroupFooters, showGroupFooters)
            .Add(grid => grid.Columns, Columns));
    }

    /// <summary>Every expanded grouping level gets a scoped summary and total aggregates stack into rows.</summary>
    [Test]
    public void GroupFooters_RenderAtEveryLevelAndStackTotals()
    {
        var grid = RenderGrid(showGroupFooters: true);

        grid.FindAll("tbody tr.vek-data-grid-group-footer-row").Count.Should().Be(10);
        grid.FindAll("tbody tr.vek-data-grid-group-footer-row td")
            .Select(cell => cell.TextContent)
            .Should().Contain(text => text.Contains("Group items: 3", StringComparison.Ordinal))
            .And.Contain(text => text.Contains("Group items: 2", StringComparison.Ordinal));

        var totalRows = grid.FindAll("tfoot tr.vek-data-grid-total-footer-row");
        totalRows.Count.Should().Be(2);
        totalRows[0].TextContent.Should().Contain("Sum 65");
        totalRows[1].TextContent.Should().Contain("Average 16.3");
    }

    /// <summary>Hiding group footers leaves the overall footer summaries visible.</summary>
    [Test]
    public void ShowGroupFooters_FalseKeepsTotalFooter()
    {
        var grid = RenderGrid(showGroupFooters: false);

        grid.FindAll("tbody tr.vek-data-grid-group-footer-row").Should().BeEmpty();
        grid.FindAll("tfoot tr.vek-data-grid-total-footer-row").Count.Should().Be(2);
    }
}
