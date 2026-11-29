// Copyright (c) Vek 2021
// Vek licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Vek.Components.DataGrid.Export
{
    /// <summary>
    /// Configures which data, formulas, styles, and columns a data grid export contains.
    /// </summary>
    public sealed class DataGridExportOptions
    {
        /// <summary>
        /// Includes a header row in the exported data.
        /// </summary>
        public bool IncludeHeaders { get; init; } = true;

        /// <summary>
        /// Exports the grid's filtered and sorted items instead of its unfiltered item source.
        /// </summary>
        public bool OnlyFilteredItems { get; init; } = true;

        /// <summary>
        /// Includes columns hidden from the grid in the exported data.
        /// </summary>
        public bool ExportHiddenColumns { get; init; }

        /// <summary>
        /// Sets the delimiter used between CSV values.
        /// </summary>
        public char Delimiter { get; init; } = ',';

        /// <summary>
        /// Formats cell values by column property name.
        /// </summary>
        public IReadOnlyDictionary<string, Func<object?, string?>>? CustomFormatters { get; init; }

        /// <summary>
        /// Includes summary footer rows with calculated values or formulas in exported workbooks.
        /// </summary>
        public bool IncludeFooters { get; init; } = true;

        /// <summary>
        /// Emits native Excel formulas (e.g. <c>=SUM()</c>, <c>=AVERAGE()</c>) in summary footer cells instead of static evaluated strings.
        /// </summary>
        public bool ExportFormulas { get; init; } = true;

        /// <summary>
        /// Applies styled typography, borders, and number formats in exported XLSX workbooks.
        /// </summary>
        public bool ApplyStyles { get; init; }

        /// <summary>
        /// The background fill color of the header row in hexadecimal (e.g. <c>#F0F4F8</c> or <c>#2563EB</c>).
        /// </summary>
        public string? HeaderFillColor { get; init; }

        /// <summary>
        /// The text color of the header row in hexadecimal (e.g. <c>#1E293B</c> or <c>#FFFFFF</c>).
        /// </summary>
        public string? HeaderTextColor { get; init; }
    }

    internal static class DataGridExportFormatter
    {
        public static string Format<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>(Column<T> column, T item, DataGridExportOptions options)
        {
            var value = column.GetCellContent(item);
            var key = column.PropertyName ?? column.Identifier;
            if (key is not null && options.CustomFormatters?.TryGetValue(key, out var formatter) == true)
            {
                return formatter(value) ?? string.Empty;
            }

            if (value is null)
            {
                return string.Empty;
            }

            var culture = column.Culture ?? CultureInfo.CurrentCulture;
            return value is IFormattable formattable
                ? formattable.ToString(column.ContentFormat, culture) ?? string.Empty
                : value.ToString() ?? string.Empty;
        }

        public static string GetHeader<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>(Column<T> column)
        {
            return string.IsNullOrWhiteSpace(column.Title)
                ? column.PropertyName ?? string.Empty
                : column.Title;
        }

        public static string GetFooter<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>(Column<T> column, IEnumerable<T> items)
        {
            if (column.AggregateDefinition is not null)
            {
                return column.AggregateDefinition.GetValue(column.PropertyExpression, items);
            }

            return string.Empty;
        }
    }
}
