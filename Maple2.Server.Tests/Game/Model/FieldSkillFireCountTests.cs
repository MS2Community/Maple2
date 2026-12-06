using Maple2.Server.Game.Model;

namespace Maple2.Server.Tests.TriggerSkill;

public class FieldSkillFireCountTests {
    [Test]
    public void ZeroCountUsesTheUnlimitedCountAndDoesNotExhaust() {
        int fireCount = FieldSkill.NormalizeTriggerFireCount(0);

        Assert.That(fireCount, Is.EqualTo(FieldSkill.UnlimitedFireCount));
        Assert.That(FieldSkill.ConsumeFireCount(fireCount), Is.EqualTo(fireCount));
    }

    [TestCase(1)]
    [TestCase(2)]
    public void PositiveCountsExpireAfterTheDeclaredNumberOfExecutions(int count) {
        int fireCount = FieldSkill.NormalizeTriggerFireCount(count);

        Assert.That(fireCount, Is.EqualTo(count));
        for (int tick = 0; tick < count; tick++) {
            Assert.That(fireCount, Is.GreaterThan(0));
            fireCount = FieldSkill.ConsumeFireCount(fireCount);
        }

        Assert.That(fireCount, Is.Zero);
    }
}
