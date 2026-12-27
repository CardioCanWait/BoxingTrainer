using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Infrastructure;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Services;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>
/// Wires a <see cref="WorkoutExecutionService"/> to the real audio scheduler, a <see cref="MockAudioPlayer"/> and one
/// <see cref="VirtualAudioClock"/> so a whole workout runs deterministically. Every fragment of the voice pack lasts
/// 400 ms. <see cref="Pump"/> moves virtual time in small steps and lets the asynchronous continuations settle between steps.
/// </summary>
internal sealed class ExecutionTestRig
{
    public ExecutionTestRig(params string[] techniquesMissingFromVoicePack)
        : this(null, techniquesMissingFromVoicePack)
    {
    }

    /// <summary>Creates the rig with the workout engine reading the cue style from <paramref name="voiceCueStyle"/>.</summary>
    public ExecutionTestRig(VoiceCueStyleService? voiceCueStyle, params string[] techniquesMissingFromVoicePack)
        : this(voiceCueStyle, new Dictionary<string, int>(), techniquesMissingFromVoicePack)
    {
    }

    /// <summary>Creates the rig with a voice pack in which the fragments named in <paramref name="milliseconds"/> take that long instead of 400 ms.</summary>
    public ExecutionTestRig(IReadOnlyDictionary<string, int> milliseconds)
        : this(null, milliseconds)
    {
    }

    /// <summary>Creates the rig with a cue style source and fragments of their own lengths.</summary>
    public ExecutionTestRig(VoiceCueStyleService? voiceCueStyle, IReadOnlyDictionary<string, int> milliseconds, params string[] techniquesMissingFromVoicePack)
        : this(voiceCueStyle, null, milliseconds, techniquesMissingFromVoicePack)
    {
    }

    public ExecutionTestRig(FighterStanceService fighterStance)
        : this(null, fighterStance, new Dictionary<string, int>(), [])
    {
    }

    /// <summary>Creates the rig whose voice pack also records <paramref name="techniques"/>, each taking <paramref name="milliseconds"/>.</summary>
    public static ExecutionTestRig WithRecordings(AudioFragmentKey[] techniques, int milliseconds) =>
        new(null, null, techniques.ToDictionary(k => k.Name, _ => milliseconds), [], recorded: techniques);

    /// <summary>Creates the rig with a voice pack that records every line in every tone, so a play shows the tone the engine asked for.</summary>
    public static ExecutionTestRig WithEveryTone() => new(null, null, new Dictionary<string, int>(), [], everyTone: true);

    /// <summary>Creates a rig whose workout engine uses a saved pause between spoken commands.</summary>
    public static ExecutionTestRig WithCommandSpacing(int milliseconds)
    {
        var spacing = new CommandSpacingService(new InMemorySettings());
        spacing.Handle(new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands.SaveCommandSpacingCommand(milliseconds));
        return new(null, null, new Dictionary<string, int>(), [], commandSpacing: spacing);
    }

    /// <summary>Creates a rig whose engine applies the selected multiplier to strike-based combination timing.</summary>
    public static ExecutionTestRig WithPerformanceTime(int multiplierPercent, int commandSpacingMilliseconds = 0)
    {
        var spacing = new CommandSpacingService(new InMemorySettings());
        spacing.Handle(new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands.SaveCommandSpacingCommand(commandSpacingMilliseconds));
        var performanceTime = new PerformanceTimeService(new InMemorySettings());
        performanceTime.Handle(new SavePerformanceTimeMultiplierCommand(multiplierPercent));
        return new(null, null, new Dictionary<string, int>(), [], commandSpacing: spacing, performanceTime: performanceTime);
    }

    /// <summary>Creates a rig with the complete timing settings used by the workout engine.</summary>
    public static ExecutionTestRig WithTimingSettings(int multiplierPercent, int commandSpacingMilliseconds, int voiceSpeedPercent)
    {
        var spacing = new CommandSpacingService(new InMemorySettings());
        spacing.Handle(new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands.SaveCommandSpacingCommand(commandSpacingMilliseconds));
        var voiceSpeed = new VoiceSpeedService(new InMemorySettings());
        voiceSpeed.Handle(new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands.SaveVoiceSpeedCommand(voiceSpeedPercent));
        var performanceTime = new PerformanceTimeService(new InMemorySettings());
        performanceTime.Handle(new SavePerformanceTimeMultiplierCommand(multiplierPercent));
        return new(null, null, new Dictionary<string, int>(), [], commandSpacing: spacing, voiceSpeed: voiceSpeed, performanceTime: performanceTime);
    }

    /// <summary>Creates a rig whose engine reads the saved pause and voice speed from <paramref name="spacing"/> and <paramref name="voiceSpeed"/> and whose <see cref="SettingsRefresh"/> applies later changes.</summary>
    public static ExecutionTestRig WithVoiceSettings(CommandSpacingService spacing, VoiceSpeedService voiceSpeed, InMemorySettings? voiceSettings = null) =>
        new(null, null, new Dictionary<string, int>(), [], commandSpacing: spacing, voiceSpeed: voiceSpeed, voiceSettings: voiceSettings);

    /// <summary>Creates the rig with the warm-up explanation, switched on unless <paramref name="explanation"/> says otherwise.</summary>
    public static ExecutionTestRig WithWarmUpExplanation(IReadOnlyDictionary<string, int>? milliseconds = null, WarmUpExplanationService? explanation = null, string? missing = null, FighterStanceService? stance = null, bool everyTone = false) =>
        new(null, stance, milliseconds ?? new Dictionary<string, int>(), missing is null ? [] : [missing], everyTone, explanation ?? new(new InMemorySettings()));

    private ExecutionTestRig(VoiceCueStyleService? voiceCueStyle, FighterStanceService? fighterStance, IReadOnlyDictionary<string, int> milliseconds, string[] techniquesMissingFromVoicePack, bool everyTone = false, WarmUpExplanationService? explanation = null, AudioFragmentKey[]? recorded = null, CommandSpacingService? commandSpacing = null, VoiceSpeedService? voiceSpeed = null, InMemorySettings? voiceSettings = null, PerformanceTimeService? performanceTime = null)
    {
        Clock = new VirtualAudioClock();
        var manifest = BuildManifest(techniquesMissingFromVoicePack, milliseconds, everyTone, recorded ?? []);
        Player = new MockAudioPlayer(manifest, Clock);
        var manifests = Manifests(manifest);
        Voices = voiceSettings is null ? null : new VoiceSelectionService(voiceSettings, manifests);
        Audio = new AudioInstructionService(Player, manifests, Clock, Voices);
        History = new FailableHistoryPort();
        Checkpoints = new InMemoryCheckpointPort();
        AudioSession = new RecordingAudioSession();
        TaskLifecycle = new RecordingAppTaskRemovalPort();
        Registry = new ActiveWorkoutRegistry(TaskLifecycle);
        var registry = Registry;
        var effectiveCommandSpacing = commandSpacing ?? new CommandSpacingService(new InMemorySettings());
        if (commandSpacing is null)
        {
            // Timing-focused legacy scenarios start from no extra gap; cases covering the app's nonzero default use an explicit saved value.
            effectiveCommandSpacing.Handle(new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands.SaveCommandSpacingCommand(0));
        }

        var effectiveVoiceSpeed = voiceSpeed ?? new VoiceSpeedService(new InMemorySettings());
        if (voiceSpeed is null)
        {
            effectiveVoiceSpeed.Handle(new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands.SaveVoiceSpeedCommand(PureVoiceSpeed.MinimumPercent));
        }

        PerformanceTime = performanceTime ?? new PerformanceTimeService(new InMemorySettings());
        Engine = new WorkoutExecutionService(Audio, History, Checkpoints, registry, Clock, AudioSession, voiceCueStyle, fighterStance, WarmUpDraws, explanation, commandSpacing: effectiveCommandSpacing, voiceSpeed: effectiveVoiceSpeed, performanceTime: PerformanceTime);
        Control = new WorkoutControlService(registry);
        CueStyles = new WorkoutCueStyleService(registry, voiceCueStyle);
        SettingsRefresh = new WorkoutSettingsRefreshService(registry, effectiveCommandSpacing, effectiveVoiceSpeed, voiceCueStyle, explanation, PerformanceTime);
        Recovery = new WorkoutRecoveryService(Checkpoints);
        Engine.SnapshotChanged += (_, s) => Snapshots.Add(s);
    }

    private IAudioManifestPort Manifests(AudioManifest manifest)
    {
        var manifests = Substitute.For<IAudioManifestPort>();
        manifests.ListVoicesAsync(Arg.Any<CancellationToken>()).Returns(_ => ValueTask.FromResult<IReadOnlyList<VoicePackInfo>>(
            [new VoicePackInfo(manifest.VoiceId, "Test voice", "en-US")]));
        manifests.GetManifestAsync(Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(_ => Interlocked.Exchange(ref _failingLookups, 0) == 0
            ? ValueTask.FromResult(manifest)
            : throw new InvalidOperationException("voice pack unreadable"));
        return manifests;
    }

    /// <summary>Another engine over the same fakes that starts new workouts at the pace the post-workout answers settled on.</summary>
    public WorkoutExecutionService EngineStartingFrom(FeedbackAdaptationService adaptation) =>
        new(Audio, History, Checkpoints, Registry, Clock, AudioSession, adaptation: adaptation, commandSpacing: new CommandSpacingService(new InMemorySettings()));

    private static AudioManifest BuildManifest(string[] techniquesMissingFromVoicePack, IReadOnlyDictionary<string, int> milliseconds, bool everyTone, AudioFragmentKey[] recorded)
    {
        var keys = PureAudioVocabulary.FixedKeys()
            .Concat(PureSpokenTechniques.NumberKeys())
            .Concat(PureWarmUpExplanation.AllKeys())
            .Concat(new[] { "jab", "cross", "hook", "low-kick", "right-low-kick", "left-low-kick", "jumping-jacks" }.Select(n => new AudioFragmentKey(AudioFragmentCategory.Technique, n)))
            .Union(recorded)
            .Where(k => !techniquesMissingFromVoicePack.Contains(k.Name))
            .SelectMany(k => everyTone ? Enum.GetValues<VoiceTone>().Select(tone => k.WithTone(tone)) : [k]);
        return new AudioManifest("test-voice", "en-US", keys.Select(k => KeyValuePair.Create(k, new AudioFragmentTiming(TimeSpan.FromMilliseconds(milliseconds.GetValueOrDefault(k.Name, 400))))));
    }

    private int _failingLookups;

    public VirtualAudioClock Clock { get; }

    /// <summary>Applies saved coach settings to the running workout.</summary>
    public WorkoutSettingsRefreshService SettingsRefresh { get; }
    public PerformanceTimeService PerformanceTime { get; }

    /// <summary>Makes the next voice pack lookup throw.</summary>
    public void FailNextVoicePackLookup() => Interlocked.Exchange(ref _failingLookups, 1);

    public RecordingAudioSession AudioSession { get; }

    public RecordingAppTaskRemovalPort TaskLifecycle { get; }

    public WorkoutControlService Control { get; }

    /// <summary>Where the warm-up draw is kept; can be told to refuse writes.</summary>
    public InMemorySettings WarmUpDrawSettings { get; } = new();

    public WarmUpDrawService WarmUpDraws => new(WarmUpDrawSettings);

    public WorkoutCueStyleService CueStyles { get; }

    public ActiveWorkoutRegistry Registry { get; }

    public WorkoutRecoveryService Recovery { get; }

    public MockAudioPlayer Player { get; }

    public VoiceSelectionService? Voices { get; }

    public AudioInstructionService Audio { get; }

    public WorkoutExecutionService Engine { get; }

    public FailableHistoryPort History { get; }

    public InMemoryCheckpointPort Checkpoints { get; }

    /// <summary>Simulates a checkpoint written by an older app version before history-entry ids were included.</summary>
    public async Task RemoveHistoryEntryLinkFromPendingCheckpointAsync()
    {
        var stored = await Recovery.Handle(new Ccw.Sports.BoxingTrainer.Application.Features.Execution.Queries.GetPendingCheckpointQuery())
            ?? throw new InvalidOperationException("The test has no pending checkpoint to adapt.");
        await Checkpoints.SaveAsync(new WorkoutCheckpoint(stored.WorkoutPlanId, stored.SavedAt, stored.BlockIndex, stored.State, stored.IsPaused,
            stored.ElapsedInSegment, stored.DrillIndex, stored.ElapsedInDrill, stored.TrainingElapsed, stored.PacePercent, stored.PaceAdjustments));
    }

    public List<WorkoutExecutionSnapshot> Snapshots { get; } = [];

    /// <summary>Advances virtual time, fully settling after timer callbacks and briefly yielding after idle steps.</summary>
    /// <param name="span">The virtual duration to advance.</param>
    /// <param name="stepSize">The virtual step size; defaults to 100 ms.</param>
    /// <param name="settleBeforeFirstStep">Whether to settle asynchronous work before advancing the first step.</param>
    public async Task Pump(TimeSpan span, TimeSpan? stepSize = null, bool settleBeforeFirstStep = true)
    {
        var step = stepSize ?? TimeSpan.FromMilliseconds(100);
        for (var done = TimeSpan.Zero; done < span; done += step)
        {
            if (done == TimeSpan.Zero && settleBeforeFirstStep)
            {
                await Settle();
            }

            var firedTimers = Clock.Advance(step);
            if (firedTimers > 0)
            {
                await Settle();
            }
            else
            {
                // Yield-only idle ticks missed queued workout continuations in neighboring tests.
                await Task.Delay(1);
                await Task.Yield();
            }
        }
    }

    /// <summary>Pumps until <paramref name="task"/> completes, at most <paramref name="limit"/> of virtual time.</summary>
    public async Task<T> PumpUntilDone<T>(Task<T> task, TimeSpan limit, TimeSpan? stepSize = null)
    {
        var step = stepSize ?? TimeSpan.FromMilliseconds(100);
        for (var done = TimeSpan.Zero; !task.IsCompleted && done < limit; done += step)
        {
            await Pump(step, step, settleBeforeFirstStep: done == TimeSpan.Zero);
        }

        return await task.WaitAsync(TimeSpan.FromSeconds(5));
    }

    /// <summary>Pumps until a cue starts, the workout completes, or the virtual-time limit is reached.</summary>
    public async Task PumpUntilCue(string cueName, Task workout, TimeSpan limit)
    {
        for (var done = TimeSpan.Zero; !Plays(cueName).Any() && !workout.IsCompleted && done < limit; done += TimeSpan.FromMilliseconds(100))
        {
            await Pump(TimeSpan.FromMilliseconds(100), settleBeforeFirstStep: done == TimeSpan.Zero);
        }

        if (Plays(cueName).Any())
        {
            return;
        }

        if (workout.IsCompleted)
        {
            await workout;
            throw new InvalidOperationException($"Workout completed without starting the expected cue '{cueName}'.");
        }

        throw new TimeoutException($"Cue '{cueName}' did not start within {limit} of virtual workout time.");
    }

    /// <summary>Allows asynchronous control and playback continuations to complete between test actions.</summary>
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
