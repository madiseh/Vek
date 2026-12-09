#nullable enable

using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using NUnit.Framework;
using Vek.Extensions;
using Vek.UnitTests;

namespace Vek.UnitTests.Components;

[TestFixture]
public class StepperNavigationTests : BunitTest
{
    /// <summary>An asynchronous step guard can cancel navigation and identify its destination.</summary>
    [Test]
    [CancelAfter(5000)]
    public async Task BeforeStepChange_CanCancelNextNavigation()
    {
        var callbackStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseCallback = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        StepNavigationContext? receivedContext = null;
        var stepper = Context.Render<VekStepper>(parameters => parameters
            .AddChildContent<VekStep>(step => step
                .Add(value => value.Title, "Account")
                .Add(value => value.BeforeStepChange, EventCallback.Factory.Create<StepNavigationContext>(this, async context =>
                {
                    receivedContext = context;
                    callbackStarted.SetResult();
                    await releaseCallback.Task;
                    context.Cancel = true;
                })))
            .AddChildContent<VekStep>(step => step.Add(value => value.Title, "Review")));

        var navigation = stepper.Find(".vek-stepper-button-next").ClickAsync();
        await callbackStarted.Task.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);

        stepper.Instance.GetState<int>(nameof(VekStepper.ActiveIndex)).Should().Be(0);
        receivedContext!.CurrentStep.Should().BeSameAs(stepper.Instance.Steps[0]);
        receivedContext.TargetStep.Should().BeSameAs(stepper.Instance.Steps[1]);
        receivedContext.Action.Should().Be(StepAction.Complete);

        releaseCallback.SetResult();
        await navigation;

        stepper.Instance.GetState<int>(nameof(VekStepper.ActiveIndex)).Should().Be(0);
        stepper.Instance.Steps[0].HasError.Should().BeTrue();
    }

    /// <summary>Linear navigation blocks skipping steps that have not been completed.</summary>
    [Test]
    public async Task LinearStepper_CannotJumpPastIncompleteSteps()
    {
        var stepper = Context.Render<VekStepper>(parameters => parameters
            .Add(value => value.NonLinear, false)
            .AddChildContent<VekStep>(step => step.Add(value => value.Title, "Account"))
            .AddChildContent<VekStep>(step => step.Add(value => value.Title, "Details"))
            .AddChildContent<VekStep>(step => step.Add(value => value.Title, "Review")));

        await stepper.FindAll(".vek-step")[2].ClickAsync();

        stepper.Instance.GetState<int>(nameof(VekStepper.ActiveIndex)).Should().Be(0);
        stepper.Instance.Steps[0].HasError.Should().BeTrue();
    }

    /// <summary>Linear navigation allows a jump after every preceding step has been completed.</summary>
    [Test]
    public async Task LinearStepper_AllowsJumpingPastCompletedSteps()
    {
        var stepper = Context.Render<VekStepper>(parameters => parameters
            .Add(value => value.NonLinear, false)
            .AddChildContent<VekStep>(step => step.Add(value => value.Title, "Account"))
            .AddChildContent<VekStep>(step => step.Add(value => value.Title, "Details"))
            .AddChildContent<VekStep>(step => step.Add(value => value.Title, "Review")));
        await stepper.InvokeAsync(async () =>
        {
            await ((VekStep)stepper.Instance.Steps[0]).SetCompletedAsync(true);
            await ((VekStep)stepper.Instance.Steps[1]).SetCompletedAsync(true);
        });

        await stepper.FindAll(".vek-step")[2].ClickAsync();

        stepper.Instance.GetState<int>(nameof(VekStepper.ActiveIndex)).Should().Be(2);
    }
}
