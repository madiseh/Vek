// Copyright (c) Vek 2021
// Vek licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.ComponentModel;
using NetEscapades.EnumGenerators;

namespace Vek;

/// <summary>
/// Specifies the visual rendering style of a sparkline micro-chart.
/// </summary>
[EnumExtensions]
public enum SparklineType
{
    /// <summary>
    /// Renders a continuous polyline micro-chart.
    /// </summary>
    [Description("line")]
    Line,

    /// <summary>
    /// Renders a continuous filled area micro-chart.
    /// </summary>
    [Description("area")]
    Area,

    /// <summary>
    /// Renders a discrete column/bar micro-chart.
    /// </summary>
    [Description("bar")]
    Bar,

    /// <summary>
    /// Renders a binary or ternary win/loss/tie indicator micro-chart.
    /// Positive values render above baseline, negative below baseline, and zero as a neutral tick.
    /// </summary>
    [Description("winloss")]
    WinLoss
}
