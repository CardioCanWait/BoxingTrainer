using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

/// <summary>
/// Pins the rules of <see cref="PureSpokenTechniques"/>: which clip each technique of a combination speaks (bare, explicit
/// left/right for the stance, or a punch number), using the default <see cref="TechniqueCatalog"/> for limbs, levels and stance effects.
/// </summary>
[TestFixture]
public sealed class PureSpokenTechniquesTests
{
    private static string[] Names(TechniqueCueStyle style, params string[] ids) => Names(style, FighterStance.Orthodox, ids);

    private static string[] Names(TechniqueCueStyle style, FighterStance stance, params string[] ids) =>
        PureSpokenTechniques.Resolve(ids.Select(Call).ToArray(), style, stance, TechniqueCatalog.Default).Select(k => k.Value).ToArray();

    private static TechniqueCall Call(string id)
    {
        var definition = TechniqueCatalog.Default.Get(id);
        return new TechniqueCall(id, definition.Category, definition.Limb, definition.TargetLevel);
    }

    [TestCase("lead-hook", "technique.right-hook")]
    [TestCase("rear-hook", "technique.left-hook")]
    [TestCase("lead-teep", "technique.right-teep")]
    [TestCase("rear-knee", "technique.left-knee")]
    public void Names_Southpaw_MirrorsTheSides(string id, string expected) =>
        Assert.That(Names(TechniqueCueStyle.Names, FighterStance.Southpaw, id), Is.EqualTo(new[] { expected }));

    [Test]
    public void Names_Southpaw_KeepsTheBareCallRule() =>
        Assert.That(
            Names(TechniqueCueStyle.Names, FighterStance.Southpaw, "jab", "cross", "lead-hook", "lead-uppercut"),
            Is.EqualTo(new[] { "technique.jab", "technique.cross", "technique.hook", "technique.right-uppercut" }));

    [TestCase(FighterStance.Orthodox, "technique.right-hook")]
    [TestCase(FighterStance.Southpaw, "technique.left-hook")]
    public void Names_LeadAfterStanceSwitch_IsOnTheOtherSide(FighterStance stance, string expected) =>
        Assert.That(
            Names(TechniqueCueStyle.Names, stance, "switch-stance", "lead-hook"),
            Is.EqualTo(new[] { "technique.switch-stance", expected }));

    [Test]
    public void SidedKeys_AreALeftAndARightClipPerFamily() =>
        Assert.That(PureSpokenTechniques.SidedKeys().Distinct().Count(), Is.EqualTo(18));

    [Test]
    public void Names_HookAfterCross_IsBareBecauseSideAlternates() =>
        Assert.That(Names(TechniqueCueStyle.Names, "jab", "cross", "lead-hook"), Is.EqualTo(new[] { "technique.jab", "technique.cross", "technique.hook" }));

    [Test]
    public void Names_RearHookAfterCross_IsExplicitBecauseSameSide() =>
        Assert.That(Names(TechniqueCueStyle.Names, "jab", "cross", "rear-hook"), Is.EqualTo(new[] { "technique.jab", "technique.cross", "technique.right-hook" }));

    [TestCase("lead-hook")]
    [TestCase("rear-uppercut")]
    [TestCase("lead-teep")]
    [TestCase("rear-low-kick")]
    public void Names_FirstSidedTechnique_IsAlwaysExplicit(string id) =>
        Assert.That(Names(TechniqueCueStyle.Names, id), Is.EqualTo(new[] { "technique." + id.Replace("lead-", "left-").Replace("rear-", "right-") }));

    [Test]
    public void Names_HandAndLegShareOneSideScale()
    {
        // cross (rear), lead-hook (lead), rear-teep (rear leg = opposite of lead hook) -> bare.
        Assert.That(Names(TechniqueCueStyle.Names, "cross", "lead-hook", "rear-teep"), Is.EqualTo(new[] { "technique.cross", "technique.hook", "technique.teep" }));
        // jab (lead), lead-teep (lead leg = same side) -> explicit.
        Assert.That(Names(TechniqueCueStyle.Names, "jab", "lead-teep"), Is.EqualTo(new[] { "technique.jab", "technique.left-teep" }));
    }

    [Test]
    public void Names_UppercutToHighKick_ExplicitlyCuesSameSideAndLeavesOppositeSideBare()
    {
        Assert.That(
            Names(TechniqueCueStyle.Names, "lead-uppercut", "lead-high-kick", "rear-high-kick"),
            Is.EqualTo(new[] { "technique.left-uppercut", "technique.left-high-kick", "technique.high-kick" }));
    }

    [Test]
    public void Numbers_UppercutToHighKick_ExplicitlyCuesSameSideAndLeavesOppositeSideBare()
    {
        Assert.That(
            Names(TechniqueCueStyle.Numbers, "lead-uppercut", "lead-high-kick", "rear-high-kick"),
            Is.EqualTo(new[] { "technique.number-5", "technique.left-high-kick", "technique.high-kick" }));
    }

    [Test]
    public void Names_DefenceKeepsTrackedSide() =>
        Assert.That(Names(TechniqueCueStyle.Names, "cross", "slip", "lead-hook"), Is.EqualTo(new[] { "technique.cross", "technique.slip", "technique.hook" }));

    [Test]
    public void Names_DefenceBeforeFirstSidedTechnique_StillExplicit() =>
        Assert.That(Names(TechniqueCueStyle.Names, "slip", "step-back", "lead-hook"), Is.EqualTo(new[] { "technique.slip", "technique.step-back", "technique.left-hook" }));

    [Test]
    public void Names_SwitchStanceFlipsTrackedSide()
    {
        // After the jab (lead) and a stance switch the jab hand is the rear one, so the tracked side becomes rear:
        // a lead-hook is then on the opposite side -> bare.
        Assert.That(Names(TechniqueCueStyle.Names, "jab", "switch-stance", "lead-hook"), Is.EqualTo(new[] { "technique.jab", "technique.switch-stance", "technique.hook" }));
        // Tracked becomes rear; a rear-hook is the same side -> explicit.
        Assert.That(Names(TechniqueCueStyle.Names, "jab", "switch-stance", "rear-hook"), Is.EqualTo(new[] { "technique.jab", "technique.switch-stance", "technique.left-hook" }));
    }

    [Test]
    public void Names_SwitchKickAndDownwardElbow_KeepTheirOwnKeys() =>
        Assert.That(Names(TechniqueCueStyle.Names, "switch-kick", "downward-elbow"), Is.EqualTo(new[] { "technique.switch-kick", "technique.downward-elbow" }));

    [Test]
    public void Names_BodyJabKeepsItsKey_AndTracksLeadSide() =>
        Assert.That(Names(TechniqueCueStyle.Names, "body-jab", "lead-body-hook"), Is.EqualTo(new[] { "technique.body-jab", "technique.left-body-hook" }));

    [Test]
    public void Names_BodyHookAfterBodyJab_IsBare() =>
        Assert.That(Names(TechniqueCueStyle.Names, "body-cross", "lead-body-hook"), Is.EqualTo(new[] { "technique.body-cross", "technique.body-hook" }));

    [Test]
    public void Numbers_PunchesUseStandardNumbers() =>
        Assert.That(
            Names(TechniqueCueStyle.Numbers, "jab", "cross", "lead-hook", "rear-hook", "lead-uppercut", "rear-uppercut"),
            Is.EqualTo(new[] { "technique.number-1", "technique.number-2", "technique.number-3", "technique.number-4", "technique.number-5", "technique.number-6" }));

    [Test]
    public void Numbers_KickAfterNumberedPunches_IsNamedWithSideLogic() =>
        Assert.That(Names(TechniqueCueStyle.Numbers, "jab", "cross", "lead-hook", "rear-teep"), Is.EqualTo(new[] { "technique.number-1", "technique.number-2", "technique.number-3", "technique.teep" }));

    [Test]
    public void Numbers_BodyPunchesAreNamed() =>
        Assert.That(Names(TechniqueCueStyle.Numbers, "body-jab", "body-cross"), Is.EqualTo(new[] { "technique.body-jab", "technique.body-cross" }));

    [Test]
    public void Resolve_EmptyList_ReturnsEmpty() =>
        Assert.That(Names(TechniqueCueStyle.Names), Is.Empty);

    [Test]
    public void Resolve_UnknownTechniqueId_PassesThroughAndDoesNotChangeSide()
    {
        var calls = new[] { new TechniqueCall("mystery-move", TechniqueCategory.Footwork), Call("lead-hook") };

        var keys = PureSpokenTechniques.Resolve(calls, TechniqueCueStyle.Names, FighterStance.Orthodox, TechniqueCatalog.Default).Select(k => k.Value).ToArray();

        Assert.That(keys, Is.EqualTo(new[] { "technique.mystery-move", "technique.left-hook" }));
    }

    [Test]
    public void Resolve_NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => PureSpokenTechniques.Resolve(null!, TechniqueCueStyle.Names, FighterStance.Orthodox, TechniqueCatalog.Default));
        Assert.Throws<ArgumentNullException>(() => PureSpokenTechniques.Resolve([], TechniqueCueStyle.Names, FighterStance.Orthodox, null!));
    }

    [Test]
    public void BareAndNumberKeys_AreTheDocumentedSet()
    {
        Assert.Multiple(() =>
        {
            Assert.That(PureSpokenTechniques.BareKeys().Select(k => k.Value), Is.EquivalentTo(new[]
            {
                "technique.hook", "technique.uppercut", "technique.body-hook", "technique.teep", "technique.low-kick",
                "technique.middle-kick", "technique.high-kick", "technique.knee", "technique.elbow",
            }));
            Assert.That(PureSpokenTechniques.NumberKeys().Select(k => k.Value), Is.EqualTo(new[]
            {
                "technique.number-1", "technique.number-2", "technique.number-3", "technique.number-4", "technique.number-5", "technique.number-6",
            }));
        });
    }
}
