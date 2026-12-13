using System;
using System.Collections.Generic;
using System.Linq;

namespace Saban.Core
{
    public enum LobbySlotState { Pending, Active, Reserved, Rejoining, Departed }

    public enum LobbyRejection
    {
        None, Full, MatchInProgress, DuplicateIdentity, InvalidRequest, NotHost, NotInLobby,
        NotEnoughPlayers, NotAllReady, ConnectionsPending, UnknownSlot, ChangeWhileReady
    }

    public sealed class LobbySeat
    {
        public PlayerSlotId Slot { get; }
        public Guid Identity { get; }
        public string DisplayName { get; }
        public LobbySlotState State { get; internal set; }
        public bool Ready { get; internal set; }
        /// <summary>Index of the chosen general (0 .. CharacterCount - 1). Several players may pick the same one.</summary>
        public int Character { get; internal set; }
        public double PendingSince { get; internal set; }
        internal double RejoinUntil { get; set; }
        internal byte[] ReconnectToken { get; }

        internal LobbySeat(PlayerSlotId slot, Guid identity, string displayName, byte[] reconnectToken, double now)
        {
            Slot = slot;
            Identity = identity;
            DisplayName = displayName;
            ReconnectToken = reconnectToken;
            PendingSince = now;
            State = LobbySlotState.Pending;
        }
    }

    public sealed class LobbyMatchStart
    {
        public MatchId Match { get; }
        public uint Seed { get; }
        public MatchRoster Roster { get; }
        public IReadOnlyDictionary<PlayerSlotId, int> SpawnPoints { get; }

        internal LobbyMatchStart(MatchId match, uint seed, MatchRoster roster,
            IReadOnlyDictionary<PlayerSlotId, int> spawnPoints)
        {
            Match = match;
            Seed = seed;
            Roster = roster;
            SpawnPoints = spawnPoints;
        }
    }

    /// <summary>
    /// Server-side seat bookkeeping. Pending, active and reserved seats all count toward the cap, and every
    /// mutation completes synchronously so two approvals cannot both observe the last free seat.
    /// </summary>
    public sealed class LobbyRoster
    {
        public const int MaxDisplayNameLength = 20;
        public const int ReconnectTokenBytes = 16;
        public const double ReconnectWindowSeconds = 60;

        private readonly MatchRules rules;
        private readonly Func<byte[]> tokenSource;
        private readonly SortedDictionary<int, LobbySeat> seats = new SortedDictionary<int, LobbySeat>();

        public LobbyRoster(MatchRules rules, Func<byte[]> tokenSource)
        {
            this.rules = rules ?? throw new ArgumentNullException(nameof(rules));
            this.tokenSource = tokenSource ?? throw new ArgumentNullException(nameof(tokenSource));
        }

        public bool Locked => Started != null;
        public LobbyMatchStart Started { get; private set; }
        public IEnumerable<LobbySeat> Seats => seats.Values;
        public int Occupied => seats.Count;

        public LobbyRejection TryReserve(Guid identity, string requestedName, double now, out LobbySeat seat)
        {
            seat = null;
            if (identity == Guid.Empty)
                return LobbyRejection.InvalidRequest;
            if (Locked)
                return LobbyRejection.MatchInProgress;
            if (seats.Values.Any(existing => existing.Identity == identity))
                return LobbyRejection.DuplicateIdentity;
            if (seats.Count >= rules.MaxPlayers)
                return LobbyRejection.Full;

            int slot = Enumerable.Range(1, rules.MaxPlayers).First(candidate => !seats.ContainsKey(candidate));
            byte[] token = tokenSource();
            if (token == null || token.Length != ReconnectTokenBytes)
                throw new InvalidOperationException("The token source must supply 16 random bytes.");

            seat = new LobbySeat(new PlayerSlotId(slot), identity, UniqueName(requestedName), token, now)
            {
                Character = (slot - 1) % rules.CharacterCount
            };
            seats.Add(slot, seat);
            return LobbyRejection.None;
        }

        public bool Activate(PlayerSlotId slot)
        {
            if (!seats.TryGetValue(slot.Value, out LobbySeat seat) || seat.State != LobbySlotState.Pending)
                return false;

            seat.State = LobbySlotState.Active;
            return true;
        }

        /// <summary>Frees a lobby seat. After the match starts the seat stays reserved for a later rejoin.</summary>
        public void Release(PlayerSlotId slot, double now = 0)
        {
            if (!double.IsFinite(now) || !seats.TryGetValue(slot.Value, out LobbySeat seat))
                return;
            if (!Locked || seat.State == LobbySlotState.Pending)
            {
                seats.Remove(slot.Value);
                Array.Clear(seat.ReconnectToken, 0, seat.ReconnectToken.Length);
                return;
            }
            if (seat.State == LobbySlotState.Active)
            {
                seat.RejoinUntil = now + ReconnectWindowSeconds;
                seat.State = LobbySlotState.Reserved;
                seat.Ready = false;
            }
            else if (seat.State == LobbySlotState.Rejoining)
                seat.State = now < seat.RejoinUntil ? LobbySlotState.Reserved : LobbySlotState.Departed;
        }

        public bool ReserveReconnect(MatchId match, PlayerSlotId slot, byte[] token, double now)
        {
            if (!double.IsFinite(now) || Started == null || !Started.Match.Equals(match) ||
                !seats.TryGetValue(slot.Value, out LobbySeat seat) || seat.State != LobbySlotState.Reserved ||
                now >= seat.RejoinUntil || token == null || token.Length != ReconnectTokenBytes)
                return false;
            int mismatch = 0;
            for (int i = 0; i < ReconnectTokenBytes; i++) mismatch |= token[i] ^ seat.ReconnectToken[i];
            if (mismatch != 0) return false;
            seat.State = LobbySlotState.Rejoining;
            seat.PendingSince = now;
            return true;
        }

        public bool ActivateReconnect(PlayerSlotId slot, double now)
        {
            if (!double.IsFinite(now) || !seats.TryGetValue(slot.Value, out LobbySeat seat) ||
                seat.State != LobbySlotState.Rejoining || now >= seat.RejoinUntil) return false;
            seat.State = LobbySlotState.Active;
            seat.RejoinUntil = 0;
            return true;
        }

        public IReadOnlyList<PlayerSlotId> ExpireReconnect(double now, double pendingTimeout)
        {
            if (!double.IsFinite(now)) return Array.Empty<PlayerSlotId>();
            List<PlayerSlotId> timedOut = null;
            foreach (LobbySeat seat in seats.Values)
            {
                if (seat.State != LobbySlotState.Reserved && seat.State != LobbySlotState.Rejoining) continue;
                bool expired = now >= seat.RejoinUntil;
                bool stalled = seat.State == LobbySlotState.Rejoining && now - seat.PendingSince >= pendingTimeout;
                if (!expired && !stalled) continue;
                seat.State = expired ? LobbySlotState.Departed : LobbySlotState.Reserved;
                if (expired) Array.Clear(seat.ReconnectToken, 0, seat.ReconnectToken.Length);
                (timedOut ??= new List<PlayerSlotId>()).Add(seat.Slot);
            }
            return timedOut ?? (IReadOnlyList<PlayerSlotId>)Array.Empty<PlayerSlotId>();
        }

        public IReadOnlyList<PlayerSlotId> ExpirePending(double now, double timeoutSeconds)
        {
            PlayerSlotId[] stale = seats.Values
                .Where(seat => seat.State == LobbySlotState.Pending && now - seat.PendingSince >= timeoutSeconds)
                .Select(seat => seat.Slot).ToArray();
            foreach (PlayerSlotId slot in stale)
                seats.Remove(slot.Value);

            return stale;
        }

        public LobbyRejection SetReady(PlayerSlotId slot, bool ready)
        {
            if (Locked)
                return LobbyRejection.NotInLobby;
            if (!seats.TryGetValue(slot.Value, out LobbySeat seat) || seat.State != LobbySlotState.Active)
                return LobbyRejection.UnknownSlot;

            seat.Ready = ready;
            return LobbyRejection.None;
        }

        /// <summary>
        /// Picks a general for an active seat. Duplicates are allowed (D021); a ready player must cancel ready
        /// before changing, so nobody swaps after others have agreed to start.
        /// </summary>
        public LobbyRejection SetCharacter(PlayerSlotId slot, int character)
        {
            if (Locked)
                return LobbyRejection.NotInLobby;
            if (!seats.TryGetValue(slot.Value, out LobbySeat seat) || seat.State != LobbySlotState.Active)
                return LobbyRejection.UnknownSlot;
            if (character < 0 || character >= rules.CharacterCount)
                return LobbyRejection.InvalidRequest;
            if (seat.Character == character)
                return LobbyRejection.None;
            if (seat.Ready)
                return LobbyRejection.ChangeWhileReady;
            seat.Character = character;
            return LobbyRejection.None;
        }

        public LobbyRejection CanStart(PlayerSlotId requester, PlayerSlotId hostSlot)
        {
            if (!requester.Equals(hostSlot))
                return LobbyRejection.NotHost;
            if (Locked)
                return LobbyRejection.NotInLobby;
            if (seats.Values.Any(seat => seat.State != LobbySlotState.Active))
                return LobbyRejection.ConnectionsPending;
            if (seats.Count < rules.MinPlayers)
                return LobbyRejection.NotEnoughPlayers;
            if (seats.Values.Any(seat => !seat.Ready))
                return LobbyRejection.NotAllReady;

            return LobbyRejection.None;
        }

        public LobbyRejection Start(PlayerSlotId requester, PlayerSlotId hostSlot, Guid matchGuid, uint seed)
        {
            LobbyRejection check = CanStart(requester, hostSlot);
            if (check != LobbyRejection.None)
                return check;

            var roster = new MatchRoster(seats.Values.Select(seat => seat.Slot), rules);
            Started = new LobbyMatchStart(new MatchId(matchGuid), seed, roster,
                SpawnLayout.Assign(roster.Slots, rules.MaxPlayers, seed));
            return LobbyRejection.None;
        }

        /// <summary>Ends the match: seats held for absent players are freed and every ready flag resets.</summary>
        public void ReturnToLobby()
        {
            foreach (int slot in seats.Where(pair => pair.Value.State != LobbySlotState.Active)
                         .Select(pair => pair.Key).ToArray())
            {
                byte[] token = seats[slot].ReconnectToken;
                Array.Clear(token, 0, token.Length);
                seats.Remove(slot);
            }

            foreach (LobbySeat seat in seats.Values)
                seat.Ready = false;

            Started = null;
        }

        public bool TryGetSeat(PlayerSlotId slot, out LobbySeat seat) => seats.TryGetValue(slot.Value, out seat);

        /// <summary>Copies the token for delivery to its owner. Callers must never log the result.</summary>
        public byte[] CopyReconnectToken(PlayerSlotId slot) =>
            seats.TryGetValue(slot.Value, out LobbySeat seat) ? (byte[])seat.ReconnectToken.Clone() : null;

        public static string SanitizeName(string requested)
        {
            string cleaned = new string((requested ?? string.Empty)
                .Where(character => !char.IsControl(character) && !char.IsSurrogate(character)).ToArray()).Trim();
            if (cleaned.Length > MaxDisplayNameLength)
                cleaned = cleaned.Substring(0, MaxDisplayNameLength).TrimEnd();

            return cleaned.Length == 0 ? "Người chơi" : cleaned;
        }

        private string UniqueName(string requested)
        {
            string baseName = SanitizeName(requested);
            var taken = new HashSet<string>(seats.Values.Select(seat => seat.DisplayName),
                StringComparer.OrdinalIgnoreCase);
            if (!taken.Contains(baseName))
                return baseName;

            for (int suffix = 2; ; suffix++)
            {
                string tail = $" ({suffix})";
                string head = baseName.Length + tail.Length > MaxDisplayNameLength
                    ? baseName.Substring(0, MaxDisplayNameLength - tail.Length).TrimEnd()
                    : baseName;
                if (!taken.Contains(head + tail))
                    return head + tail;
            }
        }
    }

    /// <summary>Balanced spawn subsets on a ring of six positions, rotated and assigned with the match seed.</summary>
    public static class SpawnLayout
    {
        private static readonly int[][] Patterns =
        {
            null, null,
            new[] { 0, 3 },
            new[] { 0, 2, 4 },
            new[] { 0, 1, 3, 4 },
            new[] { 0, 1, 2, 3, 4 },
            new[] { 0, 1, 2, 3, 4, 5 }
        };

        public static IReadOnlyList<int> Pattern(int players) =>
            players >= 2 && players < Patterns.Length ? Array.AsReadOnly(Patterns[players])
                : throw new ArgumentOutOfRangeException(nameof(players));

        public static IReadOnlyDictionary<PlayerSlotId, int> Assign(IReadOnlyList<PlayerSlotId> slots, int positions,
            uint seed)
        {
            if (positions != Patterns.Length - 1)
                throw new ArgumentOutOfRangeException(nameof(positions));

            int[] pattern = Pattern(slots.Count).ToArray();
            seed = Next(seed);
            int rotation = (int)(seed % (uint)positions);
            int[] spawn = pattern.Select(index => (index + rotation) % positions).ToArray();
            for (int index = spawn.Length - 1; index > 0; index--)
            {
                seed = Next(seed);
                int other = (int)(((ulong)seed * (uint)(index + 1)) >> 32);
                (spawn[index], spawn[other]) = (spawn[other], spawn[index]);
            }

            var result = new Dictionary<PlayerSlotId, int>();
            for (int index = 0; index < slots.Count; index++)
                result.Add(slots[index], spawn[index]);

            return new System.Collections.ObjectModel.ReadOnlyDictionary<PlayerSlotId, int>(result);
        }

        private static uint Next(uint seed) => unchecked(seed * 1664525u + 1013904223u);
    }
}
