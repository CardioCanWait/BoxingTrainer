using System.Globalization;
using Ccw.Boxing.BoxingTrainer.Application.Features.Review.Commands;
using Ccw.Foundation.Abstractions;

namespace Ccw.Boxing.BoxingTrainer.Application.Features.Review.Services;

/// <summary>
/// Records review-lifecycle events — first open, subsequent opens, user rated, user deferred —
/// into persistent settings so that <see cref="AppReviewEligibilityService"/> can evaluate
/// the eligibility gates on the next prompt opportunity. Generated apps should call
/// <see cref="Handle(RecordOpenCommand)"/> on each app launch and the appropriate rated/later
/// overload after the user responds to the review prompt.
/// </summary>
public sealed class AppReviewRecordingService(ISettings settings, IClock clock)
{
    public void Handle(RecordOpenCommand command)
    {
        var count = settings.GetInt(AppReviewKeys.OpenCountKey, 0) + 1;
        settings.SetInt(AppReviewKeys.OpenCountKey, count);
        if (count == 1)
            settings.SetString(AppReviewKeys.FirstOpenUtcKey, clock.UtcNow.ToString("O", CultureInfo.InvariantCulture));
    }

    public void Handle(RecordRatedCommand command) =>
        settings.SetString(AppReviewKeys.CooldownUntilUtcKey,
            clock.UtcNow.AddDays(AppReviewKeys.RatedCooldownDays).ToString("O", CultureInfo.InvariantCulture));

    public void Handle(RecordLaterCommand command) =>
        settings.SetString(AppReviewKeys.CooldownUntilUtcKey,
            clock.UtcNow.AddDays(AppReviewKeys.LaterCooldownDays).ToString("O", CultureInfo.InvariantCulture));
}
