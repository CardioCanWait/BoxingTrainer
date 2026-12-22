using System.Text.Json;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Services;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Planning;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

// Developer tool: plans a matrix of workouts offline and writes one JSON review document per workout plus index.json,
// for LLM-assisted sports-science quality review. All planning, validation and scoring logic lives in Domain/Application.
//
// "authored --source <dir> --out <dir>" instead builds the published workout files from the compact authored sources in <dir>.
if (args is ["authored", "--source", var sources, "--out", var workouts])
{
    try
    {
        Directory.CreateDirectory(workouts);
        foreach (var path in Directory.GetFiles(sources, "*.json").Order(StringComparer.Ordinal))
        {
            try
            {
                var source = await File.ReadAllTextAsync(path);
                var now = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                var authored = PureAuthoredWorkoutSource.Build(source, now);
                var file = Path.Combine(workouts, $"{authored.Plan.Id}-v{authored.Version}.json");
                var published = File.Exists(file) ? await File.ReadAllTextAsync(file) : null;
                await File.WriteAllTextAsync(file, PureAuthoredWorkoutSource.Publish(source, published, now));
                Console.WriteLine($"Wrote {file} ({authored.Plan.TotalDuration:hh\\:mm\\:ss})");
            }
            catch (Exception ex) when (ex is DomainValidationException or JsonException or WorkoutPlanJsonException)
            {
                Console.Error.WriteLine($"{path}: {ex.Message}");
                return 1;
            }
        }

        return 0;
    }
    catch (IOException ex)
    {
        Console.Error.WriteLine($"Cannot read the sources or write the output: {ex.Message}");
        return 3;
    }
}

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
