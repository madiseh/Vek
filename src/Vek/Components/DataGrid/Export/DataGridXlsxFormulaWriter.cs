// Copyright (c) Vek 2021
// Vek licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;

namespace Vek.Components.DataGrid.Export
{
    /// <summary>
    /// Helper utilities for emitting OpenXML Excel formulas and cell formatting.
    /// </summary>
    internal static class DataGridXlsxFormulaWriter
    {
        private const string SpreadsheetNamespace = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

        // Standard built-in OpenXML numFmtIds
        // 0: General
        // 1: 0
        // 2: 0.00
        // 3: #,##0
        // 4: #,##0.00
        // 9: 0%
        // 10: 0.00%
        // 14: mm-dd-yy
        // 44: _($* #,##0.00_);_($* (#,##0.00);_($* "-"??_);_(@_) (Accounting)

        public const int StyleIndexDefault = 0;
        public const int StyleIndexHeader = 1;
        public const int StyleIndexFooterGeneral = 2;
        public const int StyleIndexNumber = 3;
        public const int StyleIndexCurrency = 4;
        public const int StyleIndexDate = 5;
        public const int StyleIndexPercent = 6;
        public const int StyleIndexAccounting = 7;
        public const int StyleIndexFooterNumber = 8;
        public const int StyleIndexFooterCurrency = 9;
        public const int StyleIndexFooterPercent = 10;
        public const int StyleIndexFooterAccounting = 11;

        /// <summary>
        /// Writes the xl/styles.xml part containing styles, number formats, fonts, fills, and borders.
        /// </summary>
        public static async Task WriteStylesAsync(XmlWriter writer, DataGridExportOptions options)
        {
            var headerFill = NormalizeHexColor(options.HeaderFillColor) ?? "FFF0F4F8";
            var headerText = NormalizeHexColor(options.HeaderTextColor) ?? "FF1E293B";

            await writer.WriteStartElementAsync(null, "styleSheet", SpreadsheetNamespace);

            // 1. numFmts (custom number formats if needed; 164 is custom accounting / currency)
            await writer.WriteStartElementAsync(null, "numFmts", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "count", null, "2");

            await writer.WriteStartElementAsync(null, "numFmt", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "numFmtId", null, "164");
            await writer.WriteAttributeStringAsync(null, "formatCode", null, "$#,##0.00;($#,##0.00);\"-\"");
            await writer.WriteEndElementAsync();

            await writer.WriteStartElementAsync(null, "numFmt", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "numFmtId", null, "165");
            await writer.WriteAttributeStringAsync(null, "formatCode", null, "yyyy\\-mm\\-dd");
            await writer.WriteEndElementAsync();

            await writer.WriteEndElementAsync(); // </numFmts>

            // 2. fonts
            // font 0: normal
            // font 1: bold header
            // font 2: bold footer
            await writer.WriteStartElementAsync(null, "fonts", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "count", null, "3");

            // Font 0: regular
            await WriteFontAsync(writer, bold: false, colorRgb: null);

            // Font 1: bold header
            await WriteFontAsync(writer, bold: true, colorRgb: headerText);

            // Font 2: bold footer
            await WriteFontAsync(writer, bold: true, colorRgb: null);

            await writer.WriteEndElementAsync(); // </fonts>

            // 3. fills
            // fill 0: none (required)
            // fill 1: gray125 (required)
            // fill 2: header fill
            // fill 3: footer fill (light neutral)
            await writer.WriteStartElementAsync(null, "fills", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "count", null, "4");

            // Fill 0: none
            await writer.WriteStartElementAsync(null, "fill", SpreadsheetNamespace);
            await writer.WriteStartElementAsync(null, "patternFill", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "patternType", null, "none");
            await writer.WriteEndElementAsync();
            await writer.WriteEndElementAsync();

            // Fill 1: gray125
            await writer.WriteStartElementAsync(null, "fill", SpreadsheetNamespace);
            await writer.WriteStartElementAsync(null, "patternFill", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "patternType", null, "gray125");
            await writer.WriteEndElementAsync();
            await writer.WriteEndElementAsync();

            // Fill 2: Header fill
            await writer.WriteStartElementAsync(null, "fill", SpreadsheetNamespace);
            await writer.WriteStartElementAsync(null, "patternFill", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "patternType", null, "solid");
            await writer.WriteStartElementAsync(null, "fgColor", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "rgb", null, headerFill);
            await writer.WriteEndElementAsync();
            await writer.WriteStartElementAsync(null, "bgColor", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "indexed", null, "64");
            await writer.WriteEndElementAsync();
            await writer.WriteEndElementAsync();
            await writer.WriteEndElementAsync();

            // Fill 3: Footer fill (F8FAFC)
            await writer.WriteStartElementAsync(null, "fill", SpreadsheetNamespace);
            await writer.WriteStartElementAsync(null, "patternFill", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "patternType", null, "solid");
            await writer.WriteStartElementAsync(null, "fgColor", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "rgb", null, "FFF8FAFC");
            await writer.WriteEndElementAsync();
            await writer.WriteStartElementAsync(null, "bgColor", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "indexed", null, "64");
            await writer.WriteEndElementAsync();
            await writer.WriteEndElementAsync();
            await writer.WriteEndElementAsync();

            await writer.WriteEndElementAsync(); // </fills>

            // 4. borders
            // border 0: none
            // border 1: header / cell thin border
            // border 2: summary footer double bottom border
            await writer.WriteStartElementAsync(null, "borders", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "count", null, "3");

            // Border 0: none
            await writer.WriteStartElementAsync(null, "border", SpreadsheetNamespace);
            await writer.WriteStartElementAsync(null, "left", SpreadsheetNamespace);
            await writer.WriteEndElementAsync();
            await writer.WriteStartElementAsync(null, "right", SpreadsheetNamespace);
            await writer.WriteEndElementAsync();
            await writer.WriteStartElementAsync(null, "top", SpreadsheetNamespace);
            await writer.WriteEndElementAsync();
            await writer.WriteStartElementAsync(null, "bottom", SpreadsheetNamespace);
            await writer.WriteEndElementAsync();
            await writer.WriteStartElementAsync(null, "diagonal", SpreadsheetNamespace);
            await writer.WriteEndElementAsync();
            await writer.WriteEndElementAsync();

            // Border 1: thin box border
            await WriteBoxBorderAsync(writer, "thin", "FFCBD5E1", isDoubleBottom: false);

            // Border 2: footer top thin, bottom double border
            await WriteBoxBorderAsync(writer, "thin", "FF94A3B8", isDoubleBottom: true);

            await writer.WriteEndElementAsync(); // </borders>

            // 5. cellStyleXfs (required minimum)
            await writer.WriteStartElementAsync(null, "cellStyleXfs", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "count", null, "1");
            await writer.WriteStartElementAsync(null, "xf", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "numFmtId", null, "0");
            await writer.WriteAttributeStringAsync(null, "fontId", null, "0");
            await writer.WriteAttributeStringAsync(null, "fillId", null, "0");
            await writer.WriteAttributeStringAsync(null, "borderId", null, "0");
            await writer.WriteEndElementAsync();
            await writer.WriteEndElementAsync();

            // 6. cellXfs (actual cell format records)
            // Index 0: Default
            // Index 1: Header (Font 1, Fill 2, Border 1)
            // Index 2: Footer General (Font 2, Fill 3, Border 2)
            // Index 3: Number (#,##0.00 - numFmt 4, Border 1)
            // Index 4: Currency (numFmt 164, Border 1)
            // Index 5: Date (numFmt 165 or 14, Border 1)
            // Index 6: Percent (0.00% - numFmt 10, Border 1)
            // Index 7: Accounting (numFmt 44, Border 1)
            // Index 8: Footer Number (Font 2, Fill 3, Border 2, numFmt 4)
            // Index 9: Footer Currency (Font 2, Fill 3, Border 2, numFmt 164)
            // Index 10: Footer Percent (Font 2, Fill 3, Border 2, numFmt 10)
            // Index 11: Footer Accounting (Font 2, Fill 3, Border 2, numFmt 44)
            await writer.WriteStartElementAsync(null, "cellXfs", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "count", null, "12");

            // 0: Default
            await WriteCellXfAsync(writer, numFmtId: 0, fontId: 0, fillId: 0, borderId: 0);
            // 1: Header
            await WriteCellXfAsync(writer, numFmtId: 0, fontId: 1, fillId: 2, borderId: 1, applyFont: true, applyFill: true, applyBorder: true);
            // 2: Footer General
            await WriteCellXfAsync(writer, numFmtId: 0, fontId: 2, fillId: 3, borderId: 2, applyFont: true, applyFill: true, applyBorder: true);
            // 3: Number
            await WriteCellXfAsync(writer, numFmtId: 4, fontId: 0, fillId: 0, borderId: 1, applyBorder: true, applyNumberFormat: true);
            // 4: Currency
            await WriteCellXfAsync(writer, numFmtId: 164, fontId: 0, fillId: 0, borderId: 1, applyBorder: true, applyNumberFormat: true);
            // 5: Date
            await WriteCellXfAsync(writer, numFmtId: 165, fontId: 0, fillId: 0, borderId: 1, applyBorder: true, applyNumberFormat: true);
            // 6: Percent
            await WriteCellXfAsync(writer, numFmtId: 10, fontId: 0, fillId: 0, borderId: 1, applyBorder: true, applyNumberFormat: true);
            // 7: Accounting
            await WriteCellXfAsync(writer, numFmtId: 44, fontId: 0, fillId: 0, borderId: 1, applyBorder: true, applyNumberFormat: true);

            // 8: Footer Number
            await WriteCellXfAsync(writer, numFmtId: 4, fontId: 2, fillId: 3, borderId: 2, applyFont: true, applyFill: true, applyBorder: true, applyNumberFormat: true);
            // 9: Footer Currency
            await WriteCellXfAsync(writer, numFmtId: 164, fontId: 2, fillId: 3, borderId: 2, applyFont: true, applyFill: true, applyBorder: true, applyNumberFormat: true);
            // 10: Footer Percent
            await WriteCellXfAsync(writer, numFmtId: 10, fontId: 2, fillId: 3, borderId: 2, applyFont: true, applyFill: true, applyBorder: true, applyNumberFormat: true);
            // 11: Footer Accounting
            await WriteCellXfAsync(writer, numFmtId: 44, fontId: 2, fillId: 3, borderId: 2, applyFont: true, applyFill: true, applyBorder: true, applyNumberFormat: true);

            await writer.WriteEndElementAsync(); // </cellXfs>

            // 7. cellStyles
            await writer.WriteStartElementAsync(null, "cellStyles", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "count", null, "1");
            await writer.WriteStartElementAsync(null, "cellStyle", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "name", null, "Normal");
            await writer.WriteAttributeStringAsync(null, "xfId", null, "0");
            await writer.WriteAttributeStringAsync(null, "builtinId", null, "0");
            await writer.WriteEndElementAsync();
            await writer.WriteEndElementAsync(); // </cellStyles>

            await writer.WriteEndElementAsync(); // </styleSheet>
        }

        private static async Task WriteFontAsync(XmlWriter writer, bool bold, string? colorRgb)
        {
            await writer.WriteStartElementAsync(null, "font", SpreadsheetNamespace);
            if (bold)
            {
                await writer.WriteStartElementAsync(null, "b", SpreadsheetNamespace);
                await writer.WriteEndElementAsync();
            }
            await writer.WriteStartElementAsync(null, "sz", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "val", null, "11");
            await writer.WriteEndElementAsync();

            if (!string.IsNullOrEmpty(colorRgb))
            {
                await writer.WriteStartElementAsync(null, "color", SpreadsheetNamespace);
                await writer.WriteAttributeStringAsync(null, "rgb", null, colorRgb);
                await writer.WriteEndElementAsync();
            }
            else
            {
                await writer.WriteStartElementAsync(null, "color", SpreadsheetNamespace);
                await writer.WriteAttributeStringAsync(null, "theme", null, "1");
                await writer.WriteEndElementAsync();
            }

            await writer.WriteStartElementAsync(null, "name", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "val", null, "Calibri");
            await writer.WriteEndElementAsync();
            await writer.WriteEndElementAsync();
        }

        private static async Task WriteBoxBorderAsync(XmlWriter writer, string style, string colorRgb, bool isDoubleBottom)
        {
            await writer.WriteStartElementAsync(null, "border", SpreadsheetNamespace);

            // Left
            await writer.WriteStartElementAsync(null, "left", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "style", null, style);
            await writer.WriteStartElementAsync(null, "color", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "rgb", null, colorRgb);
            await writer.WriteEndElementAsync();
            await writer.WriteEndElementAsync();

            // Right
            await writer.WriteStartElementAsync(null, "right", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "style", null, style);
            await writer.WriteStartElementAsync(null, "color", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "rgb", null, colorRgb);
            await writer.WriteEndElementAsync();
            await writer.WriteEndElementAsync();

            // Top
            await writer.WriteStartElementAsync(null, "top", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "style", null, style);
            await writer.WriteStartElementAsync(null, "color", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "rgb", null, colorRgb);
            await writer.WriteEndElementAsync();
            await writer.WriteEndElementAsync();

            // Bottom
            await writer.WriteStartElementAsync(null, "bottom", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "style", null, isDoubleBottom ? "double" : style);
            await writer.WriteStartElementAsync(null, "color", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "rgb", null, colorRgb);
            await writer.WriteEndElementAsync();
            await writer.WriteEndElementAsync();

            await writer.WriteStartElementAsync(null, "diagonal", SpreadsheetNamespace);
            await writer.WriteEndElementAsync();

            await writer.WriteEndElementAsync();
        }

        private static async Task WriteCellXfAsync(
            XmlWriter writer,
            int numFmtId,
            int fontId,
            int fillId,
            int borderId,
            bool applyFont = false,
            bool applyFill = false,
            bool applyBorder = false,
            bool applyNumberFormat = false)
        {
            await writer.WriteStartElementAsync(null, "xf", SpreadsheetNamespace);
            await writer.WriteAttributeStringAsync(null, "numFmtId", null, numFmtId.ToString(CultureInfo.InvariantCulture));
            await writer.WriteAttributeStringAsync(null, "fontId", null, fontId.ToString(CultureInfo.InvariantCulture));
            await writer.WriteAttributeStringAsync(null, "fillId", null, fillId.ToString(CultureInfo.InvariantCulture));
            await writer.WriteAttributeStringAsync(null, "borderId", null, borderId.ToString(CultureInfo.InvariantCulture));
            await writer.WriteAttributeStringAsync(null, "xfId", null, "0");

            if (applyFont)
            {
                await writer.WriteAttributeStringAsync(null, "applyFont", null, "1");
            }
            if (applyFill)
            {
                await writer.WriteAttributeStringAsync(null, "applyFill", null, "1");
            }
            if (applyBorder)
            {
                await writer.WriteAttributeStringAsync(null, "applyBorder", null, "1");
            }
            if (applyNumberFormat)
            {
                await writer.WriteAttributeStringAsync(null, "applyNumberFormat", null, "1");
            }

            await writer.WriteEndElementAsync();
        }

        /// <summary>
        /// Derives the style index for a data cell based on column content format, type, or cell styles.
        /// </summary>
        public static int GetDataStyleIndex<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>(
            Column<T> column,
            object? rawValue,
            bool applyStyles)
        {
            if (!applyStyles)
            {
                return StyleIndexDefault;
            }

            var format = column.ContentFormat;
            if (!string.IsNullOrEmpty(format))
            {
                var upper = format.ToUpperInvariant();
                if (upper.StartsWith("C", StringComparison.Ordinal))
                {
                    return StyleIndexCurrency;
                }
                if (upper.StartsWith("P", StringComparison.Ordinal))
                {
                    return StyleIndexPercent;
                }
                if (upper.StartsWith("N", StringComparison.Ordinal))
                {
                    return StyleIndexNumber;
                }
                if (upper.Contains("Y", StringComparison.Ordinal) || upper.Contains("M", StringComparison.Ordinal) || upper.Contains("D", StringComparison.Ordinal))
                {
                    return StyleIndexDate;
                }
            }

            if (rawValue is decimal or double or float or int or long or short or byte)
            {
                return StyleIndexNumber;
            }

            if (rawValue is DateTime or DateOnly)
            {
                return StyleIndexDate;
            }

            return StyleIndexDefault;
        }

        /// <summary>
        /// Derives the style index for a summary footer cell.
        /// </summary>
        public static int GetFooterStyleIndex<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>(
            Column<T> column,
            bool applyStyles)
        {
            if (!applyStyles)
            {
                return StyleIndexDefault;
            }

            var numFormat = column.AggregateDefinition?.NumberFormat ?? column.ContentFormat;
            if (!string.IsNullOrEmpty(numFormat))
            {
                var upper = numFormat.ToUpperInvariant();
                if (upper.StartsWith("C", StringComparison.Ordinal))
                {
                    return StyleIndexFooterCurrency;
                }
                if (upper.StartsWith("P", StringComparison.Ordinal))
                {
                    return StyleIndexFooterPercent;
                }
                if (upper.StartsWith("N", StringComparison.Ordinal))
                {
                    return StyleIndexFooterNumber;
                }
            }

            return StyleIndexFooterGeneral;
        }

        /// <summary>
        /// Translates a Vek AggregateDefinition to an Excel formula (e.g. SUM(B2:B10)).
        /// </summary>
        public static string? TryGetExcelFormula<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>(
            Column<T> column,
            string columnName,
            int startRow,
            int endRow)
        {
            if (column.AggregateDefinition is null || startRow > endRow)
            {
                return null;
            }

            var formulaFunc = column.AggregateDefinition.Type switch
            {
                AggregateType.Sum => "SUM",
                AggregateType.Avg => "AVERAGE",
                AggregateType.Min => "MIN",
                AggregateType.Max => "MAX",
                AggregateType.Count => "COUNTA",
                _ => null
            };

            if (formulaFunc is null)
            {
                return null;
            }

            return $"{formulaFunc}({columnName}{startRow}:{columnName}{endRow})";
        }

        /// <summary>
        /// Formats an ARGB or hex color string for OpenXML (e.g. '#2563eb' to 'FF2563EB').
        /// </summary>
        public static string? NormalizeHexColor(string? hex)
        {
            if (string.IsNullOrWhiteSpace(hex))
            {
                return null;
            }

            var clean = hex.Trim().TrimStart('#');
            if (clean.Length == 6)
            {
                return "FF" + clean.ToUpperInvariant();
            }
            if (clean.Length == 8)
            {
                return clean.ToUpperInvariant();
            }
            if (clean.Length == 3)
            {
                return "FF" + string.Concat(clean.Select(c => $"{c}{c}")).ToUpperInvariant();
            }

            return null;
        }
    }
}
