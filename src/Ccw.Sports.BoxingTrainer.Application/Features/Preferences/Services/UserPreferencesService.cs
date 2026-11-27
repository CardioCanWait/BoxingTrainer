using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;

/// <summary>
/// The app's way of reading and changing the user's standing training preferences (sports, mode, equipment, excluded techniques). Reads fall back
/// to <see cref="UserPreferences.Default"/> when nothing was saved yet, so callers never deal with "no preferences". Storage problems
/// (<see cref="UserDataStoreException"/>) are not swallowed: the caller decides how to tell the user. Persistence is the <see cref="IUserPreferencesPort"/>.
/// </summary>
public sealed class UserPreferencesService(IUserPreferencesPort store)
{
    /// <summary>Returns the saved preferences, or the defaults when none were saved.</summary>
    /// <exception cref="UserDataStoreException">The stored preferences cannot be read.</exception>
    public async Task<UserPreferences> Handle(GetUserPreferencesQuery query, CancellationToken ct = default) =>
        await store.LoadAsync(ct).ConfigureAwait(false) ?? UserPreferences.Default;

    /// <summary>Stores the preferences, replacing the previous ones.</summary>
    /// <exception cref="UserDataStoreException">The preferences cannot be stored.</exception>
    public Task Handle(SaveUserPreferencesCommand command, CancellationToken ct = default) =>
        store.SaveAsync(command.Preferences, ct);

    /// <summary>Stores the sports the user trains, keeping the other preferences.</summary>
    /// <exception cref="UserDataStoreException">The preferences cannot be read or stored.</exception>
    public async Task Handle(SetSportsCommand command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var current = await Handle(new GetUserPreferencesQuery(), ct).ConfigureAwait(false);
        await store.SaveAsync(current.WithSports(command.Sports), ct).ConfigureAwait(false);
    }
}
