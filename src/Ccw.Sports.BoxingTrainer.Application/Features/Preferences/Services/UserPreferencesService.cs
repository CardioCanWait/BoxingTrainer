using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;

/// <summary>
/// The app's way of reading and changing the user's standing training preferences (sports, mode, equipment, excluded techniques). Reads fall back
/// to <see cref="UserPreferences.Default"/> when nothing was saved yet, so callers never deal with "no preferences". Writes from every screen run one after
/// another in the order they were asked for, and a read waits for the writes asked for before it, so no screen overwrites or shows an outdated choice.
/// Storage problems (<see cref="UserDataStoreException"/>) are not swallowed: the caller decides how to tell the user. Persistence is the <see cref="IUserPreferencesPort"/>.
/// </summary>
public sealed class UserPreferencesService(IUserPreferencesPort store)
{
    private readonly Lock _gate = new();
    private Task _lastWrite = Task.CompletedTask;

    /// <summary>Returns the saved preferences, or the defaults when none were saved.</summary>
    /// <exception cref="UserDataStoreException">The stored preferences cannot be read.</exception>
    public async Task<UserPreferences> Handle(GetUserPreferencesQuery query, CancellationToken ct = default)
    {
        Task pending;
        lock (_gate)
        {
            pending = _lastWrite;
        }

        // A failed write is reported to whoever asked for it; the read only has to come after it.
        await pending.WaitAsync(ct).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        ct.ThrowIfCancellationRequested();
        return await ReadAsync(ct).ConfigureAwait(false);
    }

    /// <summary>Stores the preferences, replacing the previous ones.</summary>
    /// <exception cref="UserDataStoreException">The preferences cannot be stored.</exception>
    public Task Handle(SaveUserPreferencesCommand command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        return Enqueue(() => store.SaveAsync(command.Preferences, ct));
    }

    /// <summary>Applies a change to the stored preferences.</summary>
    /// <exception cref="UserDataStoreException">The preferences cannot be read or stored.</exception>
    public Task Handle(ChangeUserPreferencesCommand command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        return Enqueue(async () =>
        {
            var current = await ReadAsync(ct).ConfigureAwait(false);
            await store.SaveAsync(command.Change(current), ct).ConfigureAwait(false);
        });
    }

    /// <summary>Stores the sports the user trains, keeping the other preferences.</summary>
    /// <exception cref="UserDataStoreException">The preferences cannot be read or stored.</exception>
    public Task Handle(SetSportsCommand command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        return Handle(new ChangeUserPreferencesCommand(current => current.WithSports(command.Sports)), ct);
    }

    private async Task<UserPreferences> ReadAsync(CancellationToken ct) =>
        await store.LoadAsync(ct).ConfigureAwait(false) ?? UserPreferences.Default;

    private Task Enqueue(Func<Task> write)
    {
        lock (_gate)
        {
            return _lastWrite = RunAfterAsync(_lastWrite, write);
        }
    }

    private static async Task RunAfterAsync(Task previous, Func<Task> write)
    {
        await previous.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await write().ConfigureAwait(false);
    }
}
