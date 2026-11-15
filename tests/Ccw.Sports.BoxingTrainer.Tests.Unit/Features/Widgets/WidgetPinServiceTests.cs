using Ccw.Sports.BoxingTrainer.Application.Features.Widgets.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Widgets.Services;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Widgets;

/// <summary>Pins what the widgets page's Add button relies on: support is passed through from the platform, only declared widget kinds reach it, and its answer is returned unchanged.</summary>
[TestFixture]
public sealed class WidgetPinServiceTests
{
    private sealed class FakePin(bool supported, bool accepts) : IWidgetPinPort
    {
        public List<string> Requested { get; } = [];

        public bool IsSupported => supported;

        public Task<bool> RequestPinAsync(string widgetKind, CancellationToken cancellationToken = default)
        {
            Requested.Add(widgetKind);
            return Task.FromResult(accepts);
        }
    }

    [TestCase(true)]
    [TestCase(false)]
    public void CanPin_FollowsThePlatform(bool supported) =>
        Assert.That(new WidgetPinService(new FakePin(supported, true)).CanPin, Is.EqualTo(supported));

    [Test]
    public async Task RequestPin_ForwardsADeclaredKindAndReturnsTheAnswer()
    {
        var pin = new FakePin(supported: true, accepts: true);

        var result = await new WidgetPinService(pin).Handle(new RequestWidgetPinCommand(WidgetKinds.SampleWidget));

        Assert.That(result, Is.True);
        Assert.That(pin.Requested, Is.EqualTo(new[] { WidgetKinds.SampleWidget }));
    }

    [Test]
    public async Task RequestPin_ReturnsFalseWhenThePlatformDeclines()
    {
        var result = await new WidgetPinService(new FakePin(supported: true, accepts: false)).Handle(new RequestWidgetPinCommand(WidgetKinds.SampleWidget));

        Assert.That(result, Is.False);
    }

    [Test]
    public async Task RequestPin_NeverReachesThePlatformForAnUnknownKindOrWhenUnsupported()
    {
        var unknown = new FakePin(supported: true, accepts: true);
        var unsupported = new FakePin(supported: false, accepts: true);

        var first = await new WidgetPinService(unknown).Handle(new RequestWidgetPinCommand("NoSuchWidget"));
        var second = await new WidgetPinService(unsupported).Handle(new RequestWidgetPinCommand(WidgetKinds.SampleWidget));

        Assert.That(first, Is.False);
        Assert.That(second, Is.False);
        Assert.That(unknown.Requested, Is.Empty);
        Assert.That(unsupported.Requested, Is.Empty);
    }
}
