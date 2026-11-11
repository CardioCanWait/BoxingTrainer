using System.Globalization;
using Ccw.Boxing.BoxingTrainer.Application.Features.Review.Queries;
using Ccw.Foundation.Abstractions;

namespace Ccw.Boxing.BoxingTrainer.Application.Features.Review.Services;

/// <summary>
/// Determines whether the app should present a review prompt to the user at this point in time.
/// Encapsulates the eligibility gates: minimum open count, minimum age since first open, and
/// cooldown period after a previous prompt. Registered as a singleton and injected wherever the
/// app decides to trigger a review prompt — typically a coordinator or screen view model.
/// Generated apps are expected to call <see cref="Handle"/> at an appropriate moment (e.g. after
/// a successful user action) and present the prompt only when it returns <c>true</c>.
/// </summary>
public sealed class AppReviewEligibilityService(ISettings settings, IClock clock)
{
    public bool Handle(ShouldPromptReviewQuery query)
    {
        if (settings.GetInt(AppReviewKeys.OpenCountKey, 0) < AppReviewKeys.MinOpenCount)
            return false;

        var firstOpenRaw = settings.GetString(AppReviewKeys.FirstOpenUtcKey, string.Empty);
        if (!DateTimeOffset.TryParseExact(firstOpenRaw, "O", CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out var firstOpen))
            return false;

        if ((clock.UtcNow - firstOpen).TotalDays < AppReviewKeys.MinDaysSinceFirstOpen)
            return false;

        var cooldownRaw = settings.GetString(AppReviewKeys.CooldownUntilUtcKey, string.Empty);
        if (DateTimeOffset.TryParseExact(cooldownRaw, "O", CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out var cooldownUntil))
        {
            if (clock.UtcNow < cooldownUntil)
                return false;
        }

        return true;
    }
}
