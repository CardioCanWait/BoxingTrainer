namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Adaptation;

/// <summary>How the next workout compares with the one just answered about, as the feedback page tells it.</summary>
public enum NextWorkoutChange
{
    /// <summary>Neither the pace nor the combinations change.</summary>
    Same,

    /// <summary>Faster commands or longer combinations, and neither gets easier.</summary>
    Harder,

    /// <summary>Slower commands or shorter combinations, and neither gets harder.</summary>
    Easier,

    /// <summary>Faster commands with shorter combinations.</summary>
    FasterWithSimplerCombinations,

    /// <summary>Slower commands with longer combinations.</summary>
    SlowerWithMoreComplexCombinations,
}
