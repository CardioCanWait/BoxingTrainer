using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Raises the app task removal signal on demand so execution shutdown can be tested without an Android runtime.</summary>
internal sealed class RecordingAppTaskRemovalPort : IAppTaskRemovalPort
{
    private Func<Task>? _taskRemoved;

    public event Func<Task>? TaskRemoved
    {
        add => _taskRemoved += value;
        remove => _taskRemoved -= value;
    }

    public int SubscriberCount => _taskRemoved?.GetInvocationList().Length ?? 0;

    public Task RemoveTaskAsync()
    {
        var handlers = _taskRemoved?.GetInvocationList().Cast<Func<Task>>().ToArray() ?? [];
        return Task.WhenAll(handlers.Select(InvokeAsync));

        static async Task InvokeAsync(Func<Task> handler) => await handler();
    }
}
