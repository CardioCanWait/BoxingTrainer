using Ccw.Boxing.BoxingTrainer.Domain.Adaptation;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Adaptation;

/// <summary>Result of applying one session's feedback: the new <see cref="Profile"/> and how far each dial actually moved (new minus old, so negative means lowered).</summary>
public sealed record AdaptationOutcome(AdaptationProfile Profile, double IntensityChange, double PaceChange, double ComplexityChange);
