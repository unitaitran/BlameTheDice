using System;
using System.Collections.Generic;
using UnityEngine;

namespace Saban.Combat
{
    /// <summary>Fictional toy diorama inspired by the Điện Biên basin. Coordinates are metres in the game.</summary>
    public static class DienBienLayout
    {
        public const float WestBank = 26.7f, EastBank = 29.3f;
        public static MapRect RepairRoad { get; } = new MapRect(WestBank, 8.8f, EastBank, 11.2f);
        public static Vector2 WestRepair { get; } = new Vector2(25.0f, 10.0f);
        public static Vector2 EastRepair { get; } = new Vector2(31.0f, 10.0f);

        public static IReadOnlyList<MapRect> Corridors { get; } = Array.AsReadOnly(new[]
        {
            new MapRect(13, 13, 23, 17),
            new MapRect(32, 19, 43, 23),
            new MapRect(23, 15, 33, 21),
            new MapRect(20, 22.6f, 33, 24.3f),
            new MapRect(30, 11, 41, 15),
            new MapRect(12, 18.8f, 24, 21.6f)
        });

        /// <summary>Decorative path connecting a camp to the central lane on real walkable ground.</summary>
        public static IReadOnlyList<Vector2> BaseApproach(CombatMap map, int baseIndex)
        {
            Vector2 home = map.Bases[baseIndex];
            var best = new List<Vector2>();
            var path = new List<Vector2>();
            float shortest = float.PositiveInfinity;
            // Stay on the camp's own river bank. Each camp joins the same broad road.
            float lo = home.x < WestBank ? 7.5f : EastBank + 1;
            float hi = home.x < WestBank ? WestBank - 1 : 48.5f;
            for (int offset = -3; offset <= 3; offset++)
            {
                var junction = new Vector2(Mathf.Clamp(home.x + offset * 1.5f, lo, hi), 18);
                if (!map.TryFindPath(home, junction, path)) continue;
                float length = 0;
                Vector2 previous = home;
                foreach (Vector2 point in path) { length += Vector2.Distance(previous, point); previous = point; }
                if (length >= shortest) continue;
                shortest = length;
                best.Clear();
                best.AddRange(path);
            }
            var trail = new List<Vector2> { home };
            foreach (Vector2 point in best)
                if ((trail[trail.Count - 1] - point).sqrMagnitude > .0009f) trail.Add(point);
            return trail;
        }

        public static CombatMap Create(float squadRadius) => new CombatMap(
            new Vector2(56, 36),
            new[]
            {
                // River crossings at y=10 (repairable), y=18 and y=27.
                new MapRect(WestBank, 0, EastBank, 8.8f),
                new MapRect(WestBank, 11.2f, EastBank, 16.1f),
                new MapRect(WestBank, 19.9f, EastBank, 25.4f),
                new MapRect(WestBank, 28.6f, EastBank, 36),
                new MapRect(3, 14, 6.8f, 22),
                new MapRect(49.2f, 14, 53, 22),
                new MapRect(13, 26, 16.8f, 29),
                new MapRect(39.2f, 7, 43, 10),
                new MapRect(14, 8, 17, 11),
                new MapRect(39, 25, 42, 28)
            },
            new[]
            {
                new CoverArea(new MapRect(14, 14.3f, 21, 15.5f), CoverKind.Trench),
                new CoverArea(new MapRect(35, 20.5f, 42, 21.7f), CoverKind.Trench),
                new CoverArea(new MapRect(20.3f, 22, 25, 23.3f), CoverKind.Trench),
                new CoverArea(new MapRect(30, 12.7f, 35, 14), CoverKind.Trench),
                new CoverArea(new MapRect(24, 17, 26.4f, 19), CoverKind.Bunker),
                new CoverArea(new MapRect(29.6f, 17, 32, 19), CoverKind.Bunker)
            },
            new[] { new Vector2(17, 18), new Vector2(28, 18), new Vector2(39, 18) },
            new[]
            {
                new Vector2(8, 7), new Vector2(22, 4.5f), new Vector2(47, 7),
                new Vector2(48, 29), new Vector2(34, 31.5f), new Vector2(9, 29)
            },
            squadRadius, RepairRoad);
    }
}
