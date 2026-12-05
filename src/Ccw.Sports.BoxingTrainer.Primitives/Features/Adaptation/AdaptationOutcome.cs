using Ccw.Sports.BoxingTrainer.Domain.Adaptation;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Adaptation;

/// <summary>
/// Result of applying one session's feedback: the new <see cref="Profile"/>, how far the pace moved from the pace the session finished with and how far the
/// combination length step moved (both negative when lowered).
/// </summary>
public sealed record AdaptationOutcome(AdaptationProfile Profile, int PaceChange, int ComboLengthChange);
