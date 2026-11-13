using Ccw.Boxing.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Boxing.BoxingTrainer.Application.Features.Execution;
using Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Infrastructure;
using Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Services;
using Ccw.Boxing.BoxingTrainer.Domain.Audio;
using Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.UserData;
using Ccw.Boxing.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>
/// Wires a <see cref="WorkoutExecutionService"/> to the real audio scheduler, a <see cref="MockAudioPlayer"/> and one
/// <see cref="VirtualAudioClock"/> so a whole workout runs deterministically. Every fragment of the voice pack lasts
/// 400 ms. <see cref="Pump"/> moves virtual time in small steps and lets the asynchronous continuations settle between steps.
/// </summary>
internal sealed class ExecutionTestRig
{
    private WorkoutDrillService? _drills;

    public ExecutionTestRig(params string[] techniquesMissingFromVoicePack)
    {
        Clock = new VirtualAudioClock();
        var keys = PureAudioVocabulary.FixedKeys()
            .Concat(new[] { "jab", "cross", "rear-low-kick" }.Except(techniquesMissingFromVoicePack).Select(n => new AudioFragmentKey(AudioFragmentCategory.Technique, n)));
        var manifest = new AudioManifest("test-voice", "en-US", keys.Select(k => KeyValuePair.Create(k, new AudioFragmentTiming(TimeSpan.FromMilliseconds(400)))));
        Player = new MockAudioPlayer(manifest, Clock);
        var manifests = Substitute.For<IAudioManifestPort>();
        manifests.GetManifestAsync(Arg.Any<CancellationToken>()).Returns(_ => ValueTask.FromResult(manifest));
        Audio = new AudioInstructionService(Player, manifests, Clock);
        History = new FailableHistoryPort();
        Checkpoints = new InMemoryCheckpointPort();
        Registry = new ActiveWorkoutRegistry();
        var registry = Registry;
        AudioSession = new RecordingAudioSession();
        Engine = new WorkoutExecutionService(Audio, History, Checkpoints, registry, Clock, AudioSession);
        Control = new WorkoutPlaybackControlService(registry);
        Stop = new WorkoutStopService(registry);
        Recovery = new WorkoutRecoveryService(Checkpoints);
        Engine.SnapshotChanged += (_, s) => Snapshots.Add(s);
    }

    public VirtualAudioClock Clock { get; }

    public RecordingAudioSession AudioSession { get; }

    public WorkoutPlaybackControlService Control { get; }

    public ActiveWorkoutRegistry Registry { get; }

    /// <summary>Skip-drill control; created on first use.</summary>
    public WorkoutDrillService Drills => _drills ??= new WorkoutDrillService(Registry);

    public WorkoutStopService Stop { get; }

    public WorkoutRecoveryService Recovery { get; }

    public MockAudioPlayer Player { get; }

    public AudioInstructionService Audio { get; }

    public WorkoutExecutionService Engine { get; }

    public FailableHistoryPort History { get; }

    public InMemoryCheckpointPort Checkpoints { get; }

    public List<WorkoutExecutionSnapshot> Snapshots { get; } = [];

    /// <summary>Advances virtual time by <paramref name="span"/> in steps (100 ms unless given), letting continuations run after each step.</summary>
    public async Task Pump(TimeSpan span, TimeSpan? stepSize = null)
    {
        var step = stepSize ?? TimeSpan.FromMilliseconds(100);
        for (var done = TimeSpan.Zero; done < span; done += step)
        {
            Clock.Advance(step);
            await Settle();
        }
    }

    /// <summary>Pumps until <paramref name="task"/> completes, at most <paramref name="limit"/> of virtual time.</summary>
    public async Task<T> PumpUntilDone<T>(Task<T> task, TimeSpan limit)
    {
        for (var done = TimeSpan.Zero; !task.IsCompleted && done < limit; done += TimeSpan.FromMilliseconds(100))
        {
            await Pump(TimeSpan.FromMilliseconds(100));
        }

        return await task.WaitAsync(TimeSpan.FromSeconds(5));
    }

    public static async Task Settle()
    {
        for (var i = 0; i < 3; i++)
        {
            await Task.Delay(1);
            await Task.Yield();
        }
    }

    public IEnumerable<MockAudioPlayer.PlayedFragment> Plays(string name) => Player.Plays.Where(p => p.Key.Name == name);
}

/// <summary>Counts how often a workout began and ended the platform audio session, and can be told to refuse.</summary>
internal sealed class RecordingAudioSession : IAudioSessionPort
{
    public int Begins { get; private set; }

    public int Ends { get; private set; }

    public bool FailBegin { get; set; }

    public Task BeginAsync(CancellationToken cancellationToken)
    {
        Begins++;
        return FailBegin ? Task.FromException(new InvalidOperationException("session refused")) : Task.CompletedTask;
    }

    public Task EndAsync(CancellationToken cancellationToken)
    {
        Ends++;
        return Task.CompletedTask;
    }
}
