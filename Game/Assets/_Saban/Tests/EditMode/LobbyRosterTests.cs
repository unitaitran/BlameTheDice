using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Saban.Core;

namespace Saban.Tests
{
    public sealed class LobbyRosterTests
    {
        private int tokenCounter;

        private LobbyRoster NewLobby() => new LobbyRoster(MatchRules.Mvp, () =>
        {
            var token = new byte[LobbyRoster.ReconnectTokenBytes];
            BitConverter.GetBytes(++tokenCounter).CopyTo(token, 0);
            return token;
        });

        private static LobbySeat Join(LobbyRoster lobby, string name = "P", bool activate = true)
        {
            Assert.That(lobby.TryReserve(Guid.NewGuid(), name, 0, out LobbySeat seat), Is.EqualTo(LobbyRejection.None));
            if (activate)
                Assert.That(lobby.Activate(seat.Slot), Is.True);
            return seat;
        }

        [Test]
        public void ReconnectKeepsOneStableSeatAndRejectsWrongMatchTokenAndDoubleClaims()
        {
            LobbyRoster lobby = NewLobby();
            LobbySeat[] people = Enumerable.Range(0, 6).Select(_ => Join(lobby)).ToArray();
            foreach (var seat in people) lobby.SetReady(seat.Slot, true);
            var host = people[0];
            var guest = people[3];
            Assert.That(lobby.Start(host.Slot, host.Slot, Guid.NewGuid(), 7), Is.EqualTo(LobbyRejection.None));
            var match = lobby.Started.Match;
            byte[] token = lobby.CopyReconnectToken(guest.Slot);
            lobby.Release(guest.Slot, 300);
            Assert.That(lobby.ReserveReconnect(new MatchId(Guid.NewGuid()), guest.Slot, token, 301), Is.False);
            Assert.That(lobby.ReserveReconnect(match, guest.Slot, lobby.CopyReconnectToken(host.Slot), 301), Is.False);
            Assert.That(lobby.ReserveReconnect(match, guest.Slot, token, 302), Is.True);
            Assert.That(lobby.ReserveReconnect(match, guest.Slot, token, 302), Is.False);
            Assert.That(lobby.TryReserve(Guid.NewGuid(), "New", 303, out _), Is.EqualTo(LobbyRejection.MatchInProgress));
            Assert.That(lobby.Occupied, Is.EqualTo(6));
            Assert.That(lobby.ActivateReconnect(guest.Slot, 304), Is.True);
            Assert.That(lobby.TryGetSeat(guest.Slot, out var same), Is.True);
            Assert.That(same, Is.SameAs(guest));
            Assert.That(lobby.Started.Match, Is.EqualTo(match));
        }

        [Test]
        public void ReconnectTimeoutDoesNotExtendOriginalReservationOrOpenMidMatchSlot()
        {
            LobbyRoster lobby = NewLobby();
            var host = Join(lobby);
            var guest = Join(lobby);
            lobby.SetReady(host.Slot, true);
            lobby.SetReady(guest.Slot, true);
            lobby.Start(host.Slot, host.Slot, Guid.NewGuid(), 7);
            var match = lobby.Started.Match;
            byte[] token = lobby.CopyReconnectToken(guest.Slot);
            lobby.Release(guest.Slot, 100);
            Assert.That(lobby.ReserveReconnect(match, guest.Slot, token, 105), Is.True);
            Assert.That(lobby.ExpireReconnect(120, 15), Is.EqualTo(new[] { guest.Slot }));
            Assert.That(lobby.ReserveReconnect(match, guest.Slot, token, 159), Is.True);
            Assert.That(lobby.ExpireReconnect(160, 15), Is.EqualTo(new[] { guest.Slot }));
            Assert.That(guest.State, Is.EqualTo(LobbySlotState.Departed));
            Assert.That(lobby.ActivateReconnect(guest.Slot, 160), Is.False);
            Assert.That(lobby.ReserveReconnect(match, guest.Slot, token, 160), Is.False);
            Assert.That(lobby.TryReserve(Guid.NewGuid(), "Late", 161, out _), Is.EqualTo(LobbyRejection.MatchInProgress));
            lobby.ReturnToLobby();
            Assert.That(Join(lobby).Slot, Is.EqualTo(guest.Slot));
        }

        [Test]
        public void PendingSeatsCountTowardTheSixPlayerCapIncludingTheHost()
        {
            LobbyRoster lobby = NewLobby();
            Join(lobby, "Host");
            for (int index = 0; index < 5; index++)
                Join(lobby, "Guest", activate: index % 2 == 0);

            Assert.That(lobby.Seats.Count(seat => seat.State == LobbySlotState.Pending), Is.EqualTo(2));
            Assert.That(lobby.TryReserve(Guid.NewGuid(), "Seventh", 0, out LobbySeat seventh),
                Is.EqualTo(LobbyRejection.Full));
            Assert.That(seventh, Is.Null);
            Assert.That(lobby.Occupied, Is.EqualTo(MatchRules.Mvp.MaxPlayers));
        }

        [Test]
        public void GeneralsDefaultBySlotAndMayBeShared()
        {
            LobbyRoster lobby = NewLobby();
            LobbySeat host = Join(lobby, "Host");
            LobbySeat guest = Join(lobby, "Guest");
            LobbySeat pending = Join(lobby, "Slow", activate: false);
            Assert.That(new[] { host.Character, guest.Character, pending.Character }, Is.EqualTo(new[] { 0, 1, 2 }));

            Assert.That(lobby.SetCharacter(guest.Slot, host.Character), Is.EqualTo(LobbyRejection.None));
            Assert.That(guest.Character, Is.EqualTo(host.Character), "two players may lead the same general");
            Assert.That(lobby.SetCharacter(pending.Slot, 9), Is.EqualTo(LobbyRejection.UnknownSlot));
            Assert.That(lobby.SetCharacter(guest.Slot, MatchRules.Mvp.CharacterCount), Is.EqualTo(LobbyRejection.InvalidRequest));
            Assert.That(lobby.SetCharacter(guest.Slot, -1), Is.EqualTo(LobbyRejection.InvalidRequest));
            Assert.That(guest.Character, Is.EqualTo(0));
        }
        [Test]
        public void ReadyPlayersMustCancelBeforeChangingAndCharactersLockAtStart()
        {
            LobbyRoster lobby = NewLobby();
            LobbySeat host = Join(lobby, "Host");
            LobbySeat guest = Join(lobby, "Guest");
            lobby.SetReady(guest.Slot, true);
            Assert.That(lobby.SetCharacter(guest.Slot, 5), Is.EqualTo(LobbyRejection.ChangeWhileReady));
            Assert.That(lobby.SetCharacter(guest.Slot, guest.Character), Is.EqualTo(LobbyRejection.None));
            lobby.SetReady(guest.Slot, false);
            Assert.That(lobby.SetCharacter(guest.Slot, 5), Is.EqualTo(LobbyRejection.None));

            lobby.SetReady(host.Slot, true);
            lobby.SetReady(guest.Slot, true);
            Assert.That(lobby.Start(host.Slot, host.Slot, Guid.NewGuid(), 7), Is.EqualTo(LobbyRejection.None));
            Assert.That(lobby.SetCharacter(host.Slot, 6), Is.EqualTo(LobbyRejection.NotInLobby));
            lobby.ReturnToLobby();
            Assert.That(guest.Character, Is.EqualTo(5), "characters survive the return to the lobby");
        }

        [Test]
        public void ExpiredPendingSeatAndLeaverFreeTheLowestSlotForTheNextJoin()
        {
            LobbyRoster lobby = NewLobby();
            Join(lobby);
            LobbySeat leaver = Join(lobby);
            Join(lobby);
            Assert.That(lobby.TryReserve(Guid.NewGuid(), "Slow", 5, out LobbySeat slow), Is.EqualTo(LobbyRejection.None));

            lobby.Release(leaver.Slot);
            Assert.That(lobby.ExpirePending(19.9, 15), Is.Empty);
            Assert.That(lobby.ExpirePending(20, 15), Is.EqualTo(new[] { slow.Slot }));

            Assert.That(Join(lobby).Slot.Value, Is.EqualTo(2));
            Assert.That(Join(lobby).Slot.Value, Is.EqualTo(4));
        }

        [Test]
        public void DuplicateIdentityIsRefusedWhilePendingOrActive()
        {
            LobbyRoster lobby = NewLobby();
            var identity = Guid.NewGuid();
            Assert.That(lobby.TryReserve(identity, "A", 0, out LobbySeat first), Is.EqualTo(LobbyRejection.None));
            Assert.That(lobby.TryReserve(identity, "B", 0, out _), Is.EqualTo(LobbyRejection.DuplicateIdentity));
            lobby.Activate(first.Slot);
            Assert.That(lobby.TryReserve(identity, "B", 0, out _), Is.EqualTo(LobbyRejection.DuplicateIdentity));
            Assert.That(lobby.TryReserve(Guid.Empty, "C", 0, out _), Is.EqualTo(LobbyRejection.InvalidRequest));
        }

        [Test]
        public void DuplicateNamesGetCaseInsensitiveSuffixesWithinTheLengthLimit()
        {
            LobbyRoster lobby = NewLobby();
            string longName = new string('x', 30);
            Assert.That(Join(lobby, "Minh").DisplayName, Is.EqualTo("Minh"));
            Assert.That(Join(lobby, " minh ").DisplayName, Is.EqualTo("minh (2)"));
            Assert.That(Join(lobby, "MINH").DisplayName, Is.EqualTo("MINH (3)"));
            Assert.That(Join(lobby, "\n\t").DisplayName, Is.EqualTo("Người chơi"));

            LobbySeat first = Join(lobby, longName);
            LobbySeat second = Join(lobby, longName);
            Assert.That(first.DisplayName.Length, Is.EqualTo(LobbyRoster.MaxDisplayNameLength));
            Assert.That(second.DisplayName, Is.EqualTo(new string('x', 16) + " (2)"));
        }

        [Test]
        public void StartNeedsTheHostTwoPlayersAndEveryActivePlayerReady()
        {
            LobbyRoster lobby = NewLobby();
            LobbySeat host = Join(lobby);
            Assert.That(lobby.SetReady(host.Slot, true), Is.EqualTo(LobbyRejection.None));
            Assert.That(lobby.CanStart(host.Slot, host.Slot), Is.EqualTo(LobbyRejection.NotEnoughPlayers));

            LobbySeat guest = Join(lobby);
            Assert.That(lobby.TryReserve(Guid.NewGuid(), "Joining", 0, out LobbySeat joining), Is.EqualTo(LobbyRejection.None));
            Assert.That(lobby.SetReady(joining.Slot, true), Is.EqualTo(LobbyRejection.UnknownSlot));
            Assert.That(lobby.CanStart(host.Slot, host.Slot), Is.EqualTo(LobbyRejection.ConnectionsPending));
            lobby.Release(joining.Slot);

            Assert.That(lobby.CanStart(host.Slot, host.Slot), Is.EqualTo(LobbyRejection.NotAllReady));
            lobby.SetReady(guest.Slot, true);
            Assert.That(lobby.Start(guest.Slot, host.Slot, Guid.NewGuid(), 7), Is.EqualTo(LobbyRejection.NotHost));
            Assert.That(lobby.Locked, Is.False);
            Assert.That(lobby.Start(host.Slot, host.Slot, Guid.NewGuid(), 7), Is.EqualTo(LobbyRejection.None));
        }

        [Test]
        public void StartLocksRosterRefusesLateJoinsAndReturnResetsReadyAndFreesAbsentSeats()
        {
            LobbyRoster lobby = NewLobby();
            LobbySeat host = Join(lobby);
            LobbySeat stays = Join(lobby);
            LobbySeat drops = Join(lobby);
            foreach (LobbySeat seat in lobby.Seats)
                lobby.SetReady(seat.Slot, true);

            Assert.That(lobby.Start(host.Slot, host.Slot, Guid.NewGuid(), 99), Is.EqualTo(LobbyRejection.None));
            Assert.That(lobby.Started.Roster.Slots.Select(slot => slot.Value), Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(lobby.TryReserve(Guid.NewGuid(), "Late", 0, out _), Is.EqualTo(LobbyRejection.MatchInProgress));
            Assert.That(lobby.SetReady(stays.Slot, false), Is.EqualTo(LobbyRejection.NotInLobby));

            lobby.Release(drops.Slot);
            Assert.That(lobby.TryGetSeat(drops.Slot, out LobbySeat reserved), Is.True);
            Assert.That(reserved.State, Is.EqualTo(LobbySlotState.Reserved));
            Assert.That(lobby.Occupied, Is.EqualTo(3));

            lobby.ReturnToLobby();
            Assert.That(lobby.Locked, Is.False);
            Assert.That(lobby.TryGetSeat(drops.Slot, out _), Is.False);
            Assert.That(lobby.Seats.All(seat => !seat.Ready), Is.True);
            Assert.That(Join(lobby).Slot, Is.EqualTo(drops.Slot));
        }

        [Test]
        public void ReconnectTokensAreCopiedPerSeatAndCallerChangesDoNotLeakBack()
        {
            LobbyRoster lobby = NewLobby();
            LobbySeat first = Join(lobby);
            LobbySeat second = Join(lobby);
            byte[] token = lobby.CopyReconnectToken(first.Slot);
            Assert.That(token, Has.Length.EqualTo(16));
            Assert.That(token, Is.Not.EqualTo(lobby.CopyReconnectToken(second.Slot)));

            Array.Clear(token, 0, token.Length);
            Assert.That(lobby.CopyReconnectToken(first.Slot), Is.Not.EqualTo(token));
        }

        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        public void SpawnAssignmentUsesARotationOfTheBalancedSetAndIsDeterministic(int players)
        {
            PlayerSlotId[] slots = Enumerable.Range(1, players).Select(slot => new PlayerSlotId(slot)).ToArray();
            int[] pattern = SpawnLayout.Pattern(players).ToArray();
            var rotations = new HashSet<string>();
            for (uint seed = 0; seed < 64; seed++)
            {
                IReadOnlyDictionary<PlayerSlotId, int> spawns = SpawnLayout.Assign(slots, 6, seed);
                int[] used = spawns.Values.OrderBy(point => point).ToArray();
                Assert.That(used.Distinct().Count(), Is.EqualTo(players));
                Assert.That(Enumerable.Range(0, 6).Any(rotation =>
                    pattern.Select(point => (point + rotation) % 6).OrderBy(point => point).SequenceEqual(used)), Is.True);
                Assert.That(SpawnLayout.Assign(slots, 6, seed), Is.EqualTo(spawns));
                rotations.Add(string.Join(",", slots.Select(slot => spawns[slot])));
            }

            Assert.That(rotations.Count, Is.GreaterThan(1), "Seed must vary the slot-to-spawn mapping.");
        }

        [Test]
        public void TwoPlayersFaceEachOtherAcrossTheRing()
        {
            int[] used = SpawnLayout.Assign(new[] { new PlayerSlotId(1), new PlayerSlotId(4) }, 6, 1234).Values.ToArray();
            Assert.That(Math.Abs(used[0] - used[1]), Is.EqualTo(3));
        }
    }
}
