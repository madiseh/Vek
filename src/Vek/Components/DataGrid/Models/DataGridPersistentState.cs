// Copyright (c) Vek 2021
// Vek licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Vek;

/// <summary>
/// Serializable model representing the persistent layout state of a <see cref="VekDataGrid{T}"/>.
/// </summary>
public class DataGridPersistentState
{
    /// <summary>
    /// The schema version of the layout state representation.
    /// </summary>
    [JsonPropertyName("version")]
    public int Version { get; set; } = 1;

    /// <summary>
    /// The zero-based current page index.
    /// </summary>
    [JsonPropertyName("currentPage")]
    public int CurrentPage { get; set; }

    /// <summary>
    /// The number of rows displayed per page.
    /// </summary>
    [JsonPropertyName("pageSize")]
    public int PageSize { get; set; } = 10;

    /// <summary>
    /// The persisted states of individual columns in the grid.
    /// </summary>
    [JsonPropertyName("columns")]
    public List<DataGridColumnPersistentState> Columns { get; set; } = [];

    /// <summary>
    /// The persisted sort definitions applied to the grid.
    /// </summary>
    [JsonPropertyName("sorts")]
    public List<DataGridSortPersistentState> Sorts { get; set; } = [];

    /// <summary>
    /// The persisted simple filter definitions applied to the grid.
    /// </summary>
    [JsonPropertyName("filters")]
    public List<DataGridFilterPersistentState> Filters { get; set; } = [];
}

/// <summary>
/// Serializable model representing the persistent layout state of a specific column in <see cref="VekDataGrid{T}"/>.
/// </summary>
public class DataGridColumnPersistentState
{
    /// <summary>
    /// The property name or unique identifier matching the column.
    /// </summary>
    [JsonPropertyName("identifier")]
    public string? Identifier { get; set; }

    /// <summary>
    /// The title of the column.
    /// </summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    /// <summary>
    /// The explicit width of the column, e.g. "150px" or "20%".
    /// </summary>
    [JsonPropertyName("width")]
    public string? Width { get; set; }

    /// <summary>
    /// Indicates whether the column is currently hidden.
    /// </summary>
    [JsonPropertyName("hidden")]
    public bool Hidden { get; set; }

    /// <summary>
    /// The display order index of the column among rendered columns.
    /// </summary>
    [JsonPropertyName("orderIndex")]
    public int OrderIndex { get; set; }

    /// <summary>
    /// The fixed pinning style of the column (None, Left, Right).
    /// </summary>
    [JsonPropertyName("fixedStyle")]
    public DataGridFixedStyle FixedStyle { get; set; } = DataGridFixedStyle.None;
}

/// <summary>
/// Serializable model representing the persistent sort state of a column.
/// </summary>
public class DataGridSortPersistentState
{
    /// <summary>
    /// The property name of the column being sorted.
    /// </summary>
    [JsonPropertyName("propertyName")]
    public string PropertyName { get; set; } = string.Empty;

    /// <summary>
    /// The sort direction applied to the column.
    /// </summary>
    [JsonPropertyName("direction")]
    public SortDirection Direction { get; set; } = SortDirection.None;

    /// <summary>
    /// The priority index of the sort when multi-sort is active.
    /// </summary>
    [JsonPropertyName("index")]
    public int Index { get; set; }
}

/// <summary>
/// Serializable model representing a persistent filter definition.
/// </summary>
public class DataGridFilterPersistentState
{
    /// <summary>
    /// The property name or identifier of the column to which this filter applies.
    /// </summary>
    [JsonPropertyName("propertyName")]
    public string? PropertyName { get; set; }

    /// <summary>
    /// The title of the filter.
    /// </summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    /// <summary>
    /// The filter operator name, such as "contains", "equals", etc.
    /// </summary>
    [JsonPropertyName("operator")]
    public string? Operator { get; set; }

    /// <summary>
    /// The serialized filter value.
    /// </summary>
    [JsonPropertyName("value")]
    public string? Value { get; set; }
}
