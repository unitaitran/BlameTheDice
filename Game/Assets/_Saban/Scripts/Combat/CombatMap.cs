using System;
using System.Collections.Generic;
using UnityEngine;

namespace Saban.Combat
{
    /// <summary>Axis-aligned rectangle on the ground plane (x, y = world x, z).</summary>
    public readonly struct MapRect
    {
        public Vector2 Min { get; }
        public Vector2 Max { get; }
        public Vector2 Center => (Min + Max) / 2;
        public Vector2 Size => Max - Min;

        public MapRect(float x0, float y0, float x1, float y1)
        {
            Min = new Vector2(Mathf.Min(x0, x1), Mathf.Min(y0, y1));
            Max = new Vector2(Mathf.Max(x0, x1), Mathf.Max(y0, y1));
        }

        public bool Contains(Vector2 point, float pad = 0) =>
            point.x >= Min.x - pad && point.x <= Max.x + pad && point.y >= Min.y - pad && point.y <= Max.y + pad;

        /// <summary>True if the segment a→b passes through the rectangle (Liang–Barsky clipping).</summary>
        public bool Intersects(Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            float t0 = 0, t1 = 1;
            return Clip(-d.x, a.x - Min.x, ref t0, ref t1) && Clip(d.x, Max.x - a.x, ref t0, ref t1) &&
                Clip(-d.y, a.y - Min.y, ref t0, ref t1) && Clip(d.y, Max.y - a.y, ref t0, ref t1) && t0 < t1;
        }

        private static bool Clip(float p, float q, ref float t0, ref float t1)
        {
            if (Mathf.Approximately(p, 0))
                return q >= 0;
            float r = q / p;
            if (p < 0)
            {
                if (r > t1) return false;
                if (r > t0) t0 = r;
            }
            else
            {
                if (r < t0) return false;
                if (r < t1) t1 = r;
            }
            return true;
        }
    }

    public readonly struct CoverArea
    {
        public MapRect Area { get; }
        public CoverKind Kind { get; }

        public CoverArea(MapRect area, CoverKind kind)
        {
            Area = area;
            Kind = kind;
        }
    }

    /// <summary>
    /// The battlefield as data: bounds, solid obstacles that block both movement and sight, cover areas, three
    /// objectives and six base flags. Movement uses a deterministic grid with obstacles grown by the squad radius,
    /// so a path never cuts through a wall, and the same answer comes out on every machine (D028).
    /// </summary>
    public sealed class CombatMap
    {
        public const float Cell = 0.5f;
        private readonly MapRect[] obstacles;
        private readonly CoverArea[] covers;
        private readonly Vector2[] objectives, bases;
        private readonly bool[] blocked;
        private readonly int columns, rows;
        private readonly float clearance;
        private readonly MapRect? repairRoad;
        public bool IsDienBien => repairRoad.HasValue;
        public bool RoadOpen { get; private set; }

        public Vector2 Size { get; }
        public IReadOnlyList<MapRect> Obstacles => obstacles;
        public IReadOnlyList<CoverArea> Covers => covers;
        /// <summary>Objective positions, objective N at index N - 1.</summary>
        public IReadOnlyList<Vector2> Objectives => objectives;
        /// <summary>Base flag positions, slot N at index N - 1.</summary>
        public IReadOnlyList<Vector2> Bases => bases;

        public CombatMap(Vector2 size, IEnumerable<MapRect> obstacles, IEnumerable<CoverArea> covers,
            IEnumerable<Vector2> objectives, IEnumerable<Vector2> bases, float clearance, MapRect? repairRoad = null)
        {
            Size = size;
            this.clearance = clearance;
            this.repairRoad = repairRoad;
            this.obstacles = new List<MapRect>(obstacles).ToArray();
            this.covers = new List<CoverArea>(covers).ToArray();
            this.objectives = new List<Vector2>(objectives).ToArray();
            this.bases = new List<Vector2>(bases).ToArray();
            if (this.objectives.Length != 3 || this.bases.Length != 6)
                throw new ArgumentException("A battlefield has three objectives and six bases.");

            columns = Mathf.CeilToInt(size.x / Cell);
            rows = Mathf.CeilToInt(size.y / Cell);
            blocked = new bool[columns * rows];
            RebuildWalkability();

            foreach (Vector2 point in this.objectives)
                if (!IsWalkable(point)) throw new ArgumentException($"Objective at {point} is inside an obstacle.");
            foreach (Vector2 point in this.bases)
                if (!IsWalkable(point)) throw new ArgumentException($"Base at {point} is inside an obstacle.");
        }

        internal bool OpenRoad()
        {
            if (RoadOpen || !repairRoad.HasValue)
                return false;
            RoadOpen = true;
            RebuildWalkability();
            return true;
        }

        private void RebuildWalkability()
        {
            for (int row = 0; row < rows; row++)
                for (int column = 0; column < columns; column++)
                {
                    blocked[row * columns + column] = !HasClearance(CellCentre(column, row));
                }
        }

        public bool IsRiver(MapRect obstacle) => IsDienBien &&
            Mathf.Approximately(obstacle.Min.x, DienBienLayout.WestBank) &&
            Mathf.Approximately(obstacle.Max.x, DienBienLayout.EastBank);

        private bool HasClearance(Vector2 point)
        {
            if (!float.IsFinite(point.x) || !float.IsFinite(point.y) ||
                point.x < clearance || point.y < clearance ||
                point.x > Size.x - clearance || point.y > Size.y - clearance)
                return false;
            foreach (MapRect obstacle in obstacles)
                if (obstacle.Contains(point, clearance))
                    return false;
            return RoadOpen || !repairRoad.HasValue || !repairRoad.Value.Contains(point, clearance);
        }

        public bool IsWalkable(Vector2 point)
        {
            // Grid centres are only an A* cache; endpoints and placement retain their real clearance.
            if (!HasClearance(point))
                return false;
            int column = Mathf.FloorToInt(point.x / Cell), row = Mathf.FloorToInt(point.y / Cell);
            return column >= 0 && row >= 0 && column < columns && row < rows && !blocked[row * columns + column];
        }

        /// <summary>Sight and direct fire need a clear line; only solid obstacles block it, trenches do not.</summary>
        public bool HasLineOfSight(Vector2 a, Vector2 b)
        {
            foreach (MapRect obstacle in obstacles)
                if (!IsRiver(obstacle) && obstacle.Intersects(a, b))
                    return false;
            return true;
        }

        public CoverKind CoverAt(Vector2 point)
        {
            CoverKind best = CoverKind.None;
            foreach (CoverArea cover in covers)
                if (cover.Area.Contains(point) && cover.Kind > best)
                    best = cover.Kind;
            return best;
        }

        /// <summary>True if a squad can walk straight from a to b without entering a blocked cell.</summary>
        public bool CanWalkStraight(Vector2 a, Vector2 b)
        {
            float length = Vector2.Distance(a, b);
            int samples = Mathf.Max(1, Mathf.CeilToInt(length / (Cell * 0.25f)));
            for (int i = 0; i <= samples; i++)
                if (!IsWalkable(Vector2.Lerp(a, b, i / (float)samples)))
                    return false;
            return true;
        }

        /// <summary>
        /// A* over the 8-neighbour grid (no corner cutting), then straightened where a direct walk is clear.
        /// Fills <paramref name="path"/> with waypoints after <paramref name="from"/>, ending exactly at
        /// <paramref name="to"/>. False if either end is blocked or no route exists.
        /// </summary>
        public bool TryFindPath(Vector2 from, Vector2 to, List<Vector2> path)
        {
            path.Clear();
            if (!IsWalkable(from) || !IsWalkable(to))
                return false;
            if (CanWalkStraight(from, to))
            {
                path.Add(to);
                return true;
            }

            int start = Index(from), goal = Index(to);
            var cost = new Dictionary<int, float> { [start] = 0 };
            var parent = new Dictionary<int, int>();
            var open = new SortedSet<(float f, int order, int cell)>();
            int order = 0;
            open.Add((Heuristic(start, goal), order++, start));
            var closed = new HashSet<int>();
            bool found = false;
            while (open.Count > 0)
            {
                var current = open.Min;
                open.Remove(current);
                if (!closed.Add(current.cell))
                    continue;
                if (current.cell == goal)
                {
                    found = true;
                    break;
                }

                int cx = current.cell % columns, cy = current.cell / columns;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = cx + dx, ny = cy + dy;
                        if (nx < 0 || ny < 0 || nx >= columns || ny >= rows || blocked[ny * columns + nx]) continue;
                        if (dx != 0 && dy != 0 && (blocked[cy * columns + nx] || blocked[ny * columns + cx])) continue;
                        int next = ny * columns + nx;
                        float step = dx != 0 && dy != 0 ? 1.41421356f : 1;
                        float g = cost[current.cell] + step;
                        if (cost.TryGetValue(next, out float known) && known <= g) continue;
                        cost[next] = g;
                        parent[next] = current.cell;
                        open.Add((g + Heuristic(next, goal), order++, next));
                    }
            }
            if (!found)
                return false;

            var cells = new List<Vector2>();
            for (int cell = goal; cell != start; cell = parent[cell])
                cells.Add(CellCentre(cell % columns, cell / columns));
            cells.Reverse();
            cells[cells.Count - 1] = to;

            // String-pull: from each anchor jump to the farthest waypoint reachable in a straight line.
            Vector2 anchor = from;
            int index = 0;
            while (index < cells.Count)
            {
                int farthest = index;
                for (int probe = cells.Count - 1; probe > index; probe--)
                    if (CanWalkStraight(anchor, cells[probe]))
                    {
                        farthest = probe;
                        break;
                    }
                path.Add(cells[farthest]);
                anchor = cells[farthest];
                index = farthest + 1;
            }
            return true;
        }

        private int Index(Vector2 point) =>
            Mathf.FloorToInt(point.y / Cell) * columns + Mathf.FloorToInt(point.x / Cell);

        private Vector2 CellCentre(int column, int row) => new Vector2((column + 0.5f) * Cell, (row + 0.5f) * Cell);

        private float Heuristic(int a, int b)
        {
            int dx = Math.Abs(a % columns - b % columns), dy = Math.Abs(a / columns - b / columns);
            return Math.Max(dx, dy) + 0.41421356f * Math.Min(dx, dy);
        }

        /// <summary>
        /// The grey DevCombat field (56 × 36 m): walls and ridges that split sight lines, trenches near the
        /// objectives, one bunker on the centre objective, and six bases around the edge. Slots 1 and 2 face each
        /// other across the diagonal for two-player tests.
        /// </summary>
        public static CombatMap DevField(float clearance) => new CombatMap(
            new Vector2(56, 36),
            new[]
            {
                new MapRect(12, 9, 14.5f, 15), new MapRect(41.5f, 21, 44, 27),       // pillboxes by the side objectives
                new MapRect(22, 7, 26, 9), new MapRect(30, 27, 34, 29),              // low walls
                new MapRect(25, 11.5f, 31, 12.5f), new MapRect(25, 23.5f, 31, 24.5f), // centre walls
                new MapRect(18, 24, 20, 31), new MapRect(36, 5, 38, 12),             // ridges
                new MapRect(7, 15, 9, 21), new MapRect(47, 15, 49, 21)               // flank rocks
            },
            new[]
            {
                new CoverArea(new MapRect(13.5f, 16.2f, 18.5f, 17.2f), CoverKind.Trench),
                new CoverArea(new MapRect(37.5f, 18.8f, 42.5f, 19.8f), CoverKind.Trench),
                new CoverArea(new MapRect(24.5f, 20.5f, 27.5f, 21.5f), CoverKind.Trench),
                new CoverArea(new MapRect(28.5f, 14.5f, 31.5f, 15.5f), CoverKind.Trench),
                new CoverArea(new MapRect(27, 17, 29, 19), CoverKind.Bunker)
            },
            new[] { new Vector2(16, 18), new Vector2(28, 18), new Vector2(40, 18) },
            new[]
            {
                new Vector2(5, 5), new Vector2(51, 31), new Vector2(5, 31),
                new Vector2(51, 5), new Vector2(28, 3.5f), new Vector2(28, 32.5f)
            },
            clearance);
    }
}
