using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

/// <summary>
/// Stable wire names of the workout-plan enums for schema version 1. Each name is fixed here, not derived from the C#
/// member name, so renaming an enum member never silently changes the file format. Unknown or missing names on read
/// raise <see cref="WorkoutPlanJsonException"/> with <see cref="WorkoutPlanJsonError.InvalidContent"/>; a value
/// without a wire name on write is a programming error and raises <see cref="InvalidOperationException"/>.
/// </summary>
internal static class PureWorkoutPlanWireNames
{
    public static string ToWire(CombatSport value) => value switch
    {
        CombatSport.Boxing => "boxing",
        CombatSport.Kickboxing => "kickboxing",
        CombatSport.MuayThai => "muayThai",
        _ => throw Unmapped(value),
    };

    public static CombatSport ParseSport(string? wire) => wire switch
    {
        "boxing" => CombatSport.Boxing,
        "kickboxing" => CombatSport.Kickboxing,
        "muayThai" => CombatSport.MuayThai,
        _ => throw Unknown(nameof(WorkoutDtoV1.Sport), wire),
    };

    public static string ToWire(WorkoutObjective value) => value switch
    {
        WorkoutObjective.Technique => "technique",
        WorkoutObjective.SpeedAndPower => "speedAndPower",
        WorkoutObjective.AerobicConditioning => "aerobicConditioning",
        WorkoutObjective.HighIntensityIntervalTraining => "highIntensityIntervalTraining",
        _ => throw Unmapped(value),
    };

    /// <summary>The focus name a published workout file carries: the one apps released before the focus rename read too.</summary>
    public static string ToPublishedWire(WorkoutObjective value) => value switch
    {
        WorkoutObjective.SpeedAndPower => "speedAndExplosiveness",
        WorkoutObjective.HighIntensityIntervalTraining => "highIntensityConditioning",
        _ => ToWire(value),
    };

    public static WorkoutObjective ParseObjective(string? wire, string field) => wire switch
    {
        "technique" => WorkoutObjective.Technique,
        "coordination" or "fightOriented" => WorkoutObjective.Technique,
        "speedAndExplosiveness" or "power" => WorkoutObjective.SpeedAndPower,
        "aerobicConditioning" => WorkoutObjective.AerobicConditioning,
        "mixedConditioning" => WorkoutObjective.AerobicConditioning,
        "highIntensityConditioning" => WorkoutObjective.HighIntensityIntervalTraining,
        "speedAndPower" => WorkoutObjective.SpeedAndPower,
        "highIntensityIntervalTraining" => WorkoutObjective.HighIntensityIntervalTraining,
        _ => throw Unknown(field, wire),
    };

    public static string ToWire(SkillLevel value) => value switch
    {
        SkillLevel.Beginner => "beginner",
        SkillLevel.Intermediate => "intermediate",
        SkillLevel.Advanced => "advanced",
        _ => throw Unmapped(value),
    };

    public static SkillLevel ParseSkillLevel(string? wire) => wire switch
    {
        "beginner" => SkillLevel.Beginner,
        "intermediate" => SkillLevel.Intermediate,
        "advanced" => SkillLevel.Advanced,
        _ => throw Unknown(nameof(WorkoutDtoV1.SkillLevel), wire),
    };

    public static string ToWire(TrainingMode value) => value switch
    {
        TrainingMode.HeavyBag => "heavyBag",
        TrainingMode.Shadowboxing => "shadowboxing",
        _ => throw Unmapped(value),
    };

    public static TrainingMode ParseTrainingMode(string? wire) => wire switch
    {
        "heavyBag" => TrainingMode.HeavyBag,
        "shadowboxing" => TrainingMode.Shadowboxing,
        _ => throw Unknown(nameof(WorkoutDtoV1.TrainingMode), wire),
    };

    public static string ToWire(DrillExecutionMode value) => value switch
    {
        DrillExecutionMode.IndividualCommands => "individualCommands",
        DrillExecutionMode.ContinuousSequence => "continuousSequence",
        DrillExecutionMode.CoachPacedRepetition => "coachPacedRepetition",
        DrillExecutionMode.TimedSelfPacedRepetition => "timedSelfPacedRepetition",
        DrillExecutionMode.Conditioning => "conditioning",
        DrillExecutionMode.CalledCombination => "calledCombination",
        _ => throw Unmapped(value),
    };

    public static DrillExecutionMode ParseExecutionMode(string? wire) => wire switch
    {
        "individualCommands" => DrillExecutionMode.IndividualCommands,
        "continuousSequence" => DrillExecutionMode.ContinuousSequence,
        "coachPacedRepetition" => DrillExecutionMode.CoachPacedRepetition,
        "timedSelfPacedRepetition" => DrillExecutionMode.TimedSelfPacedRepetition,
        "conditioning" => DrillExecutionMode.Conditioning,
        "calledCombination" => DrillExecutionMode.CalledCombination,
        _ => throw Unknown(nameof(DrillDtoV1.ExecutionMode), wire),
    };

    public static string ToWire(TechniqueCategory value) => value switch
    {
        TechniqueCategory.Punch => "punch",
        TechniqueCategory.Kick => "kick",
        TechniqueCategory.Knee => "knee",
        TechniqueCategory.Elbow => "elbow",
        TechniqueCategory.Defense => "defense",
        TechniqueCategory.Footwork => "footwork",
        TechniqueCategory.Conditioning => "conditioning",
        TechniqueCategory.WarmUp => "warmUp",
        TechniqueCategory.CoolDown => "coolDown",
        _ => throw Unmapped(value),
    };

    public static TechniqueCategory ParseCategory(string? wire) => wire switch
    {
        "punch" => TechniqueCategory.Punch,
        "kick" => TechniqueCategory.Kick,
        "knee" => TechniqueCategory.Knee,
        "elbow" => TechniqueCategory.Elbow,
        "defense" => TechniqueCategory.Defense,
        "footwork" => TechniqueCategory.Footwork,
        "conditioning" => TechniqueCategory.Conditioning,
        "warmUp" => TechniqueCategory.WarmUp,
        "coolDown" => TechniqueCategory.CoolDown,
        _ => throw Unknown(nameof(TechniqueDtoV1.Category), wire),
    };

    public static string ToWire(StanceLimb value) => value switch
    {
        StanceLimb.None => "none",
        StanceLimb.LeadHand => "leadHand",
        StanceLimb.RearHand => "rearHand",
        StanceLimb.LeadLeg => "leadLeg",
        StanceLimb.RearLeg => "rearLeg",
        _ => throw Unmapped(value),
    };

    public static StanceLimb ParseLimb(string? wire) => wire switch
    {
        "none" => StanceLimb.None,
        "leadHand" => StanceLimb.LeadHand,
        "rearHand" => StanceLimb.RearHand,
        "leadLeg" => StanceLimb.LeadLeg,
        "rearLeg" => StanceLimb.RearLeg,
        _ => throw Unknown(nameof(TechniqueDtoV1.Limb), wire),
    };

    public static string ToWire(TargetLevel value) => value switch
    {
        TargetLevel.None => "none",
        TargetLevel.Low => "low",
        TargetLevel.Middle => "middle",
        TargetLevel.High => "high",
        _ => throw Unmapped(value),
    };

    public static TargetLevel ParseTargetLevel(string? wire) => wire switch
    {
        "none" => TargetLevel.None,
        "low" => TargetLevel.Low,
        "middle" => TargetLevel.Middle,
        "high" => TargetLevel.High,
        _ => throw Unknown(nameof(TechniqueDtoV1.TargetLevel), wire),
    };

    private static InvalidOperationException Unmapped<T>(T value) where T : struct, Enum =>
        new($"{typeof(T).Name} value '{value}' has no wire name in schema version 1.");

    private static WorkoutPlanJsonException Unknown(string field, string? wire) =>
        new(
            WorkoutPlanJsonError.InvalidContent,
            wire is null ? $"'{field}' is required." : $"'{field}' has unknown value '{wire}'.");
}
