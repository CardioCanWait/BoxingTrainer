using Ccw.Boxing.BoxingTrainer.Domain.Planning;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Catalog;

/// <summary>
/// A named, ready-to-plan workout shape in the template catalog: objective, skill level, round structure and intensity but neither sport nor training mode,
/// which come from the user's preferences when the template is planned. The id is stable and doubles as the key of the template's localized name and description.
/// </summary>
/// <param name="Id">Stable template id (also the plan id prefix).</param>
/// <param name="Group">Catalog section the template is listed under.</param>
/// <param name="Objective">Training objective the planner builds the workout for.</param>
/// <param name="Skill">Skill level the workout is pitched at.</param>
/// <param name="Strategy">How the planner distributes techniques over the rounds.</param>
/// <param name="RoundCount">Number of main rounds.</param>
/// <param name="RoundDuration">Length of one round.</param>
/// <param name="Intensity">Intensity from 1 to 10.</param>
public sealed record WorkoutTemplate(
    string Id,
    TemplateGroup Group,
    WorkoutObjective Objective,
    SkillLevel Skill,
    ProgressionStrategy Strategy,
    int RoundCount,
    TimeSpan RoundDuration,
    int Intensity);
