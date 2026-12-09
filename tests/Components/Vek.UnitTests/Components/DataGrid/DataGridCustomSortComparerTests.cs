// Copyright (c) Vek 2021
// Vek licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Globalization;
using System.Linq.Expressions;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using NUnit.Framework;
using Vek.Components.DataGrid.Sorting;

namespace Vek.UnitTests.Components.DataGrid;

[TestFixture]
public class DataGridCustomSortComparerTests : BunitTest
{
    private static readonly SortItem[] SortItems =
    [
        new("Item 10", "Zulu"),
        new("item 2", "alpha"),
        new("Item 2", "Bravo"),
        new("Item 1", "Charlie")
    ];

    private static void RenderCustomSortColumns(RenderTreeBuilder builder)
    {
        builder.OpenComponent<PropertyColumn<SortItem, string>>(0);
        builder.AddAttribute(1, nameof(PropertyColumn<SortItem, string>.Property), (Expression<Func<SortItem, string>>)(item => item.Name));
        builder.AddAttribute(2, nameof(PropertyColumn<SortItem, string>.SortComparer), new NaturalSortComparer(CultureInfo.GetCultureInfo("en-US"), CompareOptions.IgnoreCase));
        builder.AddAttribute(3, nameof(PropertyColumn<SortItem, string>.Comparer), new DataGridCustomSortComparer((x, y) => StringComparer.OrdinalIgnoreCase.Compare(y?.ToString(), x?.ToString())));
        builder.CloseComponent();

        builder.OpenComponent<PropertyColumn<SortItem, string>>(4);
        builder.AddAttribute(5, nameof(PropertyColumn<SortItem, string>.Property), (Expression<Func<SortItem, string>>)(item => item.Category));
        builder.AddAttribute(6, nameof(PropertyColumn<SortItem, string>.SortComparer), new DataGridCustomSortComparer((x, y) => StringComparer.OrdinalIgnoreCase.Compare(y?.ToString(), x?.ToString())));
        builder.CloseComponent();
    }

    public sealed record SortItem(string Name, string Category);

    /// <summary>
    /// Sorts string numbers by numeric value and ignores case when configured.
    /// </summary>
    [Test]
    public void NaturalSortComparerOrdersEmbeddedNumbersAndIgnoresCase()
    {
        var comparer = new NaturalSortComparer(CultureInfo.GetCultureInfo("en-US"), CompareOptions.IgnoreCase);

        comparer.Compare("Item 2", "Item 10").Should().BeLessThan(0);
        comparer.Compare("ITEM 2", "item 2").Should().Be(0);
    }

    /// <summary>
    /// Uses the configured culture for case-insensitive string collation.
    /// </summary>
    [Test]
    public void NaturalSortComparerUsesConfiguredCulture()
    {
        var comparer = new NaturalSortComparer(CultureInfo.GetCultureInfo("tr-TR"), CompareOptions.IgnoreCase);

        comparer.Compare("I", "ı").Should().Be(0);
    }

    /// <summary>
    /// Uses the dedicated comparer for each column during a multi-column sort.
    /// </summary>
    [Test]
    public async Task DataGridMultiColumnSortUsesPerColumnSortComparers()
    {
        var component = Context.Render<VekDataGrid<SortItem>>(parameters => parameters
            .Add(grid => grid.Items, SortItems)
            .Add(grid => grid.SortMode, SortMode.Multiple)
            .Add(grid => grid.Columns, RenderCustomSortColumns));

        var headers = component.FindComponents<HeaderCell<SortItem>>();
        await component.InvokeAsync(() => headers[0].Instance.SortChangedAsync(new MouseEventArgs { Button = 0 }));
        await component.InvokeAsync(() => headers[1].Instance.SortChangedAsync(new MouseEventArgs { CtrlKey = true, Button = 0 }));

        var sortValues = component.FindAll("tbody tr")
            .Select(row => row.QuerySelectorAll("td").Select(cell => cell.TextContent.Trim()).ToArray())
            .ToArray();

        sortValues.Select(values => values[0]).Should().Equal("Item 1", "Item 2", "item 2", "Item 10");
        sortValues.Select(values => values[1]).Should().Equal("Charlie", "Bravo", "alpha", "Zulu");
    }
}
