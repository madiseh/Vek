// Copyright (c) Vek 2021
// Vek licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;

namespace Vek.Components.DataGrid.Export
{
    internal static class DataGridXlsxExporter
    {
        private const string SpreadsheetNamespace = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private const string RelationshipNamespace = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        private const string PackageRelationshipNamespace = "http://schemas.openxmlformats.org/package/2006/relationships";
        private const string ContentTypesNamespace = "http://schemas.openxmlformats.org/package/2006/content-types";

        public static async Task WriteAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>(
            Stream stream,
            IReadOnlyList<Column<T>> columns,
            IEnumerable<T> items,
            DataGridExportOptions options)
        {
            var itemList = items as IReadOnlyList<T> ?? items.ToArray();
            using var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true);
            await WriteEntryAsync(archive, "[Content_Types].xml", writer => WriteContentTypesAsync(writer, options));
            await WriteEntryAsync(archive, "_rels/.rels", WritePackageRelationshipsAsync);
            await WriteEntryAsync(archive, "xl/workbook.xml", WriteWorkbookAsync);
            await WriteEntryAsync(archive, "xl/_rels/workbook.xml.rels", writer => WriteWorkbookRelationshipsAsync(writer, options));

            if (options.ApplyStyles)
            {
                await WriteEntryAsync(archive, "xl/styles.xml", writer => DataGridXlsxFormulaWriter.WriteStylesAsync(writer, options));
            }

            await WriteWorksheetAsync(archive, columns, itemList, options);
        }

        private static async Task WriteWorksheetAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>(
            ZipArchive archive,
            IReadOnlyList<Column<T>> columns,
            IReadOnlyList<T> items,
            DataGridExportOptions options)
        {
            var entry = archive.CreateEntry("xl/worksheets/sheet1.xml", CompressionLevel.Fastest);
            using var stream = entry.Open();
            using var writer = CreateXmlWriter(stream);

            await writer.WriteStartDocumentAsync();
            await writer.WriteStartElementAsync(null, "worksheet", SpreadsheetNamespace);
            await writer.WriteStartElementAsync(null, "sheetData", SpreadsheetNamespace);

            var rowIndex = 1;
            int? headerRowIndex = null;
            if (options.IncludeHeaders)
            {
                headerRowIndex = rowIndex;
                await WriteHeaderRowAsync(writer, rowIndex++, columns, options);
            }

            var startDataRow = rowIndex;
            foreach (var item in items)
            {
                await WriteDataRowAsync(writer, rowIndex++, columns, item, options);
            }
            var endDataRow = rowIndex - 1;

            if (options.IncludeFooters && columns.Any(c => c.AggregateDefinition is not null))
            {
                await WriteFooterRowAsync(writer, rowIndex, columns, items, startDataRow, endDataRow, options);
            }

            await writer.WriteEndElementAsync();
            await writer.WriteEndElementAsync();
            await writer.WriteEndDocumentAsync();
            await writer.FlushAsync();
        }

        private static async Task WriteHeaderRowAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>(
            XmlWriter writer,
            int rowIndex,
            IReadOnlyList<Column<T>> columns,
            DataGridExportOptions options)
        {
            await writer.WriteStartElementAsync(null, "row", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "r", null, rowIndex.ToString(CultureInfo.InvariantCulture));

            var columnIndex = 0;
            foreach (var column in columns)
            {
                var value = DataGridExportFormatter.GetHeader(column);
                var cellRef = $"{GetColumnName(++columnIndex)}{rowIndex}";

                await writer.WriteStartElementAsync(null, "c", SpreadsheetNamespace);
                await writer.WriteAttributeStringAsync(null, "r", null, cellRef);
                if (options.ApplyStyles)
                {
                    await writer.WriteAttributeStringAsync(null, "s", null, DataGridXlsxFormulaWriter.StyleIndexHeader.ToString(CultureInfo.InvariantCulture));
                }
                await writer.WriteAttributeStringAsync(null, "t", null, "inlineStr");

                await writer.WriteStartElementAsync(null, "is", SpreadsheetNamespace);
                await writer.WriteStartElementAsync(null, "t", SpreadsheetNamespace);
                if (value.Length > 0 && (char.IsWhiteSpace(value[0]) || char.IsWhiteSpace(value[^1])))
                {
                    await writer.WriteAttributeStringAsync("xml", "space", "http://www.w3.org/XML/1998/namespace", "preserve");
                }
                await writer.WriteStringAsync(value);
                await writer.WriteEndElementAsync();
                await writer.WriteEndElementAsync();
                await writer.WriteEndElementAsync(); // </c>
            }

            await writer.WriteEndElementAsync(); // </row>
        }

        private static async Task WriteDataRowAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>(
            XmlWriter writer,
            int rowIndex,
            IReadOnlyList<Column<T>> columns,
            T item,
            DataGridExportOptions options)
        {
            await writer.WriteStartElementAsync(null, "row", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "r", null, rowIndex.ToString(CultureInfo.InvariantCulture));

            var columnIndex = 0;
            foreach (var column in columns)
            {
                var cellRef = $"{GetColumnName(++columnIndex)}{rowIndex}";
                var rawValue = column.GetCellContent(item);
                var formattedValue = DataGridExportFormatter.Format(column, item, options);
                var styleIndex = DataGridXlsxFormulaWriter.GetDataStyleIndex(column, rawValue, options.ApplyStyles);

                await writer.WriteStartElementAsync(null, "c", SpreadsheetNamespace);
                await writer.WriteAttributeStringAsync(null, "r", null, cellRef);
                if (styleIndex > 0)
                {
                    await writer.WriteAttributeStringAsync(null, "s", null, styleIndex.ToString(CultureInfo.InvariantCulture));
                }

                // If styled numeric without custom text formatting, write as numeric cell so formulas can calculate over it
                var key = column.PropertyName ?? column.Identifier;
                var hasCustomFormatter = key is not null && options.CustomFormatters?.ContainsKey(key) == true;
                if (options.ApplyStyles && !hasCustomFormatter && IsNumeric(rawValue, out var numericString))
                {
                    await writer.WriteStartElementAsync(null, "v", SpreadsheetNamespace);
                    await writer.WriteStringAsync(numericString);
                    await writer.WriteEndElementAsync();
                }
                else
                {
                    await writer.WriteAttributeStringAsync(null, "t", null, "inlineStr");
                    await writer.WriteStartElementAsync(null, "is", SpreadsheetNamespace);
                    await writer.WriteStartElementAsync(null, "t", SpreadsheetNamespace);
                    if (formattedValue.Length > 0 && (char.IsWhiteSpace(formattedValue[0]) || char.IsWhiteSpace(formattedValue[^1])))
                    {
                        await writer.WriteAttributeStringAsync("xml", "space", "http://www.w3.org/XML/1998/namespace", "preserve");
                    }
                    await writer.WriteStringAsync(formattedValue);
                    await writer.WriteEndElementAsync();
                    await writer.WriteEndElementAsync();
                }

                await writer.WriteEndElementAsync(); // </c>
            }

            await writer.WriteEndElementAsync(); // </row>
        }

        private static async Task WriteFooterRowAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>(
            XmlWriter writer,
            int rowIndex,
            IReadOnlyList<Column<T>> columns,
            IReadOnlyList<T> items,
            int startDataRow,
            int endDataRow,
            DataGridExportOptions options)
        {
            await writer.WriteStartElementAsync(null, "row", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "r", null, rowIndex.ToString(CultureInfo.InvariantCulture));

            var columnIndex = 0;
            foreach (var column in columns)
            {
                var colName = GetColumnName(++columnIndex);
                var cellRef = $"{colName}{rowIndex}";
                var styleIndex = DataGridXlsxFormulaWriter.GetFooterStyleIndex(column, options.ApplyStyles);
                var formula = options.ExportFormulas
                    ? DataGridXlsxFormulaWriter.TryGetExcelFormula(column, colName, startDataRow, endDataRow)
                    : null;

                var evaluatedValue = DataGridExportFormatter.GetFooter(column, items);

                await writer.WriteStartElementAsync(null, "c", SpreadsheetNamespace);
                await writer.WriteAttributeStringAsync(null, "r", null, cellRef);
                if (styleIndex > 0)
                {
                    await writer.WriteAttributeStringAsync(null, "s", null, styleIndex.ToString(CultureInfo.InvariantCulture));
                }

                if (!string.IsNullOrEmpty(formula))
                {
                    // Emit OpenXML formula element <f>
                    await writer.WriteStartElementAsync(null, "f", SpreadsheetNamespace);
                    await writer.WriteStringAsync(formula);
                    await writer.WriteEndElementAsync();

                    // Optional cached value <v>
                    if (!string.IsNullOrEmpty(evaluatedValue))
                    {
                        await writer.WriteStartElementAsync(null, "v", SpreadsheetNamespace);
                        await writer.WriteStringAsync(evaluatedValue);
                        await writer.WriteEndElementAsync();
                    }
                }
                else if (!string.IsNullOrEmpty(evaluatedValue))
                {
                    await writer.WriteAttributeStringAsync(null, "t", null, "inlineStr");
                    await writer.WriteStartElementAsync(null, "is", SpreadsheetNamespace);
                    await writer.WriteStartElementAsync(null, "t", SpreadsheetNamespace);
                    if (evaluatedValue.Length > 0 && (char.IsWhiteSpace(evaluatedValue[0]) || char.IsWhiteSpace(evaluatedValue[^1])))
                    {
                        await writer.WriteAttributeStringAsync("xml", "space", "http://www.w3.org/XML/1998/namespace", "preserve");
                    }
                    await writer.WriteStringAsync(evaluatedValue);
                    await writer.WriteEndElementAsync();
                    await writer.WriteEndElementAsync();
                }

                await writer.WriteEndElementAsync(); // </c>
            }

            await writer.WriteEndElementAsync(); // </row>
        }

        private static bool IsNumeric(object? value, [NotNullWhen(true)] out string? numericString)
        {
            switch (value)
            {
                case decimal d:
                    numericString = d.ToString(CultureInfo.InvariantCulture);
                    return true;
                case double d:
                    numericString = d.ToString(CultureInfo.InvariantCulture);
                    return true;
                case float f:
                    numericString = f.ToString(CultureInfo.InvariantCulture);
                    return true;
                case int i:
                    numericString = i.ToString(CultureInfo.InvariantCulture);
                    return true;
                case long l:
                    numericString = l.ToString(CultureInfo.InvariantCulture);
                    return true;
                case short s:
                    numericString = s.ToString(CultureInfo.InvariantCulture);
                    return true;
                case byte b:
                    numericString = b.ToString(CultureInfo.InvariantCulture);
                    return true;
                default:
                    numericString = null;
                    return false;
            }
        }

        private static string GetColumnName(int columnIndex)
        {
            var result = new StringBuilder();
            while (columnIndex > 0)
            {
                columnIndex--;
                result.Insert(0, (char)('A' + (columnIndex % 26)));
                columnIndex /= 26;
            }
            return result.ToString();
        }

        private static Task WriteContentTypesAsync(XmlWriter writer, DataGridExportOptions options)
        {
            return WriteXmlAsync(writer, async () =>
            {
                await writer.WriteStartElementAsync(null, "Types", ContentTypesNamespace);
                await WriteEmptyElementAsync(writer, "Default", "Extension", "rels", "ContentType", "application/vnd.openxmlformats-package.relationships+xml");
                await WriteEmptyElementAsync(writer, "Default", "Extension", "xml", "ContentType", "application/xml");
                await WriteEmptyElementAsync(writer, "Override", "PartName", "/xl/workbook.xml", "ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml");
                await WriteEmptyElementAsync(writer, "Override", "PartName", "/xl/worksheets/sheet1.xml", "ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml");

                if (options.ApplyStyles)
                {
                    await WriteEmptyElementAsync(writer, "Override", "PartName", "/xl/styles.xml", "ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml");
                }

                await writer.WriteEndElementAsync();
            });
        }

        private static Task WritePackageRelationshipsAsync(XmlWriter writer)
        {
            return WriteXmlAsync(writer, async () =>
            {
                await writer.WriteStartElementAsync(null, "Relationships", PackageRelationshipNamespace);
                await writer.WriteStartElementAsync(null, "Relationship", PackageRelationshipNamespace);
                await writer.WriteAttributeStringAsync(null, "Id", null, "rId1");
                await writer.WriteAttributeStringAsync(null, "Type", null, "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument");
                await writer.WriteAttributeStringAsync(null, "Target", null, "xl/workbook.xml");
                await writer.WriteEndElementAsync();
                await writer.WriteEndElementAsync();
            });
        }

        private static Task WriteWorkbookAsync(XmlWriter writer)
        {
            return WriteXmlAsync(writer, async () =>
            {
                await writer.WriteStartElementAsync(null, "workbook", SpreadsheetNamespace);
                await writer.WriteAttributeStringAsync("xmlns", "r", null, RelationshipNamespace);
                await writer.WriteStartElementAsync(null, "sheets", SpreadsheetNamespace);
                await writer.WriteStartElementAsync(null, "sheet", SpreadsheetNamespace);
                await writer.WriteAttributeStringAsync(null, "name", null, "Data");
                await writer.WriteAttributeStringAsync(null, "sheetId", null, "1");
                await writer.WriteAttributeStringAsync("r", "id", RelationshipNamespace, "rId1");
                await writer.WriteEndElementAsync();
                await writer.WriteEndElementAsync();
                await writer.WriteEndElementAsync();
            });
        }

        private static Task WriteWorkbookRelationshipsAsync(XmlWriter writer, DataGridExportOptions options)
        {
            return WriteXmlAsync(writer, async () =>
            {
                await writer.WriteStartElementAsync(null, "Relationships", PackageRelationshipNamespace);

                await writer.WriteStartElementAsync(null, "Relationship", PackageRelationshipNamespace);
                await writer.WriteAttributeStringAsync(null, "Id", null, "rId1");
                await writer.WriteAttributeStringAsync(null, "Type", null, "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet");
                await writer.WriteAttributeStringAsync(null, "Target", null, "worksheets/sheet1.xml");
                await writer.WriteEndElementAsync();

                if (options.ApplyStyles)
                {
                    await writer.WriteStartElementAsync(null, "Relationship", PackageRelationshipNamespace);
                    await writer.WriteAttributeStringAsync(null, "Id", null, "rId2");
                    await writer.WriteAttributeStringAsync(null, "Type", null, "http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles");
                    await writer.WriteAttributeStringAsync(null, "Target", null, "styles.xml");
                    await writer.WriteEndElementAsync();
                }

                await writer.WriteEndElementAsync();
            });
        }

        private static async Task WriteEntryAsync(ZipArchive archive, string name, Func<XmlWriter, Task> write)
        {
            var entry = archive.CreateEntry(name, CompressionLevel.Fastest);
            using var stream = entry.Open();
            using var writer = CreateXmlWriter(stream);
            await writer.WriteStartDocumentAsync();
            await write(writer);
            await writer.WriteEndDocumentAsync();
            await writer.FlushAsync();
        }

        private static async Task WriteXmlAsync(XmlWriter writer, Func<Task> write)
        {
            await write();
        }

        private static async Task WriteEmptyElementAsync(XmlWriter writer, string name, string firstAttribute, string firstValue, string secondAttribute, string secondValue)
        {
            await writer.WriteStartElementAsync(null, name, ContentTypesNamespace);
            await writer.WriteAttributeStringAsync(null, firstAttribute, null, firstValue);
            await writer.WriteAttributeStringAsync(null, secondAttribute, null, secondValue);
            await writer.WriteEndElementAsync();
        }

        private static XmlWriter CreateXmlWriter(Stream stream)
        {
            return XmlWriter.Create(stream, new XmlWriterSettings
            {
                Async = true,
                CloseOutput = false,
                Encoding = new UTF8Encoding(false),
                Indent = false
            });
        }
    }
}
