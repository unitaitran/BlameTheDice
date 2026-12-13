using UnityEngine;

namespace Saban.Visuals
{
    /// <summary>Plastic toy-soldier colour of each player slot (1–6); UI pairs each with a symbol as well.</summary>
    public static class Factions
    {
        private static readonly Color32[] Colors =
        {
            new Color32(196, 52, 44, 255),   // Đỏ
            new Color32(38, 96, 176, 255),   // Lam
            new Color32(214, 160, 26, 255),  // Vàng
            new Color32(52, 128, 66, 255),   // Lục
            new Color32(122, 70, 156, 255),  // Tím
            new Color32(104, 112, 118, 255)  // Xám
        };

        public static readonly Color32 Neutral = new Color32(226, 220, 204, 255);

        public static bool IsValid(int slot) => slot >= 1 && slot <= Colors.Length;
        public static Color32 Tint(int slot) => IsValid(slot) ? Colors[slot - 1] : Neutral;
    }
}
