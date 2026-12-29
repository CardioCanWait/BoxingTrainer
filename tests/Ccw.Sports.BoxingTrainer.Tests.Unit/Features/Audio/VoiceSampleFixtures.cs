using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

/// <summary>Builds the voice sample service on the audio and virtual clock of an <see cref="ExecutionTestRig"/>, with default settings.</summary>
internal static class VoiceSampleFixtures
{
    internal static VoiceSampleService SampleOn(ExecutionTestRig rig) =>
        new(rig.Audio, new VoiceCueStyleService(new InMemorySettings()), rig.Registry,
            new CommandSpacingService(new InMemorySettings()), timeProvider: rig.Clock);
}
