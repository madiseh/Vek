// Copyright (c) Vek 2021
// Vek licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Globalization;
using Vek.Utilities;

namespace Vek.Components.DataGrid.Sorting;

/// <summary>
/// Adapts a comparison function to an object comparer for DataGrid sorting.
/// </summary>
public sealed class DataGridCustomSortComparer : IComparer<object?>
{
    private readonly Func<object?, object?, int> _comparison;

    /// <summary>
    /// Creates a comparer that uses the supplied comparison function.
    /// </summary>
    /// <param name="comparison">The function that compares two sort values.</param>
    public DataGridCustomSortComparer(Func<object?, object?, int> comparison)
    {
        ArgumentNullException.ThrowIfNull(comparison);
        _comparison = comparison;
    }

    /// <summary>
    /// Compares two sort values using the configured function.
    /// </summary>
    /// <param name="x">The first value to compare.</param>
    /// <param name="y">The second value to compare.</param>
    /// <returns>A value that indicates the relative order of the values.</returns>
    public int Compare(object? x, object? y)
    {
        return _comparison(x, y);
    }
}

/// <summary>
/// Compares strings in natural alphanumeric order using culture-aware collation.
/// </summary>
public sealed class NaturalSortComparer : IComparer<object?>
{
    private readonly CultureInfo _culture;
    private readonly CompareOptions _options;
    private readonly NaturalComparer _fallbackComparer = new();

    /// <summary>
    /// Creates a natural string comparer with the selected culture and collation options.
    /// </summary>
    /// <param name="culture">The culture used for string collation, or <see langword="null"/> for the current culture.</param>
    /// <param name="options">The string comparison options.</param>
    public NaturalSortComparer(CultureInfo? culture = null, CompareOptions options = CompareOptions.IgnoreCase)
    {
        _culture = culture ?? CultureInfo.CurrentCulture;
        _options = options;
    }

    /// <summary>
    /// Compares values using natural ordering for strings and their standard comparison for comparable values.
    /// </summary>
    /// <param name="x">The first value to compare.</param>
    /// <param name="y">The second value to compare.</param>
    /// <returns>A value that indicates the relative order of the values.</returns>
    public int Compare(object? x, object? y)
    {
        if (ReferenceEquals(x, y))
        {
            return 0;
        }

        if (x is null)
        {
            return -1;
        }

        if (y is null)
        {
            return 1;
        }

        if (x is string xString && y is string yString)
        {
            return NaturalComparer.CompareNatural(xString, yString, _culture, _options);
        }

        return _fallbackComparer.Compare(x, y);
    }
}
