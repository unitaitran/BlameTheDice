using System;
using System.Collections;
using System.IO;
using System.Linq;
using Saban.Combat;
using Saban.Core;
using UnityEngine;

namespace Saban.Networking
{
    internal sealed class CombatSmokeScript
    {
        private readonly NetworkBootstrap source;
        private readonly CombatNetworkState state;
        private readonly Action<string> fail;
        private readonly string captures;
        private int replies, slot;
        private uint request;
        private OrderResult lastReply;
        private bool failed;
        private int mapCorridor;
        private TacticalInputReview inputReview;

        public CombatSmokeScript(NetworkBootstrap source, Action<string> fail, string captures)
        {
            this.source = source;
            this.fail = fail;
            this.captures = captures;
            state = source.Combat;
        }

        public IEnumerator Run()
        {
            state.ReplyReceived += OnReply;
            try
            {
                slot = source.Snapshot.LocalSlot;
                // First battle participant initialization is after CTF. The last briefing frame remains available.
                CombatNetFrame briefing = state.Latest;
                mapCorridor = briefing.Corridor;
                if (mapCorridor > 0)
                {
                    if (briefing.Strike != (byte)StrikeStage.Forecast)
                    {
                        Fail("missing forecast before the arena");
                        yield break;
                    }
                    Log($"MAP forecast={mapCorridor}");
                }
                yield return Until(() => Phase(MatchPhase.Draft), "draft starts", 45);
                if (failed) yield break;
                while (Phase(MatchPhase.Draft))
                {
                    DraftNetSnapshot draft = source.Draft.Latest;
                    if (draft.Active && draft.Turn < draft.Turns.Length && draft.Turns[draft.Turn] == slot &&
                        source.ServerTime >= draft.TurnStartsAt)
                    {
                        bool engineer = mapCorridor > 0 && slot != 1 && draft.Tickets[slot] >= 2 &&
                            !draft.Owner.Where((o, i) => o == slot && draft.Kind[i] == (byte)UnitKind.Engineer).Any() &&
                            draft.Kind.Where((unitKind, i) => unitKind == (byte)UnitKind.Engineer && draft.Owner[i] == 0).Any();
                        bool mortar = slot == 1 && draft.Tickets[slot] >= 3 &&
                            !draft.Owner.Where((o, i) => o == slot && draft.Kind[i] == (byte)UnitKind.Mortar).Any();
                        bool buy = mortar || engineer || draft.Tickets[slot] > 0;
                        UnitKind kind = engineer ? UnitKind.Engineer : mortar ? UnitKind.Mortar : UnitKind.Infantry;
                        source.Draft.Send(buy ? (byte)0 : (byte)1, kind, 0,
                            draft.Turn, Guid.NewGuid());
                        yield return new WaitForSecondsRealtime(.4f);
                    }
                    else yield return null;
                }
                yield return Until(() => FrameIn(MatchPhase.Planning), "planning frame", 12);
                if (failed) yield break;
                if (state.Latest.Squads.Any(s => s.Owner != slot))
                {
                    Fail("planning delivered an enemy position");
                    yield break;
                }
                Log("private planning IDs " + string.Join(",", state.Latest.Squads.Select(s => s.Id)));
                var draftFinal = source.Draft.Latest;
                int reserve = Array.FindIndex(draftFinal.Owner, owner => owner == slot) + 1;
                int other = Array.FindIndex(draftFinal.Owner, owner => owner != 0 && owner != slot) + 1;
                int spawn = source.Snapshot.Peers.First(peer => peer.Slot == slot).SpawnPoint;
                Vector2 home = DienBienLayout.Create(CombatRules.Mvp.SquadRadius).Bases[spawn];
                yield return Place(other, home, OrderResult.UnknownSquad);
                yield return Place(reserve, new Vector2(-5, -5), OrderResult.InvalidPlacement);
                yield return Place(reserve, home, OrderResult.Accepted);
                yield return Place(reserve, home, OrderResult.NotActive);
                yield return Until(() => state.Latest.Squads.Any(s => s.Id == reserve), "placed reserve published", 4);
                if (failed) yield break;
                Log($"PLACEMENT unit={reserve} {home} passed");
                if (!string.IsNullOrEmpty(captures) && Environment.GetCommandLineArgs().Contains("-saban-tactical-ui"))
                {
                    inputReview = new TacticalInputReview(source, captures, Fail);
                    yield return inputReview.Planning();
                    if (failed) yield break;
                }
                if (!string.IsNullOrEmpty(captures))
                {
                    Directory.CreateDirectory(captures);
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(Path.Combine(captures, $"slot{slot}-planning.png"));
                }
                yield return Ask(1, ++request, reserve, SquadOrder.Hold, Vector2.zero, 0, OrderResult.Closed);
                if (failed) yield break;

                yield return Until(() => FrameIn(MatchPhase.Battle), "first battle frame", 60);
                if (failed) yield break;
                if (inputReview != null)
                {
                    yield return inputReview.Battle();
                    if (failed) yield break;
                    request = state.InputSequence;
                    yield return new WaitForSecondsRealtime(2.2f);
                }
                CombatNetSquad own = state.Latest.Squads.First(s => s.Owner == slot && s.Kind == (byte)UnitKind.Infantry);
                // Separate opt-in UI fixture: keep all peers at home so combat randomness cannot destroy the
                // max-force prerequisite. The normal smoke still exercises combat/merit with all peers.
                bool keepForceForSix = Environment.GetCommandLineArgs().Contains("-saban-tactical-six");
                if (!keepForceForSix)
                {
                yield return Ask(2, ++request, own.Id, SquadOrder.Hold, Vector2.zero, 0, OrderResult.Closed);
                yield return Ask(1, ++request, own.Id, SquadOrder.Move, new Vector2(-500, -500), 0, OrderResult.Unreachable);
                yield return Ask(1, ++request, own.Id, SquadOrder.Move, new Vector2(28, 18), 0, OrderResult.Accepted);
                yield return Ask(1, request, own.Id, SquadOrder.Retreat, Vector2.zero, 0, OrderResult.TooSoon);
                yield return Ask(1, ++request, own.Id, SquadOrder.Hold, Vector2.zero, 0, OrderResult.TooSoon);
                if (failed) yield break;

                CombatNetSquad[] army = state.Latest.Squads.Where(s => s.Owner == slot && s.Id != own.Id).ToArray();
                for (int i = 0; i < army.Length; i++)
                {
                    CombatNetSquad unit = army[i];
                    Vector2 rally = new Vector2(28, 18) + LocalCombatSession.Spread(i, army.Length);
                    // Mortar stays behind the line within range of the centre.
                    if (unit.Kind == (byte)UnitKind.Mortar)
                    {
                        rally = Vector2.Lerp(unit.Position, new Vector2(28, 18), .40f);
                        if (mapCorridor > 0 && rally.x > 25.7f && rally.x < 30.3f)
                            rally.x = unit.Position.x < 28 ? 24.9f : 31.1f;
                    }
                    if (mapCorridor > 0 && unit.Kind == (byte)UnitKind.Engineer)
                        rally = unit.Position.x < 28 ? DienBienLayout.WestRepair : DienBienLayout.EastRepair;
                    Send(1, ++request, unit.Id, SquadOrder.Move, rally, 0);
                }

                yield return Until(() => state.Latest.Squads.Any(s => s.Owner != slot), "visible enemy received", 35);
                if (failed) yield break;
                CombatNetSquad enemy = state.Latest.Squads.First(s => s.Owner != slot);
                yield return new WaitForSecondsRealtime(.25f); // Opening replies have been delivered.
                yield return Ask(1, ++request, enemy.Id, SquadOrder.Hold, Vector2.zero, 0, OrderResult.NotOwner,
                    OrderResult.UnknownSquad); // If sight changed in transit, the server masks the ID.
                if (failed) yield break;

                double until = source.ServerTime + 13;
                int attacked = 0;
                while (Phase(MatchPhase.Battle) && source.ServerTime < until && attacked == 0)
                {
                    CombatNetSquad[] visible = state.Latest.Squads;
                    CombatNetSquad target = visible.Where(s => s.Owner != slot && s.Status == (byte)SquadStatus.Active)
                        .OrderBy(s => (s.Position - new Vector2(28, 18)).sqrMagnitude).FirstOrDefault();
                    CombatNetSquad striker = visible.FirstOrDefault(s => s.Owner == slot && s.Status == (byte)SquadStatus.Active &&
                        (mapCorridor == 0 || s.Kind != (byte)UnitKind.Engineer));
                    if (target.Id != 0 && striker.Id != 0)
                    {
                        int before = replies;
                        Send(1, ++request, striker.Id, SquadOrder.Attack, Vector2.zero, target.Id);
                        yield return Until(() => replies > before, "attack reply", 3);
                        if (failed) yield break;
                        if (lastReply == OrderResult.Accepted)
                        {
                            attacked++;
                            Log($"attack accepted unit={striker.Id} target={target.Id}");
                        }
                    }
                    yield return new WaitForSecondsRealtime(.5f);
                }

                if (!string.IsNullOrEmpty(captures))
                {
                    Directory.CreateDirectory(captures);
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(Path.Combine(captures, $"slot{slot}-battle.png"));
                }

                if (mapCorridor > 0)
                {
                    yield return Until(() => state.Latest.Strike == (byte)StrikeStage.Warning, "map warning", 55);
                    if (failed) yield break;
                    if (state.Latest.Corridor != mapCorridor || state.Latest.ImpactIn <= 0)
                    {
                        Fail("warning disagrees with the forecast");
                        yield break;
                    }
                    Log($"MAP warning={state.Latest.Corridor} time={state.Latest.BattleTime:F1}");
                    if (!string.IsNullOrEmpty(captures))
                    {
                        yield return new WaitForEndOfFrame();
                        ScreenCapture.CaptureScreenshot(Path.Combine(captures, $"slot{slot}-warning.png"));
                    }
                    yield return Until(() => state.Latest.Strike == (byte)StrikeStage.Resolved, "map impact", 18);
                    if (failed) yield break;
                    Log($"MAP impact={state.Latest.Corridor} time={state.Latest.BattleTime:F1}");
                }

                }
                yield return Until(() => FrameIn(MatchPhase.RoundResults), "results frame", 120);
                if (failed) yield break;
                CombatNetFrame result = state.Latest;
                if (mapCorridor > 0)
                    Log($"MAP result bridgeOpen={result.BridgeOpen} corridor={result.Corridor}");
                Log("RESULT merit=" + string.Join(",", result.Merit.Skip(1)) +
                    " objectives=" + string.Join(",", result.Objectives.Select(o => o.Owner)));
                if (!keepForceForSix && result.Merit.Sum() == 0)
                {
                    Fail("the test round awarded no merit");
                    yield break;
                }

                if (slot == 1)
                {
                    CombatField field = state.Field;
                    var events = field.Events.GroupBy(e => e.Kind).OrderBy(g => g.Key);
                    Log("EVENTS " + string.Join(" ", events.Select(g => $"{g.Key}={g.Count()}")));
                    if (field.Events.Where(e => e.Kind == CombatEventKind.Defeated && e.Unit.HasValue)
                        .Select(e => e.Unit.Value).Intersect(field.Events.Where(e => e.Kind == CombatEventKind.Captured &&
                            e.Unit.HasValue).Select(e => e.Unit.Value)).Any())
                    {
                        Fail("the same unit was captured and defeated");
                        yield break;
                    }
                }

                yield return Ask(1, ++request, own.Id, SquadOrder.Hold, Vector2.zero, 0, OrderResult.Closed);
                if (Environment.GetCommandLineArgs().Contains("-saban-tactical-six"))
                {
                    yield return Until(() => Phase(MatchPhase.Draft) && source.Snapshot.Round == 2, "targeted second draft", 45);
                    if (failed) yield break;
                    while (Phase(MatchPhase.Draft))
                    {
                        DraftNetSnapshot draft = source.Draft.Latest;
                        if (draft.Active && draft.Turn < draft.Turns.Length && draft.Turns[draft.Turn] == slot && source.ServerTime >= draft.TurnStartsAt)
                        {
                            int count = draft.Owner.Count(o => o == slot);
                            source.Draft.Send(count < 6 && draft.Tickets[slot] > 0 ? (byte)0 : (byte)1,
                                UnitKind.Infantry, 0, draft.Turn, Guid.NewGuid());
                            yield return new WaitForSecondsRealtime(.4f);
                        }
                        else yield return null;
                    }
                    yield return Until(() => Phase(MatchPhase.Battle) && source.Snapshot.Round == 2 && state.Latest.Round == 2, "targeted second battle", 65);
                    if (failed) yield break;
                    if (inputReview != null)
                    {
                        yield return inputReview.SixAtBridge();
                        if (failed) yield break;
                    }
                    // Let the host finish rendered assertions before it returns everyone to Lobby.
                    else yield return Until(() => Phase(MatchPhase.Lobby), "host targeted UI completion", 100);
                }
                if (!failed)
                    Log("PASS");
            }
            finally
            {
                state.ReplyReceived -= OnReply;
            }
        }

        private bool Phase(MatchPhase phase) => source.Snapshot.Phase == phase;
        private bool FrameIn(MatchPhase phase) => Phase(phase) && state.Latest.Squads != null &&
            state.Latest.Round == 1 && state.Latest.Phase == (byte)phase;

        private void OnReply(OrderResult result)
        {
            lastReply = result;
            replies++;
        }

        private void Send(int round, uint sequence, int squad, SquadOrder order, Vector2 destination, int target) =>
            state.SendOrderWithSequence(round, sequence, new UnitId(squad), order, destination,
                target > 0 ? new UnitId(target) : (UnitId?)null);

        private IEnumerator Place(int squad, Vector2 point, OrderResult expected)
        {
            if (failed) yield break;
            int before = replies;
            state.SendPlacementWithSequence(1, ++request, new UnitId(squad), point);
            yield return Until(() => replies > before, "deployment reply", 5);
            if (!failed && lastReply != expected)
                Fail($"placement #{squad}: expected {expected}, received {lastReply}");
            if (!failed)
                Log($"placement #{squad}: {lastReply}");
        }

        private IEnumerator Ask(int round, uint sequence, int squad, SquadOrder order, Vector2 destination,
            int target, OrderResult expected, OrderResult? alsoAllowed = null)
        {
            if (failed) yield break;
            int before = replies;
            Send(round, sequence, squad, order, destination, target);
            yield return Until(() => replies > before, $"reply {sequence}", 5);
            if (!failed && lastReply != expected && lastReply != alsoAllowed)
                Fail($"order {sequence}: expected {expected}, received {lastReply}");
            if (!failed)
                Log($"order {sequence}: {lastReply}");
        }

        private IEnumerator Until(Func<bool> ready, string label, float timeout)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (!failed && !ready() && Time.realtimeSinceStartup < end)
                yield return null;
            if (!failed && !ready())
                Fail(label);
        }

        private void Fail(string detail)
        {
            failed = true;
            fail("Combat: " + detail);
        }

        private void Log(string detail) => Debug.Log($"[Saban Combat Smoke] slot={slot} {detail}");
    }
}
