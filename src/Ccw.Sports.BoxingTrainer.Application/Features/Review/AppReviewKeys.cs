namespace Ccw.Sports.BoxingTrainer.Application.Features.Review;

public static class AppReviewKeys
{
    public const string OpenCountKey        = "review_open_count";
    public const string FirstOpenUtcKey     = "review_first_open_utc";
    public const string CooldownUntilUtcKey = "review_cooldown_until_utc";

    public const int MinOpenCount          = 5;
    public const int MinDaysSinceFirstOpen = 3;
    public const int RatedCooldownDays     = 180;
    public const int LaterCooldownDays     = 14;
}
