using NUnit.Framework;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

[TestFixture]
public sealed class TechniqueCallTests
{
    [Test]
    public void Constructor_StoresValues()
    {
        var call = new TechniqueCall("rear-low-kick", TechniqueCategory.Kick, StanceLimb.RearLeg, TargetLevel.Low);

        Assert.Multiple(() =>
        {
            Assert.That(call.TechniqueId, Is.EqualTo("rear-low-kick"));
            Assert.That(call.Category, Is.EqualTo(TechniqueCategory.Kick));
            Assert.That(call.Limb, Is.EqualTo(StanceLimb.RearLeg));
            Assert.That(call.TargetLevel, Is.EqualTo(TargetLevel.Low));
        });
    }

    [Test]
    public void Equality_IsStructural()
    {
        Assert.That(new TechniqueCall("jab", TechniqueCategory.Punch, StanceLimb.LeadHand),
            Is.EqualTo(new TechniqueCall("jab", TechniqueCategory.Punch, StanceLimb.LeadHand)));
    }

    [TestCase("")]
    [TestCase("  ")]
    public void Constructor_BlankId_Throws(string id) =>
        Assert.Throws<DomainValidationException>(() => new TechniqueCall(id, TechniqueCategory.Punch));

    [Test]
    public void Constructor_UndefinedEnum_Throws()
    {
        Assert.Throws<DomainValidationException>(() => new TechniqueCall("jab", (TechniqueCategory)99));
        Assert.Throws<DomainValidationException>(() => new TechniqueCall("jab", TechniqueCategory.Punch, (StanceLimb)99));
        Assert.Throws<DomainValidationException>(() => new TechniqueCall("jab", TechniqueCategory.Punch, StanceLimb.None, (TargetLevel)99));
    }
}
