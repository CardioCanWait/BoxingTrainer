using Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Widgets;

/// <summary>Pins that a launcher's "widget added" callback confirms only the pin request it belongs to, even when a newer request started before the callback arrived.</summary>
[TestFixture]
public sealed class PendingPinRequestsTests
{
    [Test]
    public async Task ACallbackCompletesOnlyItsOwnRequest()
    {
        var requests = new PendingPinRequests();
        var first = requests.Begin();
        var second = requests.Begin();

        Assert.That(requests.Complete(first.Token), Is.True);

        Assert.That(await first.Result, Is.True);
        Assert.That(second.Result.IsCompleted, Is.False, "a callback for widget A must not confirm widget B");
    }

    [Test]
    public async Task ALateCallbackForAnOlderRequestNeverConfirmsTheNewerOne()
    {
        var requests = new PendingPinRequests();
        var older = requests.Begin();
        var newer = requests.Begin();
        requests.Forget(older.Token);

        Assert.That(requests.Complete(older.Token), Is.False, "the older request was given up");
        Assert.That(newer.Result.IsCompleted, Is.False);
        Assert.That(requests.Complete(newer.Token), Is.True);
        Assert.That(await newer.Result, Is.True);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("unknown-token")]
    public void ACallbackWithoutAKnownTokenCompletesNothing(string? token)
    {
        var requests = new PendingPinRequests();
        var pending = requests.Begin();

        Assert.That(requests.Complete(token), Is.False);
        Assert.That(pending.Result.IsCompleted, Is.False);
    }

    [Test]
    public void ACallbackCountsOnlyOnce()
    {
        var requests = new PendingPinRequests();
        var pending = requests.Begin();

        Assert.That(requests.Complete(pending.Token), Is.True);
        Assert.That(requests.Complete(pending.Token), Is.False);
    }

    [Test]
    public void EveryRequestGetsItsOwnToken()
    {
        var requests = new PendingPinRequests();

        Assert.That(requests.Begin().Token, Is.Not.EqualTo(requests.Begin().Token));
    }
}
