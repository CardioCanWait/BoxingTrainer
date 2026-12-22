using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;

[assembly: ContinuesOnThreadPool]

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Support;

/// <summary>
/// Makes the asynchronous code of every test continue on the thread pool, as it does in the app. The context NUnit installs runs a posted
/// continuation at once, inside the call that posted it. That breaks <see cref="SemaphoreSlim"/>: a release nested in another one is lost, and the
/// next wait never ends. NUnit's own wrapper stays around it, so an exception in an <c>async void</c> method still fails the test.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class ContinuesOnThreadPoolAttribute : TestActionAttribute
{
    /// <inheritdoc />
    public override ActionTargets Targets => ActionTargets.Test;

    /// <inheritdoc />
    public override void BeforeTest(ITest test) =>
        SynchronizationContext.SetSynchronizationContext(SafeSynchronizationContext.Create(new SynchronizationContext(), TestExecutionContext.CurrentContext));
}
