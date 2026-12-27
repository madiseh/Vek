// Copyright (c) Vek 2021
// Vek licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Vek.State;
using Vek.Utilities;

namespace Vek;

/// <summary>
/// Guides users through a series of steps to complete a transaction, such as forms or wizards.
/// </summary>
public partial class VekStepper : VekComponentBase
{
    public VekStepper()
    {
        using var registerScope = CreateRegisterScope();
        _linearState = registerScope.RegisterParameter<bool>(nameof(Linear))
            .WithParameter(() => Linear);

        _completedStepsState = registerScope.RegisterParameter<IReadOnlyCollection<int>>(nameof(CompletedSteps))
            .WithParameter(() => CompletedSteps)
            .WithEventCallback(() => CompletedStepsChanged)
            .WithChangeHandler(async args => await SyncCompletedStepsAsync(args.Value));

        _activeIndex = registerScope.RegisterParameter<int>(nameof(ActiveIndex))
            .WithParameter(() => ActiveIndex)
            .WithEventCallback(() => ActiveIndexChanged)
            .WithChangeHandler(async args => await SetActiveIndexAsync(args.Value));
    }

    private VekStep? _activeStep;
    private readonly ParameterState<bool> _linearState;
    private readonly ParameterState<IReadOnlyCollection<int>> _completedStepsState;
    private readonly ParameterState<int> _activeIndex;
    private readonly List<VekStep> _steps = [];
    private readonly string _componentId = Identifier.Create();
    private bool _syncingCompletedSteps;

    protected string Classname =>
        new CssBuilder("vek-stepper")
            .AddClass("vek-stepper__horizontal", !IsVertical)
            .AddClass("vek-stepper__vertical", IsVertical)
            .AddClass("vek-stepper__center-labels", CenterLabels && !IsVertical)
            .AddClass(Class)
            .Build();

    internal string StepClassname =>
        new CssBuilder("vek-stepper-content")
            .AddClass(StepClass)
            .Build();

    protected string NavClassname =>
        new CssBuilder("vek-stepper-nav")
            .AddClass("vek-stepper-nav-scrollable", ScrollableNavigation)
            .AddClass(NavClass)
            .Build();

    protected string ActionsClassname =>
        new CssBuilder("vek-stepper-actions")
            .AddClass(ActionsClass)
            .Build();

    internal string GetStepButtonId(VekStep step) => $"stepper-{_componentId}-tab-{step.FieldId}";

    internal string GetStepPanelId(VekStep step) => $"stepper-{_componentId}-tabpanel-{step.FieldId}";

    internal string? GetStepPanelIdIfRendered(VekStep step)
    {
        if (IsCompleted && CompletedContent is not null)
        {
            return null;
        }

        if (IsVertical)
        {
            return GetStepPanelId(step);
        }

        return step == _activeStep ? GetStepPanelId(step) : null;
    }

    /// <summary>
    /// The steps to step through.
    /// </summary>
    public IReadOnlyList<IStepContext> Steps => _steps;

    /// <summary>
    /// The currently active step.
    /// </summary>
    public IStepContext? ActiveStep => _activeStep;

    internal bool IsLinear => _linearState.Value && !NonLinear;

    /// <summary>
    /// Controls whether steps must be completed in order.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>true</c>. Set to <c>false</c> to allow direct navigation to any enabled step.
    /// <see cref="NonLinear"/> remains supported and also enables direct navigation.
    /// </remarks>
    [Parameter, ParameterState]
    [Category(CategoryTypes.List.Behavior)]
    public bool Linear { get; set; } = true;

    /// <summary>
    /// The zero-based indexes of completed steps.
    /// </summary>
    /// <remarks>
    /// Defaults to an empty collection. Use <see cref="CompletedStepsChanged"/> for two-way binding.
    /// </remarks>
    [Parameter, ParameterState]
    [Category(CategoryTypes.List.Behavior)]
    public IReadOnlyCollection<int> CompletedSteps { get; set; } = Array.Empty<int>();

    /// <summary>
    /// Occurs when the completed step indexes change.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.List.Behavior)]
    public EventCallback<IReadOnlyCollection<int>> CompletedStepsChanged { get; set; }

    /// <summary>
    /// The index of the currently active step.
    /// </summary>
    [Parameter, ParameterState]
    [Category(CategoryTypes.List.Behavior)]
    public int ActiveIndex { get; set; } = -1;

    /// <summary>
    /// Occurs when <see cref="ActiveIndex"/> has changed.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.List.Behavior)]
    public EventCallback<int> ActiveIndexChanged { get; set; }

    /// <summary>
    /// The color of completed steps.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Color.Primary"/>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public Color CompletedStepColor { get; set; } = Color.Primary;

    /// <summary>
    /// The color of the current step.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Color.Primary"/>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public Color CurrentStepColor { get; set; } = Color.Primary;

    /// <summary>
    /// The color of steps with errors.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Color.Error"/>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public Color ErrorStepColor { get; set; } = Color.Error;

    /// <summary>
    /// The color of skipped steps.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Color.Default"/>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public Color SkippedStepColor { get; set; } = Color.Default;

    /// <summary>
    /// The icon shown for completed steps.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Icons.Material.Outlined.Done"/>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public string StepCompleteIcon { get; set; } = Icons.Material.Outlined.Done;

    /// <summary>
    /// The icon shown for steps with errors.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Icons.Material.Outlined.PriorityHigh"/>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public string StepErrorIcon { get; set; } = Icons.Material.Outlined.PriorityHigh;

    /// <summary>
    /// The icon shown for skipped steps.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Icons.Material.Outlined.SkipNext"/>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public string StepSkippedIcon { get; set; } = Icons.Material.Outlined.SkipNext;

    /// <summary>
    /// The icon shown for the reset button.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Icons.Material.Filled.FirstPage"/>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public string ResetButtonIcon { get; set; } = Icons.Material.Filled.FirstPage;

    /// <summary>
    /// The icon shown for the <c>Previous</c> button.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Icons.Material.Filled.NavigateBefore"/>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public string PreviousButtonIcon { get; set; } = Icons.Material.Filled.NavigateBefore;

    /// <summary>
    /// The icon shown for the <c>Skip</c> button.
    /// </summary>
    /// <remarks>
    /// Defaults to a custom icon.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public string SkipButtonIcon { get; set; } = @"<svg style=""width:24px;height:24px"" viewBox=""0 0 24 24""><path fill=""currentColor"" d=""M12,14A2,2 0 0,1 14,16A2,2 0 0,1 12,18A2,2 0 0,1 10,16A2,2 0 0,1 12,14M23.46,8.86L21.87,15.75L15,14.16L18.8,11.78C17.39,9.5 14.87,8 12,8C8.05,8 4.77,10.86 4.12,14.63L2.15,14.28C2.96,9.58 7.06,6 12,6C15.58,6 18.73,7.89 20.5,10.72L23.46,8.86Z"" /></svg>";

    /// <summary>
    /// The icon shown for the <c>Next</c> button.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Icons.Material.Filled.NavigateNext"/>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public string NextButtonIcon { get; set; } = Icons.Material.Filled.NavigateNext;

    /// <summary>
    /// The icon shown for the <c>Complete</c> button.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Icons.Material.Outlined.Done"/>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public string CompleteButtonIcon { get; set; } = Icons.Material.Outlined.Done;

    /// <summary>
    /// The CSS classes applied to the navigation bar.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>.  Multiple classes must be separated by spaces.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public string? NavClass { get; set; }

    /// <summary>
    /// The CSS classes applied to the action bar.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>. Multiple classes must be separated by spaces.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public string? ActionsClass { get; set; }

    /// <summary>
    /// Allows selecting a step without completing earlier steps.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>false</c>. Prefer <see cref="Linear"/> for new code.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Behavior)]
    public bool NonLinear { get; set; }

    /// <summary>
    /// Shows a button to start over at the first step.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>false</c>.  Clicking the reset button sets this stepper back to its initial state, discarding all progress and errors.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Link.Appearance)]
    public bool ShowResetButton { get; set; }

    private bool IsVertical => Orientation == StepperOrientation.Vertical || Vertical;

    /// <summary>
    /// The orientation of the stepper.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="StepperOrientation.Horizontal"/>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public StepperOrientation Orientation { get; set; } = StepperOrientation.Horizontal;

    /// <summary>
    /// Renders steps vertically.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public bool Vertical { get; set; }

    /// <summary>
    /// The CSS classes applied to all steps.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>.  Multiple classes must be separated by spaces.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public string? StepClass { get; set; }

    /// <summary>
    /// Centers the labels for each step below the circle.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>false</c>.  Only applies when <see cref="Vertical"/> is <c>false</c>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public bool CenterLabels { get; set; }

    /// <summary>
    /// Displays a ripple effect when a step is clicked.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>false</c>.  Only applies when <see cref="NonLinear"/> is <c>true</c>. 
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public bool Ripple { get; set; } = true;

    /// <summary>
    /// Displays if a step has been skipped in the label.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>false</c>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public bool ShowSkip { get; set; } = false;

    /// <summary>
    /// Shows a scroll bar for steps if needed.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>true</c>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Behavior)]
    public bool ScrollableNavigation { get; set; } = true;

    /// <summary>
    /// Occurs when the user attempts to go to a step.
    /// </summary>
    /// <remarks>
    /// Use this function to customize when the user can navigate to a step, such as when a form has been properly completed.  The attempted navigation can be prevented by setting <see cref="StepperInteractionEventArgs.Cancel"/> to <c>true</c>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Tabs.Behavior)]
    public Func<StepperInteractionEventArgs, Task>? OnPreviewInteraction { get; set; }

    /// <summary>
    /// Whether the current step can be skipped.
    /// </summary>
    /// <remarks>
    /// Typically used to enable or disable a custom <c>Skip</c> button.
    /// </remarks>
    public bool IsCurrentStepSkippable => _steps.Any() && ActiveStep is not null && ActiveStep.Skippable;

    private bool CanReset => _steps.Any(x => x.CompletedState.Value || x.HasErrorState.Value) || _activeIndex > 0;

    /// <summary>
    /// Whether the user can go to the next step.
    /// </summary>
    /// <remarks>
    /// Typically used to enable or disable a custom <c>Next</c> button.
    /// </remarks>
    public bool CanGoToNextStep => _steps.Any() && _steps.SkipWhile(x => _steps.IndexOf(x) <= _activeIndex).Any(x => !x.DisabledState.Value);

    /// <summary>
    /// Whether the <c>Previous</c> button is enabled.
    /// </summary>
    public bool PreviousStepEnabled => _steps.Any() && _steps.TakeWhile(x => _steps.IndexOf(x) < _activeIndex).Any(x => !x.DisabledState.Value);

    /// <summary>
    /// Whether all steps have been completed.
    /// </summary>
    public bool IsCompleted => _steps.Any() && _steps.Where(x => !x.SkippedState.Value).All(x => x.CompletedState.Value);

    /// <summary>
    /// Whether the <c>Complete</c> or <c>Next</c> button is displayed.
    /// </summary>
    public bool ShowCompleteInsteadOfNext => _steps.Any() &&
                                             _steps.Count(x => x is { SkippedState.Value: false, CompletedState.Value: false }) == 1 &&
                                             ActiveStep != null &&
                                             _steps.First(x => x is { SkippedState.Value: false, CompletedState.Value: false }) == ActiveStep;

    /// <summary>
    /// The steps in this component.
    /// </summary>
    /// <remarks>
    /// Must be a set of <see cref="VekStep"/> components.  
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// The custom template for displaying each step's title.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>.  The current <see cref="VekStep"/> is passed as context for this render fragment.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public RenderFragment<IStepContext>? TitleTemplate { get; set; }

    /// <summary>
    /// The custom template for displaying each step's index and icon.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public RenderFragment<IStepContext>? LabelTemplate { get; set; }

    /// <summary>
    /// The custom template for displaying lines connecting each step.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public RenderFragment<IStepContext>? ConnectorTemplate { get; set; }

    /// <summary>
    /// This content is displayed when all steps are completed
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public RenderFragment? CompletedContent { get; set; }

    /// <summary>
    /// Use this to override the default action buttons of the stepper
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.List.Appearance)]
    public RenderFragment<VekStepper>? ActionContent { get; set; }

    internal async Task AddStepAsync(VekStep step)
    {
        _steps.Add(step);
        var stepIndex = _steps.Count - 1;
        if ((_completedStepsState.Value ?? Array.Empty<int>()).Contains(stepIndex))
        {
            if (!step.CompletedState.Value)
            {
                await step.SetCompletedAsync(true, refreshParent: false);
            }
        }
        else if (step.CompletedState.Value)
        {
            await UpdateCompletedStepsAsync(step, isCompleted: true);
        }

        if (_afterFirstRender)
        {
            await ConsolidateActiveIndexAsync();
        }
        else
        {
            ConsolidateActiveStep();
        }
    }

    /// <summary>
    /// This is only called during step initialization 
    /// </summary>
    private void ConsolidateActiveStep()
    {
        if (ActiveStep is not null)
        {
            return;
        }

        if (_activeIndex.Value >= 0 && _activeIndex.Value < _steps.Count)
        {
            _activeStep = _steps[_activeIndex.Value];
        }
    }

    internal async Task RemoveStepAsync(VekStep step)
    {
        var removedIndex = _steps.IndexOf(step);
        if (removedIndex >= 0)
        {
            _steps.RemoveAt(removedIndex);
            var currentCompletedSteps = _completedStepsState.Value ?? Array.Empty<int>();
            var completedSteps = currentCompletedSteps
                .Where(index => index < removedIndex)
                .Concat(currentCompletedSteps.Where(index => index > removedIndex).Select(index => index - 1))
                .ToArray();
            if (!currentCompletedSteps.ToHashSet().SetEquals(completedSteps))
            {
                await _completedStepsState.SetValueAsync(completedSteps);
            }
        }

        await ConsolidateActiveIndexAsync();
    }

    /// <summary>
    /// This is only called after initialization (first render) 
    /// </summary>
    private Task ConsolidateActiveIndexAsync()
    {
        return SetActiveIndexAsync(_activeIndex.Value);
    }

    private async Task UpdateStepAsync(VekStep? step, MouseEventArgs ev, StepAction stepAction, bool ignoreDisabledState = false)
    {
        if (step == null || (step.DisabledState.Value && !ignoreDisabledState))
        {
            return;
        }

        var index = _steps.IndexOf(step);

        var previewArgs = new StepperInteractionEventArgs() { StepIndex = index, Action = stepAction };

        if (OnPreviewInteraction != null)
        {
            await OnPreviewInteraction.Invoke(previewArgs);
        }

        if (previewArgs.Cancel)
        {
            return;
        }

        var activeStep = _activeStep;
        if (previewArgs.Action == StepAction.Activate && step.CompletedState.Value && !step.EditableState.Value)
        {
            return;
        }

        if (previewArgs.Action == StepAction.Activate && IsLinear && index > _activeIndex)
        {
            var incompleteStep = _steps
                .Take(index)
                .FirstOrDefault(candidate => !candidate.CompletedState.Value && !candidate.SkippedState.Value);
            if (incompleteStep is not null)
            {
                await incompleteStep.SetHasErrorAsync(true);
                return;
            }
        }

        var isLeavingStep = previewArgs.Action is StepAction.Complete or StepAction.Skip ||
                        (previewArgs.Action == StepAction.Activate && activeStep is not null && !ReferenceEquals(activeStep, step));
        if (activeStep is not null && isLeavingStep)
        {
            var targetStep = previewArgs.Action switch
            {
                StepAction.Activate => step,
                StepAction.Complete or StepAction.Skip => GetNextStep(_steps.IndexOf(activeStep)),
                _ => null
            };
            var currentStepIndex = _steps.IndexOf(activeStep);
            int? targetStepIndex = targetStep is null ? null : _steps.IndexOf(targetStep);
            var navigationContext = new StepNavigationContext(activeStep, targetStep, currentStepIndex, targetStepIndex, previewArgs.Action);
            await activeStep.BeforeStepChange.InvokeAsync(navigationContext);
            if (navigationContext.Cancel)
            {
                await activeStep.SetHasErrorAsync(true);
                return;
            }

            if (activeStep.HasErrorState.Value)
            {
                await activeStep.SetHasErrorAsync(false);
            }
        }

        switch (previewArgs.Action)
        {
            case StepAction.Complete:
                {
                    await step.SetCompletedAsync(true);

                    var nextStep = GetNextStep(index);
                    if (nextStep is not null)
                        index = _steps.IndexOf(nextStep);
                    await SetActiveIndexAsync(index);
                    break;
                }
            case StepAction.Skip:
                {
                    await step.SetSkippedAsync(true);

                    var nextStep = GetNextStep(index);
                    if (nextStep is not null)
                        index = _steps.IndexOf(nextStep);
                    await SetActiveIndexAsync(index);
                    break;
                }
            case StepAction.Reset:
                break;
            default:
                {
                    await SetActiveIndexAsync(index);
                    break;
                }
        }

        if (_activeStep is not null)
        {
            await _activeStep.OnClick.InvokeAsync(ev);
        }
    }

    internal Task OnStepCompletedChangedAsync(VekStep step, bool isCompleted)
    {
        return _syncingCompletedSteps ? Task.CompletedTask : UpdateCompletedStepsAsync(step, isCompleted);
    }

    private async Task UpdateCompletedStepsAsync(VekStep step, bool isCompleted)
    {
        var stepIndex = _steps.IndexOf(step);
        if (stepIndex < 0)
        {
            return;
        }

        var completedSteps = (_completedStepsState.Value ?? Array.Empty<int>()).ToHashSet();
        var changed = isCompleted ? completedSteps.Add(stepIndex) : completedSteps.Remove(stepIndex);
        if (changed)
        {
            await _completedStepsState.SetValueAsync(completedSteps.Order().ToArray());
        }
    }

    private async Task SyncCompletedStepsAsync(IReadOnlyCollection<int> completedSteps)
    {
        var indexes = completedSteps.ToHashSet();
        _syncingCompletedSteps = true;
        try
        {
            for (var index = 0; index < _steps.Count; index++)
            {
                var isCompleted = indexes.Contains(index);
                if (_steps[index].CompletedState.Value != isCompleted)
                {
                    await _steps[index].SetCompletedAsync(isCompleted, refreshParent: false);
                }
            }
        }
        finally
        {
            _syncingCompletedSteps = false;
        }
    }

    private async Task SetActiveIndexAsync(int value, bool skipDisabled = false)
    {
        if (!_afterFirstRender)
        {
            return;
        }
        var index = Math.Min(Math.Max(0, value), _steps.Count - 1);
        var step = index >= 0 ? _steps[index] : null;
        if (skipDisabled)
        {
            step = _steps.SkipWhile(x => _steps.IndexOf(x) < index || x.DisabledState.Value).FirstOrDefault();
            index = step is null ? -1 : _steps.IndexOf(step);
        }
        _activeStep = step;
        await _activeIndex.SetValueAsync(index);
        // This is important !
        await InvokeAsync(StateHasChanged);
    }

    // Keeps track of initialization
    // before the first render, initial params are set.
    // during first render the steps are added from the child content
    // after first render active step is activated resulting in a second render.
    private bool _afterFirstRender;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        base.OnAfterRender(firstRender);
        _afterFirstRender = true;
        if (firstRender)
        {
            await SetActiveIndexAsync(_activeIndex.Value, skipDisabled: true);
        }
    }

    private VekStep? GetPreviousStep(int index)
    {
        VekStep? step = null;
        if (index > _steps.Count)
            index = _steps.Count;
        while (index > 0)
        {
            index--;
            step = _steps[index];
            if (!step.DisabledState.Value)
                break;
        }
        return step;
    }

    private VekStep? GetNextStep(int index)
    {
        VekStep? step = null;
        if (index < -1)
            index = -1;
        while (index < _steps.Count - 1)
        {
            index++;
            step = _steps[index];
            if (!step.DisabledState.Value)
                break;
        }
        return step;
    }

    /// <summary>
    /// Goes to the previous step.
    /// </summary>
    public async Task PreviousStepAsync()
    {
        var step = GetPreviousStep(_activeIndex);
        if (step is not null)
        {
            await UpdateStepAsync(step, new MouseEventArgs(), StepAction.Activate);
        }
    }

    /// <summary>
    /// Completes the current step and goes to the next step.
    /// </summary>
    public Task NextStepAsync()
    {
        return UpdateStepAsync(_activeStep, new MouseEventArgs(), StepAction.Complete);
    }

    /// <summary>
    /// Goes to the next step without completing the current step.
    /// </summary>
    public Task SkipCurrentStepAsync()
    {
        return UpdateStepAsync(_activeStep, new MouseEventArgs(), StepAction.Skip);
    }

    /// <summary>
    /// Resets the completed status of all steps and goes to the first step, resetting all progress and errors.
    /// </summary>
    public async Task ResetAsync(bool resetErrors = false)
    {
        if (!_steps.Any())
        {
            return;
        }

        foreach (var step in _steps)
        {
            await step.SetCompletedAsync(false, refreshParent: false);
            await step.SetSkippedAsync(false, refreshParent: false);

            if (resetErrors)
            {
                await step.SetHasErrorAsync(false, refreshParent: false);
            }
            await UpdateStepAsync(step, new MouseEventArgs(), StepAction.Reset);
        }

        await UpdateStepAsync(_steps[0], new MouseEventArgs(), StepAction.Activate);
    }

    private Task OnStepClickAsync(VekStep step, MouseEventArgs e)
    {
        return UpdateStepAsync(step, e, StepAction.Activate);
    }
}
