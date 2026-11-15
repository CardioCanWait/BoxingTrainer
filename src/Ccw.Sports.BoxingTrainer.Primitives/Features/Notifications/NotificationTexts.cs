namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Notifications;

/// <summary>
/// Supplies localized notification channel and sample-rule copy at the moment it is needed.
/// The MAUI composition layer builds this value from current resources so language changes do not require rebuilding services.
/// </summary>
/// <param name="ChannelName">User-visible operating-system notification channel name.</param>
/// <param name="ChannelDescription">User-visible explanation of notifications in the channel.</param>
/// <param name="SampleTitle">Title for the sample notification rule.</param>
/// <param name="SampleBody">Body for the sample notification rule.</param>
public sealed record NotificationTexts(string ChannelName, string ChannelDescription, string SampleTitle, string SampleBody);
