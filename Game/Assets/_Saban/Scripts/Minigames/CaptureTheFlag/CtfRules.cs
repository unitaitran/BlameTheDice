using Saban.Core;

namespace Saban.Ctf
{
    public sealed class CtfRules
    {
        public static CtfRules Mvp { get; } = new CtfRules();

        /// <summary>Round length; the MVP phase length unless a diagnostic run asks for a shorter one.</summary>
        public CtfRules(double duration = 0) =>
            Duration = duration > 0 ? duration : MatchRules.Mvp.PhaseSeconds(MatchPhase.CaptureTheFlag).Value;

        public double Duration { get; }
        public float FreeSpeed { get; } = 4.5f;
        public float CarrierSpeed { get; } = 3.8f;
        public float PickupRange { get; } = 1.15f;
        public float TagRange { get; } = 1.25f;
        public float TagArcDegrees { get; } = 90;
        public double TagCooldown { get; } = 1.2;
        public double StunSeconds { get; } = .8;
        public double RegrabDelay { get; } = 1;
        public double RespawnDelay { get; } = 2;
        public double DropTimeout { get; } = 10;
    }
}
