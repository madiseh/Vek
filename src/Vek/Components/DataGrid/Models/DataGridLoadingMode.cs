// Copyright (c) Vek 2021
// Vek licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.ComponentModel;
using NetEscapades.EnumGenerators;

namespace Vek;

/// <summary>
/// Specifies the visual presentation and behavior of the loading indicator in <see cref="VekDataGrid{T}"/>.
/// </summary>
[EnumExtensions]
public enum DataGridLoadingMode
{
    /// <summary>
    /// Displays an indeterminate linear progress bar at the top of the data rows.
    /// </summary>
    [Description("linear-progress-bar")]
    LinearProgressBar = 0,

    /// <summary>
    /// Displays a semi-transparent overlay with a centered circular progress spinner over the grid.
    /// </summary>
    [Description("spinner-overlay")]
    SpinnerOverlay = 1,

    /// <summary>
    /// Displays shimmering placeholder skeleton rows matching the active column count and widths.
    /// </summary>
    [Description("skeleton-rows")]
    SkeletonRows = 2
}
