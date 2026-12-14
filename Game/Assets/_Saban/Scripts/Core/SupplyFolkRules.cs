using System;

namespace Saban.Core
{
    public enum SupplyFolkKind { JumpRope, TugOfWar, MandarinSquares, BlindmansBuff, ThrowCon }
    public enum SupplyFolkResult { Ignored, Continue, Finished }

    /// <summary>Host-side deterministic arcade adaptations. Elapsed time is measured from the synchronized seat start.</summary>
    public static class SupplyFolkRules
    {
        public const int MaxScore = 100000;
        public const double RevealTime = 1.45;
        public const double JumpBeatLength = .86;
        public const int JumpBeatCount = 4;
        public const int TugPullCount = 8;
        public const double TugInterval = .23;
        public const double ThrowAimTime = 1.80;
        public const double ThrowPowerTime = 2.25;
        private const int JumpBeatScore = 25000;
        private const int TugStateBase = 1024;

        public static SupplyFolkKind ForRound(int round) => (SupplyFolkKind)((Math.Max(1, round) - 1) % 5);

        public static string DisplayName(SupplyFolkKind kind)=>kind switch{
            SupplyFolkKind.JumpRope=>"Nhảy dây",
            SupplyFolkKind.TugOfWar=>"Kéo co",
            SupplyFolkKind.MandarinSquares=>"Ô ăn quan",
            SupplyFolkKind.BlindmansBuff=>"Bịt mắt bắt dê",
            SupplyFolkKind.ThrowCon=>"Ném còn",
            _=>"Trò chơi dân gian"
        };
        public static double Duration(SupplyFolkKind kind) => kind switch
        {
            SupplyFolkKind.JumpRope => JumpBeatLength * JumpBeatCount,
            SupplyFolkKind.TugOfWar => 3.7,
            SupplyFolkKind.MandarinSquares => 5.5,
            SupplyFolkKind.BlindmansBuff => 3.6,
            SupplyFolkKind.ThrowCon => ThrowAimTime + ThrowPowerTime,
            _ => 0
        };

        private static int Key(float seed) => Math.Max(0, Math.Min(65535, (int)Math.Round(seed * 65535)));
        private static double Clamp(double value, double min, double max) => Math.Min(max, Math.Max(min, value));

        public static double JumpBeatCenter(float seed, int beat) => JumpBeatLength * (beat + .45 + .08 * ((Key(seed) + beat * 13) % 3));

        // Tangential hit quality: a perfect jump is worth 25%; pressing twice in one beat never scores twice.
        private static int JumpPoints(double error) => (int)Math.Round(JumpBeatScore * Math.Max(0, 1 - error / .27));

        public static int TugNext(int step) => (step & 1) + 1;

        // Five pits, first three playable. Start with a small unique layout and sow to the right.
        public static int Pit(float seed, int index) =>
            (uint)index < 5u ? 1 + ((Key(seed) >> (index * 3)) & 7) % 4 : 0;

        public static int PitYield(float seed, int choice)
        {
            if (choice < 1 || choice > 3) return 0;
            int i = choice - 1;
            var pits = new int[5];
            for (int p = 0; p < pits.Length; p++) pits[p] = Pit(seed, p);
            int stones = pits[i];
            pits[i] = 0;
            for (int s = 0; s < stones; s++)
            {
                i = (i + 1) % pits.Length;
                pits[i]++;
            }
            int next = (i + 1) % 5;
            // Arcade version uses one lap of sowing with a capture behind an empty square.
            return pits[next] == 0 ? 3 + pits[(next + 1) % 5] : pits[i];
        }

        // Presented in a three-gate row before the blindfold falls.
        public static int GoatGate(float seed) => (Key(seed) / 7 % 3) + 1;

        // A moving aim bar followed by a separate power gauge; both are sampled only by the host.
        public static double ThrowAim(double elapsed) => Clamp(elapsed / ThrowAimTime, 0, 1);
        public static double ThrowAimTarget(float seed) => .30 + ((Key(seed) / 11) % 31) / 100.0;
        public static double ThrowPower(double elapsed) => Clamp((elapsed - ThrowAimTime) / ThrowPowerTime, 0, 1);
        public static double ThrowPowerTarget(float seed) => .55 + ((Key(seed) / 17) % 20) / 100.0;
        private static int AimPoints(double value, double target) =>
            (int)Math.Round(50000 * Math.Max(0, 1 - Math.Abs(value - target) * 2.7));

        public static SupplyFolkResult Step(SupplyFolkKind kind, float seed, double elapsed, int arg, ref int step, ref int points)
        {
            if (double.IsNaN(elapsed) || elapsed < 0 || elapsed >= Duration(kind)) return SupplyFolkResult.Ignored;
            switch (kind)
            {
                case SupplyFolkKind.JumpRope:
                    if (arg != 0) return SupplyFolkResult.Ignored;
                    int beat = (int)(elapsed / JumpBeatLength);
                    if ((step & (1 << beat)) != 0) return SupplyFolkResult.Ignored;
                    int jump = JumpPoints(Math.Abs(elapsed - JumpBeatCenter(seed, beat)));
                    step |= 1 << beat;
                    points += jump;
                    return beat == JumpBeatCount - 1 ? SupplyFolkResult.Finished : SupplyFolkResult.Continue;

                case SupplyFolkKind.TugOfWar:
                    if (arg != TugNext(step)) return SupplyFolkResult.Ignored;
                    int tick = 1 + (int)(elapsed * 100);
                    int lastTick = points % TugStateBase;
                    if (lastTick != 0 && tick - lastTick < Math.Round(TugInterval * 100))
                        return SupplyFolkResult.Ignored;
                    step++;
                    // Faster final pull wins a tie between the same number of good pulls.
                    points = step * TugStateBase + tick;
                    return step >= TugPullCount ? SupplyFolkResult.Finished : SupplyFolkResult.Continue;

                case SupplyFolkKind.MandarinSquares:
                    if (arg < 1 || arg > 3) return SupplyFolkResult.Ignored;
                    int best = Math.Max(PitYield(seed, 1), Math.Max(PitYield(seed, 2), PitYield(seed, 3)));
                    points = (int)Math.Round(PitYield(seed, arg) * 90000.0 / best + 9999 * (1 - elapsed / Duration(kind)));
                    step = 1;
                    return SupplyFolkResult.Finished;

                case SupplyFolkKind.BlindmansBuff:
                    if (arg < 1 || arg > 3 || elapsed < RevealTime) return SupplyFolkResult.Ignored;
                    points = arg == GoatGate(seed)
                        ? (int)Math.Round(80000 + 20000 * (1 - (elapsed - RevealTime) / (Duration(kind) - RevealTime)))
                        : 0;
                    step = 1;
                    return SupplyFolkResult.Finished;

                case SupplyFolkKind.ThrowCon:
                    if (arg != 0) return SupplyFolkResult.Ignored;
                    if (step == 0 && elapsed < ThrowAimTime)
                    {
                        points = AimPoints(ThrowAim(elapsed), ThrowAimTarget(seed));
                        step = 1;
                        return SupplyFolkResult.Continue;
                    }
                    if (elapsed < ThrowAimTime) return SupplyFolkResult.Ignored;
                    points += AimPoints(ThrowPower(elapsed), ThrowPowerTarget(seed));
                    step = 2;
                    return SupplyFolkResult.Finished;

                default:
                    return SupplyFolkResult.Ignored;
            }
        }

        public static int Score(SupplyFolkKind kind, int step, int points)
        {
            if (kind == SupplyFolkKind.TugOfWar)
                return step == 0 ? 0 : (int)Clamp(step * 12000 + 3999 - 10 * (points % TugStateBase), 0, MaxScore);
            return (int)Clamp(points, 0, MaxScore);
        }

        public static int BotScore(SupplyFolkKind kind, float seed, double skill)
        {
            int step = 0, points = 0;
            for (int i = 0; i * .02 < Duration(kind); i++)
            {
                double elapsed = i * .02;
                int arg = BotInput(kind, seed, elapsed, step, skill);
                if (arg >= 0 && Step(kind, seed, elapsed, arg, ref step, ref points) == SupplyFolkResult.Finished)
                    break;
            }
            return Score(kind, step, points);
        }

        /// <summary>Optional host-only bot schedule. Skill is one random draw in [0,1], held for the active seat.</summary>
        public static int BotInput(SupplyFolkKind kind, float seed, double elapsed, int step, double skill)
        {
            if (elapsed < 0 || elapsed >= Duration(kind)) return -1;
            skill = Clamp(skill, 0, 1);
            switch (kind)
            {
                case SupplyFolkKind.JumpRope:
                    int beat = (int)(elapsed / JumpBeatLength);
                    return elapsed >= JumpBeatCenter(seed, beat) + (1 - skill) * .22 ? 0 : -1;
                case SupplyFolkKind.TugOfWar:
                    return elapsed >= (step + 1) * (.28 + .18 * (1 - skill)) ? TugNext(step) : -1;
                case SupplyFolkKind.MandarinSquares:
                    if (elapsed < 1.1) return -1;
                    if (skill < .45) return 1 + (Key(seed) % 3);
                    int best = 1;
                    for (int i = 2; i <= 3; i++)
                        if (PitYield(seed, i) > PitYield(seed, best)) best = i;
                    return best;
                case SupplyFolkKind.BlindmansBuff:
                    if (elapsed < RevealTime + .35) return -1;
                    return skill > .22 ? GoatGate(seed) : 1 + (GoatGate(seed) % 3);
                case SupplyFolkKind.ThrowCon:
                    double miss = (1 - skill) * .23;
                    if (step == 0 && elapsed < ThrowAimTime)
                        return ThrowAim(elapsed) >= ThrowAimTarget(seed) + miss ? 0 : -1;
                    return ThrowPower(elapsed) >= ThrowPowerTarget(seed) - miss ? 0 : -1;
                default: return -1;
            }
        }
    }
}
