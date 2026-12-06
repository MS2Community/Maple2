using System.Numerics;
using Maple2.Model.Enum;
using Maple2.Server.Game.Model.ActorStateComponent;
using static Maple2.Model.Metadata.AiMetadata;

namespace Maple2.Server.Tests.Ai;

public class TargetNodeSelectionStateTests {
    [Test]
    public void TemporaryTargetNodeIsAppliedOnceThenRestoresDefaultTargeting() {
        var state = new TargetNodeSelectionState();
        state.Set(CreateTargetNode(NodeTargetType.NearAssociated, from: 10, to: 1200));
        int selectionAttempts = 0;

        Assert.Multiple(() => {
            Assert.That(state.Pending, Is.True);
            Assert.That(state.TargetType, Is.EqualTo(NodeTargetType.NearAssociated));
        });

        bool applied = state.Apply(hasTarget: true, () => selectionAttempts++);
        bool appliedAgain = state.Apply(hasTarget: true, () => selectionAttempts++);

        Assert.Multiple(() => {
            Assert.That(applied, Is.True);
            Assert.That(appliedAgain, Is.False);
            Assert.That(selectionAttempts, Is.EqualTo(1));
            Assert.That(state.Pending, Is.False);
            Assert.That(state.Node, Is.Null);
            Assert.That(state.TargetType, Is.EqualTo(NodeTargetType.Near));
        });
    }

    [Test]
    public void LostTargetStillAllowsOneTemporarySelectionAttemptThenRestoresDefaultTargeting() {
        var state = new TargetNodeSelectionState();
        state.Set(CreateTargetNode(NodeTargetType.NearAssociated, from: 10, to: 1200));
        int selectionAttempts = 0;

        bool applied = state.Apply(hasTarget: false, () => selectionAttempts++);

        Assert.Multiple(() => {
            Assert.That(applied, Is.True);
            Assert.That(selectionAttempts, Is.EqualTo(1));
            Assert.That(state.Node, Is.Null);
            Assert.That(state.TargetType, Is.EqualTo(NodeTargetType.Near));
        });
    }

    [Test]
    public void NoChangeWhenNoTargetPreservesIntentionalTargetRule() {
        var state = new TargetNodeSelectionState();
        TargetNode persistent = CreateTargetNode(NodeTargetType.HasAdditional, noChangeWhenNoTarget: true);
        state.Set(persistent);
        int selectionAttempts = 0;

        bool applied = state.Apply(hasTarget: false, () => selectionAttempts++);

        Assert.Multiple(() => {
            Assert.That(applied, Is.False);
            Assert.That(selectionAttempts, Is.Zero);
            Assert.That(state.Pending, Is.False);
            Assert.That(state.Node, Is.SameAs(persistent));
            Assert.That(state.TargetType, Is.EqualTo(NodeTargetType.HasAdditional));
        });
    }

    [Test]
    public void NewTargetCommandCanReplaceAPreviouslyPersistentRule() {
        var state = new TargetNodeSelectionState();
        state.Set(CreateTargetNode(NodeTargetType.HasAdditional, noChangeWhenNoTarget: true));
        state.Apply(hasTarget: false, () => { });

        state.Set(CreateTargetNode(NodeTargetType.NearAssociated, from: 10, to: 1200));
        state.Apply(hasTarget: true, () => { });

        Assert.Multiple(() => {
            Assert.That(state.Node, Is.Null);
            Assert.That(state.TargetType, Is.EqualTo(NodeTargetType.Near));
        });
    }

    private static TargetNode CreateTargetNode(NodeTargetType type, int from = 0, int to = 0, bool noChangeWhenNoTarget = false) {
        return new TargetNode(
            Name: "target",
            Entries: [],
            Type: type,
            Prob: 100,
            Rank: 0,
            AdditionalId: 0,
            AdditionalLevel: 0,
            From: from,
            To: to,
            Center: Vector3.Zero,
            Target: NodeAiTarget.DefaultTarget,
            NoChangeWhenNoTarget: noChangeWhenNoTarget,
            InitialCooltime: 0,
            Cooltime: 0,
            IsKeepBattle: false
        );
    }
}
