using Ccw.Boxing.BoxingTrainer.Maui;
using Ccw.Foundation.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Localization;

/// <summary>
/// Verifies that <see cref="LegacyLanguageOverride"/> removes only the obsolete debug language override key
/// from persistent settings so the application follows the system or per-app language setting.
/// </summary>
[TestFixture]
public sealed class LegacyLanguageOverrideTests
{
    [Test]
    public void Clear_RemovesTheLegacyOverrideKey()
    {
        var settings = Substitute.For<ISettings>();

        LegacyLanguageOverride.Clear(settings);

        settings.Received(1).Remove("debug_language_override");
    }

    [Test]
    public void Clear_DoesNotTouchOtherSettings()
    {
        var settings = Substitute.For<ISettings>();

        LegacyLanguageOverride.Clear(settings);

        settings.DidNotReceive().Clear();
        settings.DidNotReceiveWithAnyArgs().SetString(default!, default!);
    }
}
