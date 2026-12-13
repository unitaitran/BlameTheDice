using System.Collections.Generic;
using UnityEngine;

namespace Saban.Combat
{
    /// <summary>One deterministic command plan shared by group preview and the intent sender. Host still validates every intent.</summary>
    public sealed class TacticalMovePlan
    {
        public Vector2[] Targets { get; }
        public List<Vector2>[] Paths { get; }
        public int Blocked { get; private set; }
        public bool Hazard { get; private set; }

        private TacticalMovePlan(int count)
        {
            Targets = new Vector2[count];
            Paths = new List<Vector2>[count];
        }

        public static TacticalMovePlan Build(CombatMap map, IReadOnlyList<CombatSquad> squads, Vector2 cursor,
            bool spread, MapRect? hazard)
        {
            var plan = new TacticalMovePlan(squads.Count);
            float spacing = CombatRules.Mvp.SquadRadius * 2;
            for (int i = 0; i < squads.Count; i++)
            {
                var path = plan.Paths[i] = new List<Vector2>();
                Vector2 preferred = cursor + (spread ? LocalCombatSession.Spread(i, squads.Count) : Vector2.zero);
                bool TryTarget(Vector2 candidate)
                {
                    if (!map.IsWalkable(candidate)) return false;
                    if (spread)
                        for (int previous = 0; previous < i; previous++)
                            if (plan.Paths[previous].Count > 0 && Vector2.Distance(candidate, plan.Targets[previous]) < spacing)
                                return false;
                    if (!map.TryFindPath(squads[i].Position, candidate, path)) return false;
                    plan.Targets[i] = candidate;
                    return true;
                }

                bool found = TryTarget(preferred);
                // A narrow bridge cannot contain the radial formation. Search nearby free ground without promising
                // a complete group move when no endpoint is reachable; failed squads are explicitly left unsent.
                if (!found && spread)
                    for (int ring = 0; ring <= 6 && !found; ring++)
                        for (int sample = 0; sample < (ring == 0 ? 1 : ring * 12) && !found; sample++)
                        {
                            float angle = ring == 0 ? 0 : sample * Mathf.PI * 2 / (ring * 12f);
                            Vector2 offset = ring == 0 ? Vector2.zero : new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (ring * .7f);
                            found = TryTarget(cursor + offset);
                        }
                if (!found)
                {
                    path.Clear();
                    plan.Targets[i] = preferred;
                    plan.Blocked++;
                    continue;
                }
                if (hazard.HasValue)
                {
                    Vector2 from = squads[i].Position;
                    foreach (Vector2 to in path)
                    {
                        plan.Hazard |= hazard.Value.Contains(from) || hazard.Value.Contains(to) || hazard.Value.Intersects(from, to);
                        from = to;
                    }
                }
            }
            return plan;
        }
    }
}
