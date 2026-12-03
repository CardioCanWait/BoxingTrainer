namespace Ccw.Sports.BoxingTrainer.Domain.Audio;

/// <summary>
/// How a line is delivered. The same words are recorded once per tone a workout needs them in; which one is spoken depends on the line and the part of the training
/// (see the tone table in Primitives). An <see cref="AudioFragmentKey"/> carries the tone, and <see cref="AudioManifest"/> falls back to another recording of the same
/// line when a voice pack lacks it.
/// </summary>
public enum VoiceTone
{
    /// <summary>Soft, quiet and relaxing: lead-in, warm-up, rests, cool-down.</summary>
    Calm = 1,

    /// <summary>Supportive and positive, never tense or angry: time calls and encouragement during rounds.</summary>
    Motivating = 2,

    /// <summary>A shouted call during rounds.</summary>
    Command = 3,
}
