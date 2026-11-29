// Copyright (c) Vek 2021
// Vek licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Rendering;
using NUnit.Framework;
using Vek.UnitTests.Shared;

namespace Vek.UnitTests.Components.DataGrid;

#nullable enable

[TestFixture]
public class DataGridStatePersistenceTests : BunitTest
{
    public record Person(int Id, string Name, string Department, int Age);

    private static readonly Person[] SampleData =
    [
        new(1, "Alice", "Engineering", 30),
        new(2, "Bob", "Marketing", 25),
        new(3, "Charlie", "Finance", 35),
        new(4, "Dave", "Engineering", 40),
        new(5, "Eve", "Marketing", 28),
    ];

    private static void RenderColumn<TProperty>(
        RenderTreeBuilder builder,
        int sequence,
        Expression<Func<Person, TProperty>> property,
        string title,
        string? width = null,
        bool hidden = false,
        DataGridFixedStyle fixedStyle = DataGridFixedStyle.None)
    {
        builder.OpenComponent<PropertyColumn<Person, TProperty>>(sequence);
        builder.AddAttribute(1, nameof(PropertyColumn<Person, TProperty>.Property), property);
        builder.AddAttribute(2, nameof(PropertyColumn<Person, TProperty>.Title), title);
        if (width is not null)
        {
            builder.AddAttribute(3, nameof(PropertyColumn<Person, TProperty>.Width), width);
        }
        if (hidden)
        {
            builder.AddAttribute(4, nameof(PropertyColumn<Person, TProperty>.Hidden), true);
        }
        if (fixedStyle != DataGridFixedStyle.None)
        {
            builder.AddAttribute(5, nameof(PropertyColumn<Person, TProperty>.FixedStyle), fixedStyle);
        }
        builder.CloseComponent();
    }

    [Test]
    public async Task SaveLayoutStateAsync_CapturesCurrentState()
    {
        var comp = Context.Render<VekDataGrid<Person>>(parameters => parameters
            .Add(p => p.Items, SampleData)
            .Add(p => p.RowsPerPage, 2)
            .Add(p => p.CurrentPage, 1)
            .Add(p => p.Columns, builder =>
            {
                RenderColumn(builder, 0, x => x.Id, "ID", width: "100px");
                RenderColumn(builder, 1, x => x.Name, "Name", width: "150px", fixedStyle: DataGridFixedStyle.Left);
                RenderColumn(builder, 2, x => x.Department, "Dept", hidden: true);
                RenderColumn(builder, 3, x => x.Age, "Age");
            }));

        var grid = comp.Instance;
        await comp.InvokeAsync(() => grid.SetSortAsync(nameof(Person.Name), SortDirection.Ascending, x => x.Name));

        var state = await comp.InvokeAsync(() => grid.SaveLayoutStateAsync());

        state.Should().NotBeNull();
        state.PageSize.Should().Be(2);
        state.CurrentPage.Should().Be(1);
        state.Columns.Should().HaveCount(4);

        var nameCol = state.Columns.First(c => c.Identifier == nameof(Person.Name));
        nameCol.Width.Should().Be("150px");
        nameCol.FixedStyle.Should().Be(DataGridFixedStyle.Left);
        nameCol.Hidden.Should().BeFalse();

        var deptCol = state.Columns.First(c => c.Identifier == nameof(Person.Department));
        deptCol.Hidden.Should().BeTrue();

        state.Sorts.Should().ContainSingle();
        state.Sorts[0].PropertyName.Should().Be(nameof(Person.Name));
        state.Sorts[0].Direction.Should().Be(SortDirection.Ascending);
    }

    [Test]
    public async Task SaveAndLoadLayoutState_RoundtripsSuccessfully()
    {
        var comp = Context.Render<VekDataGrid<Person>>(parameters => parameters
            .Add(p => p.Items, SampleData)
            .Add(p => p.RowsPerPage, 5)
            .Add(p => p.Columns, builder =>
            {
                RenderColumn(builder, 0, x => x.Id, "ID", width: "80px");
                RenderColumn(builder, 1, x => x.Name, "Name", width: "120px");
                RenderColumn(builder, 2, x => x.Department, "Dept");
                RenderColumn(builder, 3, x => x.Age, "Age");
            }));

        var grid = comp.Instance;

        // Mutate grid state
        await comp.InvokeAsync(async () =>
        {
            await grid.SetSortAsync(nameof(Person.Age), SortDirection.Descending, x => x.Age);
            await grid.RenderedColumns[1].SetWidthAsync("200px");
            await grid.RenderedColumns[2].HiddenState.SetValueAsync(true);
            await grid.RenderedColumns[0].SetFixedStyleAsync(DataGridFixedStyle.Left);
            await grid.SetRowsPerPageAsync(2, resetPage: false);
            await grid.SetCurrentPageAsync(1);
        });

        // Serialize
        var json = await comp.InvokeAsync(() => grid.SaveLayoutStateJsonAsync());
        json.Should().NotBeNullOrWhiteSpace();

        // Render second fresh grid
        var comp2 = Context.Render<VekDataGrid<Person>>(parameters => parameters
            .Add(p => p.Items, SampleData)
            .Add(p => p.RowsPerPage, 10)
            .Add(p => p.Columns, builder =>
            {
                RenderColumn(builder, 0, x => x.Id, "ID");
                RenderColumn(builder, 1, x => x.Name, "Name");
                RenderColumn(builder, 2, x => x.Department, "Dept");
                RenderColumn(builder, 3, x => x.Age, "Age");
            }));

        var grid2 = comp2.Instance;

        // Load persisted state into second grid
        await comp2.InvokeAsync(() => grid2.LoadLayoutStateAsync(json));

        grid2.RowsPerPage.Should().Be(2);
        grid2.CurrentPage.Should().Be(1);
        grid2.SortDefinitions.Should().ContainKey(nameof(Person.Age));
        grid2.SortDefinitions[nameof(Person.Age)].Descending.Should().BeTrue();

        var idCol = grid2.RenderedColumns.First(c => c.PropertyName == nameof(Person.Id));
        idCol.EffectiveFixedStyle.Should().Be(DataGridFixedStyle.Left);

        var nameCol = grid2.RenderedColumns.First(c => c.PropertyName == nameof(Person.Name));
        nameCol.WidthState.Value.Should().Be("200px");

        var deptCol = grid2.RenderedColumns.First(c => c.PropertyName == nameof(Person.Department));
        deptCol.HiddenState.Value.Should().BeTrue();
    }

    [Test]
    public async Task LoadLayoutState_GracefullyHandlesAddedOrRemovedColumns()
    {
        // Saved state has columns [Id, Name, FormerColumn]
        var savedState = new DataGridPersistentState
        {
            Version = 1,
            CurrentPage = 0,
            PageSize = 10,
            Columns =
            [
                new() { Identifier = "Name", OrderIndex = 0, Hidden = false, Width = "180px" },
                new() { Identifier = "FormerColumn", OrderIndex = 1, Hidden = false, Width = "100px" },
                new() { Identifier = "Id", OrderIndex = 2, Hidden = true, Width = "80px" }
            ]
        };

        var json = DataGridStateSerializer.Serialize(savedState);

        // Current grid has [Id, Name, Department, Age] (FormerColumn removed, Department and Age newly added)
        var comp = Context.Render<VekDataGrid<Person>>(parameters => parameters
            .Add(p => p.Items, SampleData)
            .Add(p => p.Columns, builder =>
            {
                RenderColumn(builder, 0, x => x.Id, "ID");
                RenderColumn(builder, 1, x => x.Name, "Name");
                RenderColumn(builder, 2, x => x.Department, "Dept");
                RenderColumn(builder, 3, x => x.Age, "Age");
            }));

        var grid = comp.Instance;
        await comp.InvokeAsync(() => grid.LoadLayoutStateAsync(json));

        // Name is first, Id is ordered, Department & Age are appended
        grid.RenderedColumns[0].PropertyName.Should().Be(nameof(Person.Name));
        grid.RenderedColumns[0].WidthState.Value.Should().Be("180px");

        var idCol = grid.RenderedColumns.First(c => c.PropertyName == nameof(Person.Id));
        idCol.HiddenState.Value.Should().BeTrue();

        // Department and Age still exist and are not dropped
        grid.RenderedColumns.Should().Contain(c => c.PropertyName == nameof(Person.Department));
        grid.RenderedColumns.Should().Contain(c => c.PropertyName == nameof(Person.Age));
    }

    [Test]
    public async Task LoadLayoutState_InvalidJson_DoesNotThrow()
    {
        var comp = Context.Render<VekDataGrid<Person>>(parameters => parameters
            .Add(p => p.Items, SampleData)
            .Add(p => p.Columns, builder =>
            {
                RenderColumn(builder, 0, x => x.Id, "ID");
            }));

        var grid = comp.Instance;
        var act = () => comp.InvokeAsync(() => grid.LoadLayoutStateAsync("invalid-json{}[}"));
        await act.Should().NotThrowAsync();
    }
}
