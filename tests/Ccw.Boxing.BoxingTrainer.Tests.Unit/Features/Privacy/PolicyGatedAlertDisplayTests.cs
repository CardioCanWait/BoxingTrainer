using Ccw.Boxing.BoxingTrainer.Maui.UiServices.Privacy;
using Ccw.Foundation.UserPromptCoordination;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Privacy;

[TestFixture]
public class PolicyGatedAlertDisplayTests
{
    /// <summary>Inner display that, like Foundation's, also reports whether it can present an alert.</summary>
    public interface IAvailableAlertDisplay : IAlertDisplay, IAlertAvailability;

    [Test]
    public async Task PolicyPending_ConfirmReturnsFalseWithoutShowing()
    {
        var inner = Substitute.For<IAlertDisplay>();
        var gate = new PolicyGatedAlertDisplay(inner, () => false);

        var result = await gate.ConfirmAsync("t", "m", "a", "c");

        Assert.That(result, Is.False);
        await inner.DidNotReceiveWithAnyArgs().ConfirmAsync(default!, default!, default!, default!);
    }

    [Test]
    public async Task PolicyPending_InfoIsNotShown()
    {
        var inner = Substitute.For<IAlertDisplay>();
        var gate = new PolicyGatedAlertDisplay(inner, () => false);

        await gate.InfoAsync("t", "m", "ok");

        await inner.DidNotReceiveWithAnyArgs().InfoAsync(default!, default!, default!);
    }

    [Test]
    public void PolicyPending_ReportsUnavailableEvenWhenInnerIsAvailable()
    {
        var inner = Substitute.For<IAvailableAlertDisplay>();
        inner.IsAvailable.Returns(true);

        Assert.That(new PolicyGatedAlertDisplay(inner, () => false).IsAvailable, Is.False);
    }

    [Test]
    public async Task PolicyAccepted_PassesCallsThrough()
    {
        var inner = Substitute.For<IAvailableAlertDisplay>();
        inner.IsAvailable.Returns(true);
        inner.ConfirmAsync("t", "m", "a", "c").Returns(true);
        var gate = new PolicyGatedAlertDisplay(inner, () => true);

        Assert.That(gate.IsAvailable, Is.True);
        Assert.That(await gate.ConfirmAsync("t", "m", "a", "c"), Is.True);
        await gate.InfoAsync("t", "m", "ok");
        await inner.Received(1).InfoAsync("t", "m", "ok");
    }

    [Test]
    public void PolicyAccepted_FollowsInnerAvailability()
    {
        var inner = Substitute.For<IAvailableAlertDisplay>();
        inner.IsAvailable.Returns(false);

        Assert.That(new PolicyGatedAlertDisplay(inner, () => true).IsAvailable, Is.False);
    }

    [Test]
    public void PolicyAccepted_InnerWithoutAvailabilityCapabilityIsAvailable()
    {
        var gate = new PolicyGatedAlertDisplay(Substitute.For<IAlertDisplay>(), () => true);

        Assert.That(gate.IsAvailable, Is.True);
    }

    [Test]
    public void AcceptanceIsReadOnEveryCall()
    {
        var accepted = false;
        var inner = Substitute.For<IAlertDisplay>();
        var gate = new PolicyGatedAlertDisplay(inner, () => accepted);

        Assert.That(gate.IsAvailable, Is.False);
        accepted = true;
        Assert.That(gate.IsAvailable, Is.True);
    }
}
