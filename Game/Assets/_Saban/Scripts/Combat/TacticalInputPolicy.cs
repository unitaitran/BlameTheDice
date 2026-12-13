using Saban.Core;

namespace Saban.Combat
{
    /// <summary>One gate for tactical keyboard/camera input; CTF has its own independent action map.</summary>
    public static class TacticalInputPolicy
    {
        public static bool Allows(MatchPhase phase, double remaining, bool editingText) =>
            !editingText && remaining > 0 && (phase == MatchPhase.Planning || phase == MatchPhase.Battle);
    }
}
