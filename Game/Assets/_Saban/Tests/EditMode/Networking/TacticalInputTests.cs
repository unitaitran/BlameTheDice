using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Saban.Combat;
using Saban.Core;
using Saban.Networking;
using UnityEngine;

namespace Saban.Tests
{
    public sealed class TacticalInputTests
    {
        [TestCase(MatchPhase.CaptureTheFlag, false)]
        [TestCase(MatchPhase.Briefing, false)]
        [TestCase(MatchPhase.Planning, true)]
        [TestCase(MatchPhase.Battle, true)]
        [TestCase(MatchPhase.RoundResults, false)]
        public void CameraAndSquadsOnlyReadInputDuringTacticalPhases(MatchPhase phase, bool expected)
        {
            System.Type policy = typeof(CombatField).Assembly.GetType("Saban.Combat.TacticalInputPolicy");
            Assert.That(policy, Is.Not.Null, "a shared gate must protect camera and squad input");
            MethodInfo allows = policy.GetMethod("Allows");
            Assert.That(allows.Invoke(null, new object[] { phase, 1d, false }), Is.EqualTo(expected));
            Assert.That(allows.Invoke(null, new object[] { phase, 0d, false }), Is.False);
            Assert.That(allows.Invoke(null, new object[] { phase, 1d, true }), Is.False, "typing in UI never pans/commands");
        }

        [Test]
        public void SixSquadBridgePlanHasSixReachableSeparatedTargetsAndChecksEveryRouteForHazards()
        {
            var map = DienBienLayout.Create(.6f);
            var replica = new CombatReplica(map, new System.Collections.Generic.Dictionary<PlayerSlotId, int>
                { [new PlayerSlotId(1)] = 0, [new PlayerSlotId(2)] = 1 });
            replica.BeginFrame(0);
            for (int i = 1; i <= 6; i++)
                replica.SetSquad(new UnitId(i), new PlayerSlotId(1), UnitKind.Infantry,
                    new Vector2(22, 23 + i), Vector2.up, 100, 0, SquadStatus.Active, false, SquadOrder.Hold);
            replica.EndFrame();
            System.Type planner = typeof(CombatField).Assembly.GetType("Saban.Combat.TacticalMovePlan");
            Assert.That(planner, Is.Not.Null, "preview and send need a shared per-squad target/route plan, not raw Spread offsets");
            object plan = planner.GetMethod("Build").Invoke(null, new object[] { map, replica.Squads.ToArray(), new Vector2(28, 27), true,
                (MapRect?)new MapRect(21, 27.9f, 23, 29.1f) });
            var targets = (Vector2[])planner.GetProperty("Targets").GetValue(plan);
            var paths = (System.Collections.Generic.List<Vector2>[])planner.GetProperty("Paths").GetValue(plan);
            Assert.That(targets, Has.Length.EqualTo(6));
            Assert.That((int)planner.GetProperty("Blocked").GetValue(plan), Is.Zero);
            for (int i = 0; i < 6; i++)
            {
                Assert.That(map.IsWalkable(targets[i]), Is.True, $"target {i}");
                Assert.That(paths[i].Last(), Is.EqualTo(targets[i]), "RPC endpoint is the preview endpoint");
                for (int j = 0; j < i; j++)
                    Assert.That(Vector2.Distance(targets[i], targets[j]), Is.GreaterThanOrEqualTo(1.2f));
            }
            Assert.That((bool)planner.GetProperty("Hazard").GetValue(plan), Is.True, "hazard includes a later squad route, not just the first");
        }

        [Test]
        public void GroupPlanReportsUnreachableMembersAndHazardOutsideFirstRoute()
        {
            var map = new CombatMap(new Vector2(40, 24),
                new[] { new MapRect(19, 0, 21, 24) }, System.Array.Empty<CoverArea>(),
                new[] { new Vector2(5, 4), new Vector2(5, 10), new Vector2(30, 20) },
                new[] { new Vector2(8, 10), new Vector2(30, 10), new Vector2(5, 21), new Vector2(2, 2), new Vector2(38, 2), new Vector2(38, 22) }, .6f);
            var replica = new CombatReplica(map, new System.Collections.Generic.Dictionary<PlayerSlotId, int>
                { [new PlayerSlotId(1)] = 0, [new PlayerSlotId(2)] = 1 });
            replica.BeginFrame(0);
            for (int i = 1; i <= 3; i++)
                replica.SetSquad(new UnitId(i), new PlayerSlotId(1), UnitKind.Infantry,
                    i == 1 ? new Vector2(8, 4) : i == 2 ? new Vector2(30, 4) : new Vector2(8, 12),
                    Vector2.up, 100, 0, SquadStatus.Active, false, SquadOrder.Hold);
            replica.EndFrame();
            var plan = TacticalMovePlan.Build(map, replica.Squads.ToArray(), new Vector2(12,4), true, new MapRect(7,11,9,13));
            Assert.That(plan.Blocked, Is.EqualTo(1));
            Assert.That(plan.Paths[0], Is.Not.Empty);
            Assert.That(plan.Paths[1], Is.Empty, "unreachable squad must not send a different unpreviewed destination");
            Assert.That(plan.Paths[2], Is.Not.Empty);
            Assert.That(plan.Hazard, Is.True, "only third squad starts inside the hazard");
            var invalid = TacticalMovePlan.Build(map, replica.Squads.ToArray(), new Vector2(-500,-500), true, null);
            Assert.That(invalid.Blocked, Is.EqualTo(3));
            Assert.That(invalid.Paths.All(p=>p.Count == 0), Is.True);
        }

        [Test]
        public void MixedSelectionOnlyKeepsLivingOwnedSquadsAndGroupRecallCannotSelectAnEnemy()
        {
            var root = new GameObject("selection fixture");
            try
            {
                root.SetActive(false);
                var source = root.AddComponent<NetworkCombatSource>();
                var method = typeof(NetworkCombatSource).GetMethod("FilterSelection", BindingFlags.Public | BindingFlags.Static);
                Assert.That(method, Is.Not.Null, "selection filter shared by click, box, recall and frame pruning");
                var board = new CombatReplica(CombatMap.DevField(.6f), new System.Collections.Generic.Dictionary<PlayerSlotId, int>
                    { [new PlayerSlotId(1)] = 0, [new PlayerSlotId(2)] = 1 });
                board.BeginFrame(0);
                for (int i = 1; i <= 3; i++)
                    board.SetSquad(new UnitId(i), new PlayerSlotId(i == 2 ? 2 : 1), UnitKind.Infantry,
                        Vector2.one * i, Vector2.up, i == 3 ? 0 : 100, 0,
                        i == 3 ? SquadStatus.Defeated : SquadStatus.Active, false, SquadOrder.Hold);
                board.EndFrame();
                var filtered = (System.Collections.Generic.IEnumerable<CombatSquad>)method.Invoke(null,
                    new object[] { new[] { board.Squad(new UnitId(1)), board.Squad(new UnitId(2)), board.Squad(new UnitId(3)), null }, 1 });
                Assert.That(filtered.Select(s => s.Id.Value), Is.EqualTo(new[] { 1 }));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
