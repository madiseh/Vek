namespace Vek;

/// <summary>
/// Describes a request to leave the current step.
/// </summary>
public sealed class StepNavigationContext
{
    internal StepNavigationContext(VekStep currentStep, VekStep? targetStep, int currentStepIndex, int? targetStepIndex, StepAction action)
    {
        CurrentStep = currentStep;
        TargetStep = targetStep;
        CurrentStepIndex = currentStepIndex;
        TargetStepIndex = targetStepIndex;
        Action = action;
    }

    /// <summary>
    /// The step that is asking to complete or change its active state.
    /// </summary>
    public VekStep CurrentStep { get; }

    /// <summary>
    /// The destination step, or <see langword="null"/> when completing the final step.
    /// </summary>
    public VekStep? TargetStep { get; }

    /// <summary>
    /// The index of the current step.
    /// </summary>
    public int CurrentStepIndex { get; }

    /// <summary>
    /// The destination index, or <see langword="null"/> when there is no destination step.
    /// </summary>
    public int? TargetStepIndex { get; }

    /// <summary>
    /// The action that requested navigation.
    /// </summary>
    public StepAction Action { get; }

    /// <summary>
    /// Cancels the requested step transition when set to <see langword="true"/>.
    /// </summary>
    public bool Cancel { get; set; }
}
