namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Support;

/// <summary>A <see cref="TimeProvider"/> whose current instant tests set and advance by hand.</summary>
internal sealed class MutableClock(DateTimeOffset now) : TimeProvider
{
    private DateTimeOffset _now = now;

    /// <summary>Moves the clock forward.</summary>
    public void Advance(TimeSpan by) => _now += by;

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => _now;
}
