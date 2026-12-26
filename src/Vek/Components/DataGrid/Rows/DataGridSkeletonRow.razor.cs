// Copyright (c) Vek 2021
// Vek licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using Vek.State;

namespace Vek;

/// <summary>
/// Renders a placeholder skeleton row for a <see cref="VekDataGrid{T}"/> during asynchronous data loading.
/// </summary>
/// <typeparam name="T">The type of item displayed in the data grid.</typeparam>
public partial class DataGridSkeletonRow<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T> : VekComponentBase
{
    private readonly ParameterState<Animation> _animationState;
    private readonly ParameterState<SkeletonType> _skeletonTypeState;
    private readonly ParameterState<string?> _skeletonHeightState;
    private readonly ParameterState<string?> _skeletonWidthState;

    /// <summary>
    /// The parent data grid this skeleton row belongs to.
    /// </summary>
    [Parameter, EditorRequired]
    [Category(CategoryTypes.DataGrid.Appearance)]
    public VekDataGrid<T> DataGrid { get; set; } = null!;

    /// <summary>
    /// The animation style to display for the skeleton elements.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Animation.Shimmer"/>.
    /// </remarks>
    [Parameter, ParameterState]
    [Category(CategoryTypes.DataGrid.Appearance)]
    public Animation Animation { get; set; } = Animation.Shimmer;

    /// <summary>
    /// The shape of the skeleton elements rendered within each cell.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="SkeletonType.Text"/>.
    /// </remarks>
    [Parameter, ParameterState]
    [Category(CategoryTypes.DataGrid.Appearance)]
    public SkeletonType SkeletonType { get; set; } = SkeletonType.Text;

    /// <summary>
    /// The height of the skeleton elements.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>, allowing the skeleton type's intrinsic height to apply.
    /// </remarks>
    [Parameter, ParameterState]
    [Category(CategoryTypes.DataGrid.Appearance)]
    public string? SkeletonHeight { get; set; }

    /// <summary>
    /// The width of the skeleton elements.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>"80%"</c> for a balanced, content-like placeholder appearance.
    /// </remarks>
    [Parameter, ParameterState]
    [Category(CategoryTypes.DataGrid.Appearance)]
    public string? SkeletonWidth { get; set; } = "80%";

    /// <summary>
    /// Initializes a new instance of the <see cref="DataGridSkeletonRow{T}"/> class.
    /// </summary>
    public DataGridSkeletonRow()
    {
        using var registerScope = CreateRegisterScope();
        _animationState = registerScope.RegisterParameter<Animation>(nameof(Animation))
            .WithParameter(() => Animation);
        _skeletonTypeState = registerScope.RegisterParameter<SkeletonType>(nameof(SkeletonType))
            .WithParameter(() => SkeletonType);
        _skeletonHeightState = registerScope.RegisterParameter<string?>(nameof(SkeletonHeight))
            .WithParameter(() => SkeletonHeight);
        _skeletonWidthState = registerScope.RegisterParameter<string?>(nameof(SkeletonWidth))
            .WithParameter(() => SkeletonWidth);
    }
}
