using Ccw.Sports.BoxingTrainer.Primitives.Features.Notifications;
using Ccw.Foundation.Notifications;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Notifications;

/// <summary>
/// Provides a neutral sample rule so generated apps can exercise the shared notification pipeline before adding domain rules.
/// Its localized copy is resolved on each evaluation, and Foundation handles permission, scheduling, and fire-once delivery.
/// </summary>
public sealed class SampleNotificationRuleType(Func<NotificationTexts> textsProvider) : INotificationRuleType
{
    /// <summary>Stable persisted rule key for the StarterKit sample rule.</summary>
    public const string SampleTypeKey = "starterkit.sample";

    /// <summary>Stable id used when the sample rule is first enabled.</summary>
    public const string SampleRuleId = "starterkit-sample";

    /// <summary>The disabled persisted shape used to display or first enable the sample rule.</summary>
    public static NotificationRuleRecord DefaultRule { get; } = new(SampleRuleId, SampleTypeKey, false, "{}");

    /// <inheritdoc />
    public string TypeKey => SampleTypeKey;

    /// <inheritdoc />
    public Task<RuleEvaluation> EvaluateAsync(string parametersJson, CancellationToken cancellationToken)
    {
        var texts = textsProvider();
        return Task.FromResult(RuleEvaluation.Met(new NotificationMessage(texts.SampleTitle, texts.SampleBody, PureNotificationRoutes.Notifications)));
    }
}
