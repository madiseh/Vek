using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using NUnit.Framework;
using Vek.UnitTests;

namespace Vek.UnitTests.Components.DataGrid;

#nullable enable

[TestFixture]
public class DataGridEditContextTests : BunitTest
{
    private sealed class Contact
    {
        [Required(ErrorMessage = "Name is required.")]
        public string Name { get; set; } = string.Empty;
    }

    private static RenderFragment Columns => builder =>
    {
        builder.OpenComponent<PropertyColumn<Contact, string>>(0);
        builder.AddAttribute(1, nameof(PropertyColumn<Contact, string>.Property), (Expression<Func<Contact, string>>)(contact => contact.Name));
        builder.CloseComponent();
    };

    private IRenderedComponent<VekDataGrid<Contact>> RenderGrid(Contact contact)
    {
        return Context.Render<VekDataGrid<Contact>>(parameters => parameters
            .Add(grid => grid.Items, new[] { contact })
            .Add(grid => grid.ReadOnly, false)
            .Add(grid => grid.EditMode, DataGridEditMode.Inline)
            .Add(grid => grid.EditTrigger, DataGridEditTrigger.Manual)
            .Add(grid => grid.Columns, Columns));
    }

    /// <summary>DataAnnotations errors keep an inline row open and appear in its validation summary.</summary>
    [Test]
    public async Task CommitInlineEdit_InvalidDataAnnotations_ShowsSummaryAndKeepsRowOpen()
    {
        var contact = new Contact { Name = "Ada" };
        var grid = RenderGrid(contact);

        await grid.InvokeAsync(() => grid.Instance.SetEditingItemAsync(contact));
        await grid.SetParametersAndRenderAsync(parameters => parameters.Add(dataGrid => dataGrid.EditMode, DataGridEditMode.Inline));
        await grid.Find("tbody tr input").InputAsync(string.Empty);
        await grid.InvokeAsync(grid.Instance.CommitInlineEditAsync);

        contact.Name.Should().Be("Ada");
        grid.Find(".vek-data-grid-validation-row").TextContent.Should().Contain("Name is required.");
        grid.FindAll(".vek-data-grid-validation-row").Should().ContainSingle();
    }

    /// <summary>A valid inline row passes DataAnnotations validation and commits its edited copy.</summary>
    [Test]
    public async Task CommitInlineEdit_ValidDataAnnotations_SavesChanges()
    {
        var contact = new Contact { Name = "Ada" };
        var grid = RenderGrid(contact);

        await grid.InvokeAsync(() => grid.Instance.SetEditingItemAsync(contact));
        await grid.SetParametersAndRenderAsync(parameters => parameters.Add(dataGrid => dataGrid.EditMode, DataGridEditMode.Inline));
        await grid.Find("tbody tr input").InputAsync("Augusta");
        await grid.InvokeAsync(grid.Instance.CommitInlineEditAsync);

        contact.Name.Should().Be("Augusta");
        grid.FindAll(".vek-data-grid-validation-summary").Should().BeEmpty();
    }
}
