using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Queries;
using Ccw.Sports.BoxingTrainer.Domain.Adaptation;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Adaptation;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Services;

/// <summary>
/// The app's way of learning from post-workout feedback: looks up the finished session the feedback is about (for the pace it finished with), applies it to the
/// stored <see cref="AdaptationProfile"/> through <see cref="PureAdaptationEngine"/> and stores the result, which workouts started or built afterwards read.
/// The read-modify-write is serialised, so two quick submissions never lose an update, and feedback for a session that was already applied changes nothing.
/// Feedback is only accepted for the newest <see cref="AdaptationProfile.MaxRememberedFeedbackEntries"/> sessions, which guarantees that every applied session
/// is still remembered by the profile while it can be submitted again (replaying an old session can never be applied twice). Reads fall back to
/// <see cref="AdaptationProfile.Starter"/> for a new user. Storage problems (<see cref="UserDataStoreException"/>) propagate to the caller of the feedback operations,
/// while reading the settings for a workout falls back to the starter profile.
/// Persistence is the <see cref="ITrainingProfilePort"/> and the <see cref="IWorkoutHistoryPort"/>. Register as a singleton: it owns the lock.
/// </summary>
public sealed class FeedbackAdaptationService(ITrainingProfilePort profileStore, IWorkoutHistoryPort history)
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>
    /// Returns the settings to build and start workouts with: the stored profile, or the starter profile when none was stored or the stored one cannot be read,
    /// so unreadable settings never keep the athlete from training.
    /// </summary>
    public async Task<AdaptationProfile> Handle(GetAdaptationProfileQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        try
        {
            return await profileStore.LoadAsync(ct).ConfigureAwait(false) ?? AdaptationProfile.Starter;
        }
        catch (UserDataStoreException)
        {
            return AdaptationProfile.Starter;
        }
    }

    /// <summary>Returns what answers about the given session would be applied to.</summary>
    /// <exception cref="DomainValidationException">The session is not in the history or is older than the newest <see cref="AdaptationProfile.MaxRememberedFeedbackEntries"/> sessions.</exception>
    /// <exception cref="UserDataStoreException">The history or the profile cannot be read.</exception>
    public async Task<FeedbackBaseline> Handle(GetFeedbackBaselineQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var entry = await FindRecentAsync(query.HistoryEntryId, ct).ConfigureAwait(false);
        var profile = await profileStore.LoadAsync(ct).ConfigureAwait(false) ?? AdaptationProfile.Starter;
        return new FeedbackBaseline(FinishedPace(entry) ?? profile.PacePercent, profile.ComboLengthStep);
    }

    private async Task<WorkoutHistoryEntry> FindRecentAsync(string historyEntryId, CancellationToken ct)
    {
        var entries = await history.ListAsync(ct).ConfigureAwait(false);
        return entries.Take(AdaptationProfile.MaxRememberedFeedbackEntries).FirstOrDefault(e => string.Equals(e.Id, historyEntryId, StringComparison.Ordinal))
            ?? throw new DomainValidationException(
                $"No recent recorded workout with id '{historyEntryId}' to attach feedback to (unknown, or older than the newest {AdaptationProfile.MaxRememberedFeedbackEntries}).");
    }

    private static int? FinishedPace(WorkoutHistoryEntry entry) => entry.FinalPacePercent ?? entry.PaceAdjustments.LastOrDefault()?.PacePercent;

    /// <summary>Applies the feedback and returns what changed; nothing changes when this session's feedback was already applied.</summary>
    /// <exception cref="DomainValidationException">The feedback refers to a session that is not in the history or is older than the newest <see cref="AdaptationProfile.MaxRememberedFeedbackEntries"/> sessions.</exception>
    /// <exception cref="UserDataStoreException">The history or the profile cannot be read or stored.</exception>
    public async Task<AdaptationOutcome> Handle(SubmitWorkoutFeedbackCommand command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var feedback = command.Feedback ?? throw new ArgumentException("The command has no feedback.", nameof(command));
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var entry = await FindRecentAsync(feedback.HistoryEntryId, ct).ConfigureAwait(false);
            var profile = await profileStore.LoadAsync(ct).ConfigureAwait(false) ?? AdaptationProfile.Starter;
            var outcome = PureAdaptationEngine.Apply(profile, feedback, FinishedPace(entry));
            if (!ReferenceEquals(outcome.Profile, profile))
            {
                await profileStore.SaveAsync(outcome.Profile, ct).ConfigureAwait(false);
            }

            return outcome;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Stores the selected starting pace while keeping combination preferences and feedback history intact.</summary>
    public async Task Handle(SetStartingPaceCommand command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentOutOfRangeException.ThrowIfLessThan(command.PacePercent, AdaptationProfile.MinPacePercent);
        var pace = command.PacePercent;
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var profile = await profileStore.LoadAsync(ct).ConfigureAwait(false) ?? AdaptationProfile.Starter;
            await profileStore.SaveAsync(new AdaptationProfile(pace, profile.ComboLengthStep, profile.AppliedFeedbackEntryIds), ct).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }
}
