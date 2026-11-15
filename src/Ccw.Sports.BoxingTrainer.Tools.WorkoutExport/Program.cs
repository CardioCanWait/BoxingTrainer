using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Services;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Planning;

// Developer tool: plans a matrix of workouts offline and writes one JSON review document per workout plus index.json,
// for LLM-assisted sports-science quality review. All planning, validation and scoring logic lives in Domain/Application.
var parsed = PureWorkoutBatchArguments.Parse(args);
if (parsed.ShowHelp)
{
    Console.WriteLine(PureWorkoutBatchArguments.Usage);
    return 0;
}

if (parsed.Spec is null || parsed.OutputDirectory is null)
{
    Console.Error.WriteLine(parsed.Error);
    Console.Error.WriteLine(PureWorkoutBatchArguments.Usage);
    return 2;
}

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancellation.Cancel();
};

var service = new WorkoutPlanningService(new WorkoutPlanner(), new WorkoutValidator());
try
{
    Console.WriteLine($"Planning {parsed.Spec.Count} workout(s)...");
    var export = service.Handle(new ExportWorkoutBatchQuery(parsed.Spec), cancellation.Token);
    Directory.CreateDirectory(parsed.OutputDirectory);
    foreach (var item in export.Items)
    {
        await File.WriteAllTextAsync(Path.Combine(parsed.OutputDirectory, item.FileName), item.Json, cancellation.Token);
    }

    await File.WriteAllTextAsync(Path.Combine(parsed.OutputDirectory, "index.json"), export.IndexJson, cancellation.Token);
    var invalid = export.Items.Count(i => !i.IsValid);
    Console.WriteLine($"Wrote {export.Items.Length} workout(s) to {parsed.OutputDirectory}; {invalid} with validation errors, {export.Failures.Length} could not be planned.");
    foreach (var failure in export.Failures)
    {
        Console.Error.WriteLine($"  {failure.Id}: {failure.Message}");
    }

    return invalid == 0 && export.Failures.IsEmpty ? 0 : 1;
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine("Cancelled.");
    return 130;
}
catch (IOException ex)
{
    Console.Error.WriteLine($"Cannot write the output: {ex.Message}");
    return 3;
}
