// Copyright (c) Vek 2021
// Vek licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Threading.Tasks;
using AngleSharp.Dom;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using NUnit.Framework;
using Vek.UnitTests.Viewer;

namespace Vek.UnitTests.Components;

[TestFixture]
public class DataGridLoadingOverlayTests : BunitTest
{
    public class TestItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
    }

    /// <summary>
    /// Keeps the default loading indicator and existing row rendering behavior intact.
    /// </summary>
    [Test]
    public void Loading_Default_RendersLinearProgressBar_BackwardsCompatibility()
    {
        var items = new List<TestItem>
        {
            new() { Id = 1, Name = "Item 1", Price = 10.5m },
            new() { Id = 2, Name = "Item 2", Price = 20.0m }
        };

        var comp = Context.Render<VekDataGrid<TestItem>>(parameters => parameters
            .Add(p => p.Items, items)
            .Add(p => p.Loading, true)
            .Add(p => p.Columns, builder =>
            {
                builder.OpenComponent<PropertyColumn<TestItem, int>>(0);
                builder.AddAttribute(1, nameof(PropertyColumn<TestItem, int>.Property), (System.Linq.Expressions.Expression<System.Func<TestItem, int>>)(x => x.Id));
                builder.CloseComponent();

                builder.OpenComponent<PropertyColumn<TestItem, string>>(2);
                builder.AddAttribute(3, nameof(PropertyColumn<TestItem, string>.Property), (System.Linq.Expressions.Expression<System.Func<TestItem, string>>)(x => x.Name));
                builder.CloseComponent();
            }));

        // Backwards compatibility: default LoadingMode is LinearProgressBar
        comp.Instance.LoadingMode.Should().Be(DataGridLoadingMode.LinearProgressBar);
        comp.Find("table.vek-table-root").GetAttribute("aria-busy").Should().Be("true");
        comp.Find("table.vek-table-root").HasAttribute("inert").Should().BeTrue();

        // Progress bar should be rendered in thead
        var loadingBar = comp.Find(".vek-table-loading-progress");
        loadingBar.Should().NotBeNull();
        loadingBar.GetAttribute("aria-label").Should().Be("Loading…");

        // Rows in tbody should still be displayed
        var rows = comp.FindAll("tbody tr");
        rows.Count.Should().Be(2);

        // No spinner overlay or skeleton rows
        comp.FindAll(".vek-datagrid-loading-overlay").Should().BeEmpty();
        comp.FindAll(".vek-datagrid-skeleton-row").Should().BeEmpty();
    }

    /// <summary>
    /// Shows the circular progress indicator inside an accessible blocking overlay.
    /// </summary>
    [Test]
    public void LoadingMode_SpinnerOverlay_RendersOverlayAndCircularSpinner()
    {
        var items = new List<TestItem>
        {
            new() { Id = 1, Name = "Item 1", Price = 10.5m },
            new() { Id = 2, Name = "Item 2", Price = 20.0m }
        };

        var comp = Context.Render<VekDataGrid<TestItem>>(parameters => parameters
            .Add(p => p.Items, items)
            .Add(p => p.Loading, true)
            .Add(p => p.LoadingMode, DataGridLoadingMode.SpinnerOverlay)
            .Add(p => p.Columns, builder =>
            {
                builder.OpenComponent<PropertyColumn<TestItem, int>>(0);
                builder.AddAttribute(1, nameof(PropertyColumn<TestItem, int>.Property), (System.Linq.Expressions.Expression<System.Func<TestItem, int>>)(x => x.Id));
                builder.CloseComponent();
            }));

        // Should render .vek-datagrid-loading-overlay
        var overlay = comp.Find(".vek-datagrid-loading-overlay");
        overlay.Should().NotBeNull();
        overlay.GetAttribute("role").Should().Be("status");
        overlay.GetAttribute("aria-label").Should().Be("Loading…");

        // Should contain circular progress spinner
        var spinner = comp.FindComponent<VekProgressCircular>();
        spinner.Should().NotBeNull();
        spinner.Instance.Indeterminate.Should().BeTrue();

        // Linear progress bar should NOT be rendered in thead
        comp.FindAll(".vek-table-loading-progress").Should().BeEmpty();
        comp.FindAll(".vek-datagrid-skeleton-row").Should().BeEmpty();
    }

    /// <summary>
    /// Renders the configured skeleton rows with one cell for each active column.
    /// </summary>
    [Test]
    public void LoadingMode_SkeletonRows_RendersConfiguredRowCountAndColumns()
    {
        var items = new List<TestItem>
        {
            new() { Id = 1, Name = "Item 1", Price = 10.5m },
            new() { Id = 2, Name = "Item 2", Price = 20.0m }
        };

        var comp = Context.Render<VekDataGrid<TestItem>>(parameters => parameters
            .Add(p => p.Items, items)
            .Add(p => p.Loading, true)
            .Add(p => p.LoadingMode, DataGridLoadingMode.SkeletonRows)
            .Add(p => p.SkeletonRowCount, 4)
            .Add(p => p.SkeletonAnimation, Animation.Shimmer)
            .Add(p => p.Columns, builder =>
            {
                builder.OpenComponent<PropertyColumn<TestItem, int>>(0);
                builder.AddAttribute(1, nameof(PropertyColumn<TestItem, int>.Property), (System.Linq.Expressions.Expression<System.Func<TestItem, int>>)(x => x.Id));
                builder.CloseComponent();

                builder.OpenComponent<PropertyColumn<TestItem, string>>(2);
                builder.AddAttribute(3, nameof(PropertyColumn<TestItem, string>.Property), (System.Linq.Expressions.Expression<System.Func<TestItem, string>>)(x => x.Name));
                builder.CloseComponent();

                builder.OpenComponent<PropertyColumn<TestItem, decimal>>(4);
                builder.AddAttribute(5, nameof(PropertyColumn<TestItem, decimal>.Property), (System.Linq.Expressions.Expression<System.Func<TestItem, decimal>>)(x => x.Price));
                builder.CloseComponent();
            }));

        // Linear progress bar and spinner overlay should NOT be present
        comp.FindAll(".vek-table-loading-progress").Should().BeEmpty();
        comp.FindAll(".vek-datagrid-loading-overlay").Should().BeEmpty();

        // Skeleton rows should replace standard item rows in tbody
        var skeletonRows = comp.FindAll("tbody tr.vek-datagrid-skeleton-row");
        skeletonRows.Count.Should().Be(4);

        // Each skeleton row should render a td and VekSkeleton matching the 3 columns
        foreach (var row in skeletonRows)
        {
            row.GetAttribute("aria-hidden").Should().Be("true");
            var cells = row.QuerySelectorAll("td");
            cells.Length.Should().Be(3);
            var skeletons = row.QuerySelectorAll(".vek-skeleton");
            skeletons.Length.Should().Be(3);
        }
    }

    /// <summary>
    /// Leaves the body empty when skeleton mode is configured with no rows.
    /// </summary>
    [Test]
    public void LoadingMode_SkeletonRows_NonPositiveRowCountRendersNoPlaceholders()
    {
        var comp = Context.Render<VekDataGrid<TestItem>>(parameters => parameters
            .Add(p => p.Items, new[] { new TestItem { Id = 1, Name = "Item 1", Price = 10.5m } })
            .Add(p => p.Loading, true)
            .Add(p => p.LoadingMode, DataGridLoadingMode.SkeletonRows)
            .Add(p => p.SkeletonRowCount, 0)
            .Add(p => p.Columns, builder =>
            {
                builder.OpenComponent<PropertyColumn<TestItem, int>>(0);
                builder.AddAttribute(1, nameof(PropertyColumn<TestItem, int>.Property), (System.Linq.Expressions.Expression<System.Func<TestItem, int>>)(x => x.Id));
                builder.CloseComponent();
            }));

        comp.FindAll("tbody tr.vek-datagrid-skeleton-row").Should().BeEmpty();
        comp.Find("table.vek-table-root").GetAttribute("aria-busy").Should().Be("true");
    }

    /// <summary>
    /// Prevents row callbacks while loading and restores them when loading finishes.
    /// </summary>
    [Test]
    public async Task Loading_DisablesRowInteraction()
    {
        var clicked = false;
        var items = new List<TestItem>
        {
            new() { Id = 1, Name = "Item 1", Price = 10.5m }
        };

        var comp = Context.Render<VekDataGrid<TestItem>>(parameters => parameters
            .Add(p => p.Items, items)
            .Add(p => p.Loading, true)
            .Add(p => p.RowClick, EventCallback.Factory.Create<DataGridRowClickEventArgs<TestItem>>(this, _ => clicked = true))
            .Add(p => p.Columns, builder =>
            {
                builder.OpenComponent<PropertyColumn<TestItem, int>>(0);
                builder.AddAttribute(1, nameof(PropertyColumn<TestItem, int>.Property), (System.Linq.Expressions.Expression<System.Func<TestItem, int>>)(x => x.Id));
                builder.CloseComponent();
            }));

        // Calling OnRowClickedAsync while Loading is true must not invoke RowClick
        await comp.Instance.OnRowClickedAsync(new MouseEventArgs(), items[0], 0);
        clicked.Should().BeFalse();

        // Once loading is false, row click should fire
        await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Loading, false));
        await comp.Instance.OnRowClickedAsync(new MouseEventArgs(), items[0], 0);
        clicked.Should().BeTrue();
    }
}
