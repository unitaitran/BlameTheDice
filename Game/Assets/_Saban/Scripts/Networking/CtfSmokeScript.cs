using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Saban.Core;
using Saban.Ctf;
using Saban.Presentation;
using System.Text;
using UnityEngine;

namespace Saban.Networking
{
    /// <summary>
    /// Step 06 diagnostic (-saban-ctf-checks): in a six-player LAN smoke run every process plays a scripted part in
    /// each Capture the Flag run, using only the intents a player can send, and checks what the server broadcasts.
    /// Slots follow join order: 1 is the host. Run 1 covers contention, wrong avatar, a replayed RequestId, a tag,
    /// rate limiting and actions after the deadline; later runs prove that reloading the arena starts clean; in the
    /// last run slot 6 quits while carrying a flag.
    /// </summary>
    internal sealed class CtfSmokeScript
    {
        private const float MoveInterval = .05f;
        private const float StepTimeout = 9;

        // Paths from each home to the nearest flag that stay clear of the benches.
        private static readonly Dictionary<int, (int Flag, Vector2[] Route)> Routes = new Dictionary<int, (int, Vector2[])>
        {
            [1] = (2, new[] { new Vector2(1.5f, -4.4f), new Vector2(1.5f, -2.3f), new Vector2(.5f, -.5f) }),
            [2] = (3, new[] { new Vector2(5.4f, -1.3f), new Vector2(2.45f, -.95f) }),
            [3] = (3, new[] { new Vector2(5.4f, 1.3f), new Vector2(2.45f, .95f) }),
            [4] = (2, new[] { new Vector2(1.5f, 4.4f), new Vector2(1.5f, 2.3f), new Vector2(.5f, .5f) }),
            [5] = (1, new[] { new Vector2(-5.4f, 1.3f), new Vector2(-2.45f, .95f) }),
            [6] = (1, new[] { new Vector2(-5.4f, -1.3f), new Vector2(-2.45f, -.95f) })
        };

        private readonly NetworkBootstrap source;
        private readonly CtfNetworkState state;
        private readonly Action<string> fail;
        private readonly double duration;
        private readonly Dictionary<ulong, CtfCommandResult> answers = new Dictionary<ulong, CtfCommandResult>();
        private bool replayTried;
        private readonly Dictionary<(ulong, ulong), DraftReply> draftAnswers = new Dictionary<(ulong, ulong), DraftReply>();
        private int slot, round;
        private double runStart;

        public CtfSmokeScript(NetworkBootstrap source, Action<string> fail, double duration)
        {
            this.source = source;
            this.fail = fail;
            this.duration = duration;
            state = source.Ctf;
            state.ActionAnswered += (id, outcome) => answers[id] = outcome;
            source.Draft.ReplyReceived += (low, high, reply) => draftAnswers[(low, high)] = reply;
        }

        public bool Failed { get; private set; }
        /// <summary>Slot 6 in the last run: the caller ends the process while it still carries a flag.</summary>
        public bool LeftMatch { get; private set; }

        public IEnumerator RunMatch()
        {
            source.ExternalCtfInput = true;
            slot = source.Snapshot.LocalSlot;
            for (round = 1; round <= MatchRules.Mvp.Rounds; round++)
            {
                yield return BeginRun();
                if (Failed)
                    yield break;
                yield return Part();
                if (Failed || LeftMatch)
                    yield break;
                yield return EndRun();
                if (Failed)
                    yield break;
                yield return DraftRun();
                if (Failed)
                    yield break;
            }

            round = MatchRules.Mvp.Rounds;
            yield return Until(() => source.Snapshot.Phase == MatchPhase.FinalResults, "final results phase", 150);
            if (!Failed)
                Log("every run checked; phase=FinalResults");
        }

        // ---- run frame ------------------------------------------------------------------------------

        private IEnumerator BeginRun()
        {
            yield return Until(() => source.Snapshot.Phase == MatchPhase.CaptureTheFlag && source.Snapshot.Round == round &&
                source.Snapshot.InputEnabled && Fresh, $"run {round} start", 150);
            if (Failed)
                yield break;

            CtfNetSnapshot first = state.Latest;
            runStart = first.EndsAt - duration;
            // Scripts act from runStart + 1 s, so a snapshot older than that shows the untouched start state.
            if (first.ServerTime >= runStart + 1)
            {
                Fail($"run {round} first snapshot too late to check the start");
                yield break;
            }
            bool clean = first.Players.Length == 6 && first.Players.All(p => p.Score == 0 && p.Carried == 0 &&
                p.Connected && !p.Stunned && (p.Position - CtfArena.Home(p.Slot)).sqrMagnitude < 1e-4f) &&
                first.Flags.Length == CtfArena.FlagCount && first.Flags.All(f => f.State == CtfFlagState.AtSpawn &&
                f.Carrier == 0 && (f.Position - CtfArena.Spawn(f.Id)).sqrMagnitude < 1e-4f) && !first.Finished &&
                state.Result.Round != round;
            if (!clean)
            {
                Fail($"run {round} did not start clean");
                yield break;
            }
            Log(string.Format(CultureInfo.InvariantCulture, "run {0} clean start; ends {1:F3}", round, first.EndsAt));
            yield return UntilTime(runStart + 1);
        }

        private IEnumerator EndRun()
        {
            yield return Until(() => state.Result.Round == round && state.Result.Present != 0, $"run {round} result",
                (float)duration + 10);
            if (Failed)
                yield break;

            CtfNetResult result = state.Result;
            Log($"round {round} final {result}");
            int[] s = Enumerable.Range(1, 6).Select(result.Score).ToArray();
            bool expected = result.Present == 0b111111 && round switch
            {
                1 => s[0] == 1 && s[1] + s[2] == 1 && s[3] == 0 && s[4] == 2 && s[5] == 0,
                2 => s.SequenceEqual(new[] { 1, 0, 0, 0, 0, 1 }),
                3 => s.SequenceEqual(new[] { 0, 1, 0, 1, 0, 0 }),
                5 => s.SequenceEqual(new[] { 0, 0, 1, 0, 0, 0 }),
                6 => s.SequenceEqual(new[] { 0, 0, 0, 0, 0, 1 }),
                _ => s.All(score => score == 0)
            };
            if (!expected)
                Fail($"round {round} result {result} differs from the script");
        }

        private IEnumerator Part()
        {
            switch (round, slot)
            {
                case (1, 1): return Deliver();
                case (1, 2):
                case (1, 3): return Contend();
                case (1, 4): return HoldPastDeadline();
                case (1, 5): return DeliverTwiceWithReplay();
                case (1, 6): return Flood();
                case (2, 1):
                case (2, 6):
                case (3, 2):
                case (3, 4):
                case (5, 3): return Deliver();
                case (6, 6): return DeliverThenLeave();
                case (6, _): return WatchLeaver();
                default: return Idle();
            }
        }

        // ---- parts ----------------------------------------------------------------------------------

        private static IEnumerator Idle()
        {
            yield break;
        }

        private IEnumerator Deliver()
        {
            (int flag, Vector2[] route) = Routes[slot];
            yield return Until(() => Flag(flag).State == CtfFlagState.AtSpawn, $"flag {flag} at spawn", 12);
            if (Failed)
                yield break;
            yield return Go(route);
            if (Failed)
                yield break;
            yield return Ask(CtfAction.Pickup, slot, 0, CtfCommandResult.Accepted, $"pickup flag {flag}");
            if (Failed)
                yield break;
            yield return Carry(route.Reverse().Append(CtfArena.Home(slot)).ToArray(), $"flag {flag}");
        }

        private IEnumerator Carry(Vector2[] path, string what)
        {
            int before = Me.Score;
            yield return Go(path);
            if (Failed)
                yield break;
            yield return Until(() => Me.Score == before + 1 && Me.Carried == 0, $"delivery of {what} scored", 6);
            if (!Failed)
                Log($"delivered {what}; score {Me.Score}");
        }

        /// <summary>Slots 2 and 3 ask for flag 3 at the same server time; exactly one may win it.</summary>
        private IEnumerator Contend()
        {
            float side = slot == 2 ? -1 : 1;
            int rival = 5 - slot;
            Vector2 post = new Vector2(2.45f, .95f * side);
            yield return Go(new[] { new Vector2(5.4f, 1.3f * side), post }, .2f);
            if (Failed)
                yield break;
            yield return UntilTime(runStart + 4.5);

            CtfCommandResult outcome = CtfCommandResult.Stale;
            yield return Ask(CtfAction.Pickup, slot, 0, null, "contended pickup of flag 3", (_, got) => outcome = got);
            if (Failed)
                yield break;

            if (outcome == CtfCommandResult.Accepted)
            {
                Log("won the contention for flag 3; holding still");
                yield return Until(() => Me.Carried == 0, "tag by the rival", 10);
                if (Failed)
                    yield break;
                if (Flag(3).State != CtfFlagState.Dropped)
                {
                    Fail("flag 3 not dropped after the tag");
                    yield break;
                }
                yield return Ask(CtfAction.Pickup, slot, 0, CtfCommandResult.Refused, "regrab right after the tag");
                yield break;
            }
            if (outcome != CtfCommandResult.Refused)
            {
                Fail($"contended pickup answered {outcome}");
                yield break;
            }

            Log("lost the contention for flag 3");
            yield return Until(() => Player(rival).Carried == 3, "rival carries flag 3", 3);
            if (Failed)
                yield break;
            yield return Ask(CtfAction.Pickup, rival, 0, CtfCommandResult.WrongOwner, "pickup for the rival's avatar");
            if (Failed)
                yield break;
            yield return Ask(CtfAction.Tag, rival, 0, CtfCommandResult.WrongOwner, "tag for the rival's avatar");
            if (Failed)
                yield break;

            outcome = CtfCommandResult.Stale;
            for (int attempt = 0; attempt < 4 && outcome != CtfCommandResult.Accepted; attempt++)
            {
                if (attempt > 0)
                    yield return new WaitForSecondsRealtime(1.3f); // tag cooldown 1.2 s
                Vector2 target = Player(rival).Position;
                Vector2 stand = target + (Me.Position - target).normalized * .75f;
                yield return Go(new[] { stand }, .2f);
                if (Failed)
                    yield break;
                // Stopping can overshoot and leave the avatar facing away; turn toward the carrier with a tiny
                // input (the tag needs the carrier inside a 90° arc) and let it reach the server first.
                state.SendMove((Player(rival).Position - Me.Position).normalized * .03f);
                yield return new WaitForSecondsRealtime(.15f);
                yield return Ask(CtfAction.Tag, slot, 0, null, "tag the carrier", (_, got) => outcome = got);
                if (Failed)
                    yield break;
            }
            if (outcome != CtfCommandResult.Accepted)
            {
                Fail("tag never landed");
                yield break;
            }

            yield return Until(() => Flag(3).State == CtfFlagState.Dropped, "flag 3 dropped", 3);
            if (Failed)
                yield break;
            Vector2 drop = Flag(3).Position;
            yield return Go(new[] { drop + (Me.Position - drop).normalized * .5f }, .25f);
            if (Failed)
                yield break;
            yield return Ask(CtfAction.Pickup, slot, 0, CtfCommandResult.Accepted, "pickup of the dropped flag");
            if (Failed)
                yield break;
            yield return Carry(new[] { post, new Vector2(5.4f, 1.3f * side), CtfArena.Home(slot) }, "flag 3 after the tag");
        }

        /// <summary>Slot 4 takes flag 2 once it respawns and still holds it when time runs out.</summary>
        private IEnumerator HoldPastDeadline()
        {
            (int flag, Vector2[] route) = Routes[slot];
            yield return Until(() => Player(1).Score >= 1 && Flag(flag).State == CtfFlagState.AtSpawn,
                "flag 2 back after the host delivered it", 14);
            if (Failed)
                yield break;
            yield return Go(route);
            if (Failed)
                yield break;
            yield return Ask(CtfAction.Pickup, slot, 0, CtfCommandResult.Accepted, "pickup flag 2 to hold");
            if (Failed)
                yield break;

            double ends = state.Latest.EndsAt;
            yield return Until(() => source.ServerTime >= ends + .2 && state.Latest.Finished, "deadline", (float)duration + 5);
            if (Failed)
                yield break;
            Vector2 held = Me.Position;
            yield return Ask(CtfAction.Pickup, slot, 0, CtfCommandResult.Late, "action after the deadline");
            if (Failed)
                yield break;

            // Walking into the home zone after the deadline must neither move the avatar nor score.
            Vector2 home = (CtfArena.Home(slot) - held).normalized;
            float stop = Time.realtimeSinceStartup + 1.2f;
            while (Time.realtimeSinceStartup < stop)
            {
                state.SendMove(home);
                yield return new WaitForSecondsRealtime(MoveInterval);
            }
            if (!Fresh || (Me.Position - held).sqrMagnitude > 1e-4f || Me.Score != 0)
            {
                Fail("moved or scored after the deadline");
                yield break;
            }
            Log("late action refused; walking home after the deadline moved nothing and scored nothing");
        }

        /// <summary>Slot 5 resends an accepted RequestId, then delivers flag 1 twice.</summary>
        private IEnumerator DeliverTwiceWithReplay()
        {
            (int flag, Vector2[] route) = Routes[slot];
            yield return Go(route);
            if (Failed)
                yield break;
            ulong first = 0;
            yield return Ask(CtfAction.Pickup, slot, 0, CtfCommandResult.Accepted, "pickup flag 1", (id, _) => first = id);
            if (Failed)
                yield break;
            yield return Ask(CtfAction.Pickup, slot, first, CtfCommandResult.Replay, "same RequestId again");
            if (Failed)
                yield break;
            yield return Carry(route.Reverse().Append(CtfArena.Home(slot)).ToArray(), $"flag {flag}");
            if (Failed)
                yield break;
            yield return Until(() => Flag(flag).State == CtfFlagState.Respawning, "flag 1 respawning", 2);
            if (!Failed)
                yield return Deliver();
        }

        /// <summary>Slot 6 sends ten actions at once; the server must rate-limit most of them.</summary>
        private IEnumerator Flood()
        {
            ulong[] ids = Enumerable.Range(0, 10).Select(_ => state.SendAction(CtfAction.Tag, slot)).ToArray();
            yield return Until(() => ids.All(answers.ContainsKey), "answers to the action flood", 4);
            if (Failed)
                yield break;
            int limited = ids.Count(id => answers[id] == CtfCommandResult.RateLimited);
            int accepted = ids.Count(id => answers[id] == CtfCommandResult.Accepted);
            Log($"action flood: {limited} of 10 rate-limited, {accepted} accepted");
            if (limited < 5 || accepted != 0)
                Fail("action flood was not rate-limited");
        }

        /// <summary>Slot 6 scores once, picks flag 1 up again and leaves the match with it.</summary>
        private IEnumerator DeliverThenLeave()
        {
            yield return Deliver();
            if (Failed)
                yield break;
            (int flag, Vector2[] route) = Routes[slot];
            yield return Until(() => Flag(flag).State == CtfFlagState.AtSpawn, "flag 1 respawned", 4);
            if (Failed)
                yield break;
            yield return Go(route);
            if (Failed)
                yield break;
            yield return Ask(CtfAction.Pickup, slot, 0, CtfCommandResult.Accepted, "pickup flag 1 before leaving");
            if (Failed)
                yield break;
            // Give the other peers a few snapshots of the carry before the process ends.
            yield return new WaitForSecondsRealtime(1);
            Log("leaving the match while carrying flag 1");
            LeftMatch = true;
        }

        private IEnumerator WatchLeaver()
        {
            yield return Until(() => Player(6).Carried == 1 && Player(6).Score == 1, "slot 6 scored and carries flag 1",
                (float)duration);
            if (Failed)
                yield break;
            yield return Until(() => !Player(6).Connected, "slot 6 disconnect", 15);
            if (Failed)
                yield break;
            yield return Until(() => Flag(1).State == CtfFlagState.Dropped && Flag(1).Carrier == 0 &&
                Player(6).Carried == 0, "flag 1 dropped by the leaver", 3);
            if (Failed)
                yield break;
            Vector2 at = Flag(1).Position;
            if (Player(6).Score != 1 || !CtfArena.IsWalkable(at, CtfArena.PlayerRadius))
            {
                Fail("leaver lost its score or dropped the flag out of bounds");
                yield break;
            }
            Log(string.Format(CultureInfo.InvariantCulture,
                "slot 6 left; flag 1 dropped at ({0:F2},{1:F2}); slot 6 keeps score 1", at.x, at.y));
        }

        // ---- draft (step 07) ------------------------------------------------------------------------

        private DraftNetSnapshot DraftNow => source.Draft.Latest;

        private bool DraftOpen => source.Snapshot.Phase == MatchPhase.Draft && DraftNow.Active && DraftNow.Round == round &&
            DraftNow.Turns != null;

        /// <summary>
        /// Every peer plays its own draft turns at once, except slot 6 in round 1, which idles so its turns time out.
        /// Round 1 also sends an out-of-turn request, a replayed RequestId and a purchase without enough tickets;
        /// round 2 returns a starting scout. Afterwards each peer checks the stock and logs a summary to compare.
        /// </summary>
        private IEnumerator DraftRun()
        {
            yield return Until(() => DraftOpen, $"draft {round} start", 30);
            if (Failed)
                yield break;
            DraftNetSnapshot first = DraftNow;
            Log($"draft {round} awards {Slots(first.Awards)} order {string.Join(">", first.Turns)}");
            if (first.Turns.Length != 2 * CountRoster(first))
            {
                Fail("draft turn count is not 2N");
                yield break;
            }

            var handled = new HashSet<int>();
            bool outOfTurnSent = false, mortarTried = false, returned = false;
            while (source.Snapshot.Phase == MatchPhase.Draft && DraftOpen && DraftNow.Turn < DraftNow.Turns.Length)
            {
                DraftNetSnapshot now = DraftNow;
                int turn = now.Turn;
                bool open = source.ServerTime >= now.TurnStartsAt;
                if (round == 1 && turn == 0 && open && !outOfTurnSent && now.Turns.Length > 1 && now.Turns[1] == slot &&
                    now.Turns[0] != slot)
                {
                    outOfTurnSent = true;
                    yield return AskDraft(0, UnitKind.Infantry, 0, 0, Guid.NewGuid(), DraftReply.WrongTurn, "buy out of turn");
                }
                else if (round == 2 && slot == 3 && !returned)
                {
                    returned = true;
                    yield return ReturnScout();
                }
                else if (open && now.Turns[turn] == slot && handled.Add(turn))
                {
                    if (round == 1 && slot == 6)
                    {
                        Log($"draft {round} idles on turn {turn + 1}");
                    }
                    else
                    {
                        if (round == 1 && turn == 0)
                            yield return new WaitForSecondsRealtime(1); // room for the out-of-turn request
                        if (round == 1 && now.Tickets[slot] < UnitCatalog.Mvp[UnitKind.Mortar].Cost && !mortarTried)
                        {
                            mortarTried = true;
                            yield return AskDraft(0, UnitKind.Mortar, 0, turn, Guid.NewGuid(), DraftReply.NotEnoughTickets,
                                "mortar without enough tickets");
                        }
                        yield return MyDraftTurn(turn);
                    }
                }
                if (Failed)
                    yield break;
                yield return null;
            }

            yield return Until(() => source.Snapshot.Phase != MatchPhase.Draft, $"draft {round} end", 80);
            if (Failed)
                yield break;
            DraftNetSnapshot last = DraftNow;
            string problem = CheckStock(last, CountRoster(first));
            Log($"draft {round} summary {DraftSummary(last)}");
            if (problem != null)
                Fail(problem);
        }

        /// <summary>
        /// Buys the round's preferred kind, falling back to engineers and mortars when it is sold out or refused, so
        /// later rounds reach the army limits; passes when nothing can be bought.
        /// </summary>
        private IEnumerator MyDraftTurn(int turn)
        {
            UnitKind preferred = round % 2 == 0 ? UnitKind.Scout : UnitKind.Infantry;
            foreach (UnitKind kind in new[] { preferred, UnitKind.Engineer, UnitKind.Mortar })
            {
                if (DraftNow.Tickets[slot] < UnitCatalog.Mvp[kind].Cost || DraftNow.Turn != turn)
                    continue;
                Guid request = Guid.NewGuid();
                DraftReply reply = DraftReply.None;
                yield return AskDraft(0, kind, 0, turn, request, null, $"buy {kind}", got => reply = got);
                if (Failed)
                    yield break;
                if (reply == DraftReply.Bought)
                {
                    if (round == 1 && !replayTried)
                    {
                        replayTried = true;
                        int owned = Owned(DraftNow, slot), left = DraftNow.Tickets[slot];
                        yield return AskDraft(0, kind, 0, turn, request, DraftReply.Bought, "same RequestId again");
                        yield return new WaitForSecondsRealtime(.3f);
                        if (!Failed && (Owned(DraftNow, slot) != owned || DraftNow.Tickets[slot] != left))
                            Fail("a replayed draft request bought a second unit");
                    }
                    yield break;
                }
            }
            yield return AskDraft(1, UnitKind.Infantry, 0, turn, Guid.NewGuid(), DraftReply.Passed, "pass");
        }

        private IEnumerator ReturnScout()
        {
            DraftNetSnapshot now = DraftNow;
            int scout = -1;
            for (int i = 0; i < now.Kind.Length; i++)
                if (now.Owner[i] == slot && now.Home[i] == 0 && now.Kind[i] == (byte)UnitKind.Scout &&
                    now.State[i] == (byte)UnitState.PendingDeployment)
                    scout = i + 1;
            if (scout < 0)
            {
                Fail("no starting scout to return");
                yield break;
            }
            int tickets = now.Tickets[slot];
            yield return AskDraft(2, UnitKind.Scout, scout, 0, Guid.NewGuid(), DraftReply.Returned, $"return scout #{scout}");
            if (Failed)
                yield break;
            yield return Until(() => DraftNow.Owner[scout - 1] == 0, "returned scout back in stock", 3);
            if (!Failed && (DraftNow.Tickets[slot] != tickets || DraftNow.State[scout - 1] != (byte)UnitState.Available))
                Fail("returning a unit refunded tickets or left it out of stock");
        }

        private IEnumerator AskDraft(byte action, UnitKind kind, int unit, int turn, Guid request, DraftReply? expected,
            string label, Action<DraftReply> answered = null)
        {
            byte[] bytes = request.ToByteArray();
            var key = (BitConverter.ToUInt64(bytes, 0), BitConverter.ToUInt64(bytes, 8));
            draftAnswers.Remove(key);
            yield return new WaitForSecondsRealtime(.2f); // stays under the server's 6 requests a second
            source.Draft.Send(action, kind, unit, turn, request);
            yield return Until(() => draftAnswers.ContainsKey(key), $"answer to {label}", 3);
            if (Failed)
                yield break;
            DraftReply reply = draftAnswers[key];
            Log($"draft {round} {label}: turn {turn + 1} -> {reply}");
            if (expected.HasValue && reply != expected.Value)
            {
                Fail($"draft {label} answered {reply}, expected {expected.Value}");
                yield break;
            }
            answered?.Invoke(reply);
        }

        private static int CountRoster(DraftNetSnapshot snapshot) => snapshot.Turns.Distinct().Count();

        private static int Owned(DraftNetSnapshot snapshot, int player) => snapshot.Owner.Count(owner => owner == player);

        private static string CheckStock(DraftNetSnapshot snapshot, int players)
        {
            if (snapshot.Kind.Length != 7 * players)
                return $"stock holds {snapshot.Kind.Length} UnitIds, expected 7N = {7 * players}";
            for (int player = 1; player <= 6; player++)
            {
                int squads = 0, manpower = 0;
                for (int i = 0; i < snapshot.Kind.Length; i++)
                    if (snapshot.Owner[i] == player)
                    {
                        squads++;
                        manpower += UnitCatalog.Mvp[(UnitKind)snapshot.Kind[i]].Manpower;
                    }
                if (squads > MatchRules.Mvp.MaxSquads || manpower > MatchRules.Mvp.MaxManpower ||
                    snapshot.Tickets[player] > MatchRules.Mvp.TicketCap)
                    return $"slot {player} exceeds a limit: {squads} squads, {manpower} manpower, {snapshot.Tickets[player]} tickets";
            }
            for (int i = 0; i < snapshot.Kind.Length; i++)
                if ((snapshot.State[i] == (byte)UnitState.Available) != (snapshot.Owner[i] == 0))
                    return $"unit #{i + 1} has state {(UnitState)snapshot.State[i]} with owner {snapshot.Owner[i]}";
            return null;
        }

        private static string DraftSummary(DraftNetSnapshot snapshot)
        {
            var text = new StringBuilder();
            text.Append("tickets ").Append(Slots(snapshot.Tickets)).Append(" units");
            for (int player = 1; player <= 6; player++)
            {
                int count = Owned(snapshot, player);
                if (count > 0)
                    text.Append(' ').Append(player).Append(':').Append(count);
            }
            text.Append(" stock ").Append(snapshot.Owner.Count(owner => owner == 0)).Append('/').Append(snapshot.Kind.Length);
            return text.ToString();
        }

        private static string Slots(byte[] values) =>
            string.Join(",", Enumerable.Range(1, 6).Where(i => i < values.Length).Select(i => $"{i}:{values[i]}"));

        // ---- helpers --------------------------------------------------------------------------------

        private bool Fresh => state.Latest.Players != null && state.Latest.Round == round &&
            source.Snapshot.Round == round;

        private CtfNetPlayer Me => Player(slot);

        private CtfNetPlayer Player(int which)
        {
            if (Fresh)
                foreach (CtfNetPlayer player in state.Latest.Players)
                    if (player.Slot == which)
                        return player;
            return default;
        }

        private CtfNetFlag Flag(int id)
        {
            if (Fresh)
                foreach (CtfNetFlag flag in state.Latest.Flags)
                    if (flag.Id == id)
                        return flag;
            return default;
        }

        /// <summary>Steers through the points with movement intents, reading the server's snapshots.</summary>
        private IEnumerator Go(IEnumerable<Vector2> points, float tolerance = .3f)
        {
            foreach (Vector2 target in points)
            {
                float end = Time.realtimeSinceStartup + StepTimeout, next = 0;
                while (true)
                {
                    if (!Fresh)
                    {
                        Fail("lost the run while moving");
                        yield break;
                    }
                    Vector2 delta = target - Me.Position;
                    if (delta.magnitude < tolerance)
                        break;
                    if (Time.realtimeSinceStartup > end)
                    {
                        Fail(string.Format(CultureInfo.InvariantCulture, "could not reach ({0:F2},{1:F2}) from ({2:F2},{3:F2})",
                            target.x, target.y, Me.Position.x, Me.Position.y));
                        yield break;
                    }
                    if (Time.realtimeSinceStartup >= next)
                    {
                        // Slow down near the point; snapshots trail the server by a few frames.
                        state.SendMove(delta / Mathf.Max(delta.magnitude, .6f));
                        next = Time.realtimeSinceStartup + MoveInterval;
                    }
                    yield return null;
                }
            }

            // Movement is unreliable: repeat the stop over a few frames.
            for (int i = 0; i < 3; i++)
            {
                state.SendMove(Vector2.zero);
                yield return null;
            }
        }

        /// <summary>Sends one action (a new RequestId unless one is given) and waits for the server's answer.</summary>
        private IEnumerator Ask(CtfAction action, int avatar, ulong requestId, CtfCommandResult? expected, string label,
            Action<ulong, CtfCommandResult> answered = null)
        {
            ulong id = requestId;
            if (id == 0)
                id = state.SendAction(action, avatar);
            else
                state.SendAction(action, avatar, id);
            yield return Until(() => answers.ContainsKey(id), $"answer to {label}", 3);
            if (Failed)
                yield break;

            CtfCommandResult outcome = answers[id];
            answers.Remove(id);
            Log($"{label}: {action} avatar={avatar} request={id} -> {outcome}");
            if (expected.HasValue && outcome != expected.Value)
            {
                Fail($"{label} answered {outcome}, expected {expected.Value}");
                yield break;
            }
            answered?.Invoke(id, outcome);
        }

        private IEnumerator UntilTime(double serverTime)
        {
            while (source.ServerTime < serverTime)
                yield return null;
        }

        private IEnumerator Until(Func<bool> condition, string label, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < end)
                yield return null;
            if (!condition())
                Fail("timed out waiting for " + label);
        }

        private void Log(string message) =>
            Debug.Log(string.Format(CultureInfo.InvariantCulture, "[Saban CTF Smoke] slot={0} t={1:F3} {2}", slot,
                source.ServerTime - runStart, message));

        private void Fail(string message)
        {
            if (Failed)
                return;
            Failed = true;
            fail($"CTF slot {slot} run {round}: {message}");
        }
    }
}
