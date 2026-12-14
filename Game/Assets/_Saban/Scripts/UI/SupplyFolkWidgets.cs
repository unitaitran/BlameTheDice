using System;
using Saban.Core;

namespace Saban.UI
{
    /// <summary>Pure presentation model; all decisions and scoring live in SupplyFolkRules.</summary>
    internal static class SupplyFolkWidgets
    {
        internal struct Frame
        {
            public string Title, Prompt, ChoiceA, ChoiceB, ChoiceC;
            public float Meter, Target;
            public bool ShowMeter, Active;
            public int Choices;
        }

        internal static string Title(SupplyFolkKind kind) => kind switch
        {
            SupplyFolkKind.JumpRope => "Nhảy dây",
            SupplyFolkKind.TugOfWar => "Kéo co",
            SupplyFolkKind.MandarinSquares => "Ô ăn quan",
            SupplyFolkKind.BlindmansBuff => "Bịt mắt bắt dê",
            SupplyFolkKind.ThrowCon => "Ném còn",
            _ => "Trò chơi dân gian"
        };

        internal static int DefaultArg(SupplyFolkKind kind, int step) => kind switch
        {
            SupplyFolkKind.TugOfWar => SupplyFolkRules.TugNext(step),
            SupplyFolkKind.MandarinSquares => -1,
            SupplyFolkKind.BlindmansBuff => -1,
            _ => 0
        };

        internal static Frame State(SupplyFolkKind kind, float seed, double elapsed, int step, int? revealedGate=null)
        {
            var frame = new Frame { Title = Title(kind), Target = .5f };
            bool active = elapsed >= 0 && elapsed < SupplyFolkRules.Duration(kind);
            double t = active ? elapsed : 0;
            frame.Active = active;

            switch (kind)
            {
                case SupplyFolkKind.JumpRope:
                    int beat = (int)(t / SupplyFolkRules.JumpBeatLength);
                    frame.Active &= (step & (1 << beat)) == 0;
                    frame.ShowMeter = true;
                    frame.Meter = (float)(t / SupplyFolkRules.JumpBeatLength - beat);
                    frame.Target = (float)(SupplyFolkRules.JumpBeatCenter(seed, beat) / SupplyFolkRules.JumpBeatLength - beat);
                    frame.Prompt = $"Nhịp {beat + 1}/{SupplyFolkRules.JumpBeatCount} · Nhấn Space lúc vạch vào vùng sáng";
                    break;

                case SupplyFolkKind.TugOfWar:
                    bool first = SupplyFolkRules.TugNext(step) == 1;
                    frame.Choices = 2;
                    frame.ShowMeter = true;
                    frame.Meter = step / (float)SupplyFolkRules.TugPullCount;
                    frame.Target = 1;
                    frame.ChoiceA = first ? "TRÁI •" : "Trái";
                    frame.ChoiceB = first ? "Phải" : "PHẢI •";
                    frame.Prompt = $"Kéo {step}/{SupplyFolkRules.TugPullCount} · Bấm luân phiên Trái / Phải";
                    break;

                case SupplyFolkKind.MandarinSquares:
                    frame.Choices = 3;
                    frame.ChoiceA = $"Ô 1 · {SupplyFolkRules.Pit(seed, 0)}";
                    frame.ChoiceB = $"Ô 2 · {SupplyFolkRules.Pit(seed, 1)}";
                    frame.ChoiceC = $"Ô 3 · {SupplyFolkRules.Pit(seed, 2)}";
                    frame.Prompt = $"Bàn hạt: {SupplyFolkRules.Pit(seed, 0)} | {SupplyFolkRules.Pit(seed, 1)} | {SupplyFolkRules.Pit(seed, 2)} | {SupplyFolkRules.Pit(seed, 3)} | {SupplyFolkRules.Pit(seed, 4)} · Chọn ô thu được nhiều hạt nhất";
                    break;

                case SupplyFolkKind.BlindmansBuff:
                    frame.Choices = 3;
                    frame.ShowMeter = true;
                    frame.Meter = (float)(t / SupplyFolkRules.Duration(kind));
                    frame.Target = (float)(SupplyFolkRules.RevealTime / SupplyFolkRules.Duration(kind));
                    bool reveal = active && elapsed < SupplyFolkRules.RevealTime;
                    // A parallel client receives its own transient gate, never the secret seed.
                    int goat = reveal ? (revealedGate ?? SupplyFolkRules.GoatGate(seed)) : 0;
                    frame.ChoiceA = goat == 1 ? "Trái: DÊ" : "Trái";
                    frame.ChoiceB = goat == 2 ? "Giữa: DÊ" : "Giữa";
                    frame.ChoiceC = goat == 3 ? "Phải: DÊ" : "Phải";
                    frame.Active = active && !reveal;
                    frame.Prompt = reveal ? "Nhớ vị trí chú dê" : "Chú dê ở đâu? Chọn một cửa";
                    break;

                case SupplyFolkKind.ThrowCon:
                    bool power = t >= SupplyFolkRules.ThrowAimTime;
                    frame.ShowMeter = true;
                    frame.Meter = (float)(power ? SupplyFolkRules.ThrowPower(t) : SupplyFolkRules.ThrowAim(t));
                    frame.Target = (float)(power ? SupplyFolkRules.ThrowPowerTarget(seed) : SupplyFolkRules.ThrowAimTarget(seed));
                    frame.Prompt = power ? "Nhấn Space lấy lực ném" : (step > 0 ? "Đã ngắm · Chờ thanh lực" : "Nhấn Space để ngắm vào vòng");
                    frame.Active &= power || step == 0;
                    break;
            }

            if (elapsed < 0) frame.Prompt = "Chuẩn bị…";
            return frame;
        }
    }
}
