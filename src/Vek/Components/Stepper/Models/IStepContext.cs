// Copyright (c) Vek 2021
// Vek licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

namespace Vek;

/// <summary>
/// Exposes read-only state and state mutation helpers for a single step.
/// Implemented by <see cref="VekStep"/> and passed to templates (for example <see cref="VekStepper.TitleTemplate"/>,
/// <see cref="VekStepper.LabelTemplate"/> and <see cref="VekStepper.ConnectorTemplate"/>).
/// </summary>
public interface IStepContext
{
    /// <summary>
    /// The title of this step.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>. Use this to display the step title in templates.
    /// Corresponds to <see cref="VekStep.Title"/>.
    /// </remarks>
    string? Title { get; }

    /// <summary>
    /// True when the step has been completed.
    /// </summary>
    /// <remarks>
    /// Use this to render a completed state in templates. Corresponds to <see cref="VekStep.Completed"/>.
    /// </remarks>
    bool Completed { get; }

    /// <summary>
    /// True when a completed step can be revisited and edited.
    /// </summary>
    bool Editable { get; }

    /// <summary>
    /// True when the step is disabled and cannot be activated by the user.
    /// </summary>
    /// <remarks>
    /// Corresponds to <see cref="VekStep.Disabled"/>.
    /// </remarks>
    bool Disabled { get; }

    /// <summary>
    /// True when the step is in an error state.
    /// </summary>
    /// <remarks>
    /// Corresponds to <see cref="VekStep.HasError"/>.
    /// </remarks>
    bool HasError { get; }

    /// <summary>
    /// True when the step has been skipped.
    /// </summary>
    /// <remarks>
    /// Corresponds to <see cref="VekStep.Skipped"/>.
    /// </remarks>
    bool Skipped { get; }

    /// <summary>
    /// True when the step can be skipped by the user.
    /// </summary>
    /// <remarks>
    /// Corresponds to <see cref="VekStep.Skippable"/>.
    /// </remarks>
    bool Skippable { get; }

    /// <summary>
    /// True when the step is the currently active step.
    /// </summary>
    /// <remarks>
    /// Use this to highlight or reveal the content for the active step. Corresponds to <see cref="VekStep.IsActive"/>.
    /// </remarks>
    bool IsActive { get; }

    /// <summary>
    /// Sets the <see cref="HasError"/> parameter, and optionally refreshes the parent <see cref="VekStepper"/>.
    /// </summary>
    /// <param name="value">New value for <see cref="HasError"/>.</param>
    /// <param name="refreshParent">If <c>true</c>, notifies the parent <see cref="VekStepper"/> to re-render. Defaults to <c>true</c>.</param>
    Task SetHasErrorAsync(bool value, bool refreshParent = true);

    /// <summary>
    /// Sets the <see cref="Completed"/> parameter, and optionally refreshes the parent <see cref="VekStepper"/>.
    /// </summary>
    /// <param name="value">New value for <see cref="Completed"/>.</param>
    /// <param name="refreshParent">If <c>true</c>, notifies the parent <see cref="VekStepper"/> to re-render. Defaults to <c>true</c>.</param>
    Task SetCompletedAsync(bool value, bool refreshParent = true);

    /// <summary>
    /// Sets the <see cref="Disabled"/> parameter, and optionally refreshes the parent <see cref="VekStepper"/>.
    /// </summary>
    /// <param name="value">New value for <see cref="Disabled"/>.</param>
    /// <param name="refreshParent">If <c>true</c>, notifies the parent <see cref="VekStepper"/> to re-render. Defaults to <c>true</c>.</param>
    Task SetDisabledAsync(bool value, bool refreshParent = true);

    /// <summary>
    /// Sets the <see cref="Skipped"/> parameter, and optionally refreshes the parent <see cref="VekStepper"/>.
    /// </summary>
    /// <param name="value">New value for <see cref="Skipped"/>.</param>
    /// <param name="refreshParent">If <c>true</c>, notifies the parent <see cref="VekStepper"/> to re-render. Defaults to <c>true</c>.</param>
    Task SetSkippedAsync(bool value, bool refreshParent = true);
}
