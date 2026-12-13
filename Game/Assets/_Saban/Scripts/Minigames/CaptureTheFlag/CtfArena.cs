using System;
using System.Collections.Generic;
using UnityEngine;

namespace Saban.Ctf
{
    public static class CtfArena
    {
        public const float HalfWidth = 9f;
        public const float HalfDepth = 7f;
        public const float PlayerRadius = 0.32f;
        public const float HomeRadius = 1.13f;
        public const int FlagCount = 3;

        public static IReadOnlyList<Rect> Obstacles { get; } = Array.AsReadOnly(new[]
        {
            new Rect(-4.70f, -.42f, 1.4f, .84f),
            new Rect(3.30f, -.42f, 1.4f, .84f),
            new Rect(-.82f, -3.66f, 1.64f, .72f),
            new Rect(-.82f, 2.94f, 1.64f, .72f)
        });

        public static Vector2 Home(int slot)
        {
            float angle = (slot - 1) * Mathf.PI / 3 - Mathf.PI / 2;
            return new Vector2(Mathf.Cos(angle) * 7.7f, Mathf.Sin(angle) * 5.65f);
        }

        public static Vector2 Spawn(int flag) => new Vector2((flag - 2) * 2.45f, 0f);

        public static bool IsWalkable(Vector2 point, float radius)
        {
            if (!float.IsFinite(point.x) || !float.IsFinite(point.y) ||
                Mathf.Abs(point.x) > HalfWidth - radius || Mathf.Abs(point.y) > HalfDepth - radius)
                return false;
            foreach (Rect obstacle in Obstacles)
            {
                if (Inside(obstacle, point, radius))
                    return false;
            }
            return true;
        }

        public static Vector2 Move(Vector2 from, Vector2 delta)
        {
            // CtfRound bounds each displacement to a small fraction of the narrowest wall.
            Vector2 aligned = from + new Vector2(delta.x, 0);
            if (IsWalkable(aligned, PlayerRadius))
                from = aligned;
            aligned = from + new Vector2(0, delta.y);
            return IsWalkable(aligned, PlayerRadius) ? aligned : from;
        }

        public static Vector2 ValidDrop(Vector2 point, int flag)
        {
            if (!float.IsFinite(point.x) || !float.IsFinite(point.y))
                return Spawn(flag);

            var bounded = new Vector2(Mathf.Clamp(point.x, -HalfWidth, HalfWidth),
                Mathf.Clamp(point.y, -HalfDepth, HalfDepth));
            if (IsWalkable(bounded, 0))
                return bounded;

            // Our obstacles are separated, so the closest legal point is on one of
            // the four sides of a blocking rectangle. Check all sides with stable ties.
            Vector2 best = Spawn(flag);
            float distance = float.PositiveInfinity;
            void Consider(Vector2 candidate)
            {
                float candidateDistance = (candidate - bounded).sqrMagnitude;
                if (candidateDistance >= distance || !IsWalkable(candidate, 0))
                    return;
                best = candidate;
                distance = candidateDistance;
            }

            foreach (Rect obstacle in Obstacles)
            {
                if (!Inside(obstacle, bounded, 0))
                    continue;
                Consider(new Vector2(obstacle.xMin, bounded.y));
                Consider(new Vector2(obstacle.xMax, bounded.y));
                Consider(new Vector2(bounded.x, obstacle.yMin));
                Consider(new Vector2(bounded.x, obstacle.yMax));
            }
            return best;
        }

        private static bool Inside(Rect rectangle, Vector2 point, float padding) =>
            point.x > rectangle.xMin - padding && point.x < rectangle.xMax + padding &&
            point.y > rectangle.yMin - padding && point.y < rectangle.yMax + padding;

        public static bool ClearBetween(Vector2 from, Vector2 to)
        {
            // Slab intersection on the same rectangles used by movement.
            Vector2 delta = to - from;
            foreach (Rect obstacle in Obstacles)
            {
                float enter = 0f, exit = 1f;
                if (IntersectAxis(from.x, delta.x, obstacle.xMin, obstacle.xMax, ref enter, ref exit) &&
                    IntersectAxis(from.y, delta.y, obstacle.yMin, obstacle.yMax, ref enter, ref exit))
                    return false;
            }
            return true;
        }

        private static bool IntersectAxis(float from, float delta, float min, float max, ref float enter, ref float exit)
        {
            if (Mathf.Abs(delta) < 1e-6f)
                return from > min && from < max;
            float a = (min - from) / delta;
            float b = (max - from) / delta;
            enter = Mathf.Max(enter, Mathf.Min(a, b));
            exit = Mathf.Min(exit, Mathf.Max(a, b));
            return enter < exit;
        }
    }
}
