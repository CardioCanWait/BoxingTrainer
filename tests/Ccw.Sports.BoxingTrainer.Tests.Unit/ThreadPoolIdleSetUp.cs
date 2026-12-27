using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit;

/// <summary>Prepares <see cref="ThreadPoolIdle"/> before any test of the assembly starts work of its own.</summary>
[SetUpFixture]
public sealed class ThreadPoolIdleSetUp
{
    [OneTimeSetUp]
    public void MeasureHostWorkers() => ThreadPoolIdle.MeasureHostWorkers();
}
