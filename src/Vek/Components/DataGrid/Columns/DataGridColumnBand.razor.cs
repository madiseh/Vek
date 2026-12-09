// Copyright (c) Vek 2021
// Vek licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.AspNetCore.Components;
using Vek.Utilities;

namespace Vek;

/// <summary>
/// Groups adjacent data grid columns beneath a shared header.
/// </summary>
/// <typeparam name="T">The kind of item displayed by the data grid.</typeparam>
public partial class DataGridColumnBand<T> : VekComponentBase
{
    /// <summary>
    /// The parent band when this band is nested.
    /// </summary>
    [CascadingParameter]
    public DataGridColumnBand<T>? ParentBand { get; set; }

    /// <summary>
    /// The text displayed in the merged header cell.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.DataGrid.Appearance)]
    public string? Title { get; set; }

    /// <summary>
    /// The template displayed in the merged header cell.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.DataGrid.Appearance)]
    public RenderFragment? HeaderTemplate { get; set; }

    /// <summary>
    /// The CSS class applied to the merged header cell.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.DataGrid.Appearance)]
    public string? HeaderClass { get; set; }

    /// <summary>
    /// The CSS style applied to the merged header cell.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.DataGrid.Appearance)]
    public string? HeaderStyle { get; set; }

    /// <summary>
    /// The columns or nested bands grouped by this header.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.DataGrid.Appearance)]
    public RenderFragment? ChildContent { get; set; }
}
