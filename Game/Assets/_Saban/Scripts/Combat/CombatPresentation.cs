using System.Collections.Generic;
using Saban.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Saban.Combat
{
    public interface ICombatBoard
    {
        CombatMap Map { get; }
        CombatRules Rules { get; }
        IEnumerable<CombatSquad> Squads { get; }
        IReadOnlyList<ObjectiveState> Objectives { get; }
        IReadOnlyList<BaseState> Bases { get; }
        IReadOnlyList<Shell> Shells { get; }
        IReadOnlyList<CombatEvent> Events { get; }
        double Time { get; }
        MapStatus MapStatus { get; }
        CombatSquad Squad(UnitId id);
    }

    public interface ICombatPresentation
    {
        ICombatBoard Board { get; }
        PlayerSlotId Controlled { get; }
        bool RevealAll { get; }
        bool KeyboardEnabled { get; }
        InputActionAsset Controls { get; }
        IReadOnlyList<CombatSquad> Selected { get; }
        bool Sees(CombatSquad squad);
    }

    /// <summary>Client display populated solely by the frames received for this slot.</summary>
    public sealed class CombatReplica : ICombatBoard
    {
        private readonly Dictionary<UnitId, CombatSquad> squads = new Dictionary<UnitId, CombatSquad>();
        private readonly HashSet<UnitId> incoming = new HashSet<UnitId>();
        private readonly List<UnitId> stale = new List<UnitId>();
        private readonly ObjectiveState[] objectives;
        private readonly BaseState[] bases;

        public CombatMap Map { get; }
        public CombatRules Rules => CombatRules.Mvp;
        public IEnumerable<CombatSquad> Squads => squads.Values;
        public IReadOnlyList<ObjectiveState> Objectives => objectives;
        public IReadOnlyList<BaseState> Bases => bases;
        public IReadOnlyList<Shell> Shells => System.Array.Empty<Shell>();
        public IReadOnlyList<CombatEvent> Events => System.Array.Empty<CombatEvent>();
        public double Time { get; private set; }
        public MapStatus MapStatus { get; private set; }

        public void SetMapStatus(MapStatus status)
        {
            MapStatus = status;
            if (status.BridgeOpen)
                Map.OpenRoad();
        }

        public CombatReplica(CombatMap map, IReadOnlyDictionary<PlayerSlotId, int> spawnPoints)
        {
            Map = map;
            objectives = new ObjectiveState[map.Objectives.Count];
            for (int i = 0; i < objectives.Length; i++)
                objectives[i] = new ObjectiveState(i + 1, map.Objectives[i]);
            bases = new BaseState[spawnPoints.Count];
            int index = 0;
            foreach (var spawn in spawnPoints)
                bases[index++] = new BaseState(spawn.Key, map.Bases[spawn.Value]);
            System.Array.Sort(bases, (a, b) => a.Slot.Value.CompareTo(b.Slot.Value));
        }

        public CombatSquad Squad(UnitId id) => squads.TryGetValue(id, out var squad) ? squad : null;

        public void BeginFrame(double battleTime)
        {
            Time = battleTime;
            incoming.Clear();
        }

        public void SetSquad(UnitId id, PlayerSlotId owner, UnitKind kind, Vector2 position, Vector2 facing,
            int health, float suppression, SquadStatus status, bool moving, SquadOrder order)
        {
            if (!squads.TryGetValue(id, out var squad) || !squad.Owner.Equals(owner))
            {
                squad = new CombatSquad(id, owner, kind, Rules[kind], position);
                squads[id] = squad;
            }

            squad.Position = position;
            squad.Facing = facing;
            squad.Health = health;
            squad.Suppression = suppression;
            squad.Status = status;
            squad.Moving = moving;
            squad.Order = order;
            incoming.Add(id);
        }

        public void SetObjective(int index, int owner, int capturing, float progress, bool contested)
        {
            ObjectiveState state = objectives[index];
            state.Owner = SlotOrNone(owner);
            state.Capturing = SlotOrNone(capturing);
            state.Progress = progress;
            state.Contested = contested;
        }

        public void SetBase(int index, bool protectedFromRaids)
        {
            bases[index].Protected = protectedFromRaids;
        }

        private static PlayerSlotId? SlotOrNone(int slot) => slot == 0 ? null : new PlayerSlotId(slot);

        public void EndFrame()
        {
            stale.Clear();
            foreach (UnitId id in squads.Keys)
                if (!incoming.Contains(id))
                    stale.Add(id);
            foreach (UnitId id in stale)
                squads.Remove(id);
        }
    }
}
