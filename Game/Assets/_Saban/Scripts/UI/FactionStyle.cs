using UnityEngine;

namespace Saban.UI
{
    /// <summary>
    /// Colour + symbol per player slot (1–6). Each faction differs by both, so the roster never relies on colour alone.
    /// Colours follow cheap plastic toy soldiers: red, blue, yellow, green, purple and stone grey.
    /// </summary>
    internal static class FactionStyle
    {
        // Colours come from Saban.Visuals.Factions so the 3D table and the UI always agree.

        private static readonly string[] Names = { "Phe Đỏ", "Phe Lam", "Phe Vàng", "Phe Lục", "Phe Tím", "Phe Xám" };
        private static readonly string[] SymbolNames = { "sao", "tròn", "tam giác", "vuông", "thoi", "lục giác" };
        private static readonly Sprite[] Symbols = new Sprite[6];

        public static bool IsValid(int slot) => slot >= 1 && slot <= 6;
        public static Color Tint(int slot) => IsValid(slot) ? (Color)Saban.Visuals.Factions.Tint(slot) : UiKit.Disabled;
        public static string Name(int slot) => IsValid(slot) ? Names[slot - 1] : "—";
        public static string SymbolName(int slot) => IsValid(slot) ? SymbolNames[slot - 1] : "—";

        public static Sprite Symbol(int slot)
        {
            if (!IsValid(slot)) return UiKit.Circle;
            return Symbols[slot - 1] ??= slot switch
            {
                1 => UiKit.MakeShape(96, (x, y) => Polygon(x, y, Star(5, 0.86f, 0.36f))),
                2 => UiKit.MakeShape(96, (x, y) => Mathf.Sqrt(x * x + y * y) - 0.72f),
                3 => UiKit.MakeShape(96, (x, y) => Polygon(x, y, Regular(3, 0.9f, 0.08f))),
                4 => UiKit.MakeShape(96, (x, y) => Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) - 0.62f),
                5 => UiKit.MakeShape(96, (x, y) => Mathf.Abs(x) * 0.8f + Mathf.Abs(y) * 0.62f - 0.62f),
                _ => UiKit.MakeShape(96, (x, y) => Polygon(x, y, Regular(6, 0.8f, 0)))
            };
        }

        private static Vector2[] Regular(int sides, float radius, float drop)
        {
            var points = new Vector2[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = Mathf.PI / 2 + i * Mathf.PI * 2 / sides;
                points[i] = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius - drop);
            }
            return points;
        }

        private static Vector2[] Star(int tips, float outer, float inner)
        {
            var points = new Vector2[tips * 2];
            for (int i = 0; i < points.Length; i++)
            {
                float angle = Mathf.PI / 2 + i * Mathf.PI / tips;
                float radius = i % 2 == 0 ? outer : inner;
                points[i] = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius - 0.04f);
            }
            return points;
        }

        /// <summary>Negative inside a simple polygon (even–odd rule); magnitude is not a true distance.</summary>
        private static float Polygon(float x, float y, Vector2[] points)
        {
            bool inside = false;
            for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
            {
                Vector2 a = points[i], b = points[j];
                if ((a.y > y) != (b.y > y) && x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
            }
            return inside ? -1 : 1;
        }
    }
}
