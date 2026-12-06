using System;
using Maple2.Server.Core.Formulas;
using Maple2.Server.Game.Model;
using Maple2.Server.Game.Util;

namespace Maple2.Server.Tests.TriggerSkill;

public class FieldOwnedDamageHitTests {
    [TestCase(typeof(FieldActor), false)]
    [TestCase(typeof(FieldPlayer), true)]
    [TestCase(typeof(FieldNpc), true)]
    public void CombatEvasionDependsOnCasterType(Type casterType, bool expected) {
        Assert.That(DamageCalculator.UsesCombatEvasion(casterType), Is.EqualTo(expected));
    }

    [Test]
    public void ZeroAccuracyCombatCasterMissesAPlayerLikeTarget() {
        Assert.That(Damage.Evade(0, 10, 10, 0, 0, 0, false), Is.True);
    }
}
