using Ccw.Sports.BoxingTrainer.Domain.UserData;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;

/// <summary>
/// Changes part of the stored training preferences: <paramref name="Change"/> receives the current ones and returns the ones to store, with no other write in
/// between. Handled by <c>UserPreferencesService</c>.
/// </summary>
public sealed record ChangeUserPreferencesCommand(Func<UserPreferences, UserPreferences> Change);
