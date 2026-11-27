using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;

/// <summary>The in-memory preferences with a way to hold back the next read or write, to put overlapping screen actions in a chosen order.</summary>
internal sealed class GatedUserPreferencesPort(InMemoryUserPreferencesPort inner) : IUserPreferencesPort
{
    private TaskCompletionSource? _load;
    private TaskCompletionSource? _save;

    public TaskCompletionSource HoldNextLoad() => _load = new TaskCompletionSource();

    public TaskCompletionSource HoldNextSave() => _save = new TaskCompletionSource();

    public async Task<UserPreferences?> LoadAsync(CancellationToken cancellationToken = default)
    {
        // The answer is taken before the wait, as a slow read returns what was stored when it started.
        var stored = await inner.LoadAsync(cancellationToken);
        if (Interlocked.Exchange(ref _load, null) is { } gate)
        {
            await gate.Task;
        }

        return stored;
    }

    public async Task SaveAsync(UserPreferences preferences, CancellationToken cancellationToken = default)
    {
        if (Interlocked.Exchange(ref _save, null) is { } gate)
        {
            await gate.Task;
        }

        await inner.SaveAsync(preferences, cancellationToken);
    }
}
