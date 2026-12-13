namespace Saban.Core
{
    /// <summary>Local UI input focus only; does not pause simulation, clock or incoming snapshots.</summary>
    public static class PlayerInputGate
    {
        public static bool Blocked { get; set; }
        public static float UiSize { get; set; } = 1;
        public static bool ReduceMotion { get; set; } = true;
        public static bool ReduceFlashes { get; set; } = true;
    }
}
