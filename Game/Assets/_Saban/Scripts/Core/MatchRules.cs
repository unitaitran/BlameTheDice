using System;
using System.Collections.Generic;

namespace Saban.Core
{
    public enum MatchPhase
    {
        Lobby, Briefing, CaptureTheFlag, Draft, Planning, Battle, RoundResults, FinalResults
    }

    public sealed class MatchRules
    {
        public static MatchRules Mvp { get; } = new MatchRules();
        public int MinPlayers { get; } = 2;
        /// <summary>Selectable generals; players may pick the same one (D021).</summary>
        public int CharacterCount { get; } = 10;
        public int MaxPlayers => RankTickets.Count;
        public int Rounds { get; } = 6;
        public int TicketCap { get; } = 6;
        public int BaseInfantry { get; } = 2;
        public int StartingScouts { get; } = 1;
        public int MaxSquads { get; } = 6;
        public int MaxManpower { get; } = 8;
        public int BaseRecoveryRounds { get; } = 1;
        public int ReserveRecoveryRounds { get; } = 2;
        public int DraftPasses { get; } = 2;
        public int DraftTurnSeconds { get; } = 5;
        public int DraftBufferSeconds { get; } = 10;
        public int ResultSettlementSeconds { get; } = 2;
        public int KillCreditSeconds { get; } = 10;
        public int KillCapturePointCap { get; } = 6;
        public int CaptureBonusPoints { get; } = 1;
        public int ObjectivePoints { get; } = 2;
        public int RaidPoints { get; } = 5;
        public IReadOnlyList<int> RankTickets { get; } = Array.AsReadOnly(new[] { 4, 4, 3, 3, 2, 2 });

        public int? PhaseSeconds(MatchPhase phase) => phase switch
        {
            MatchPhase.Lobby => null,
            MatchPhase.Briefing => 15,
            MatchPhase.CaptureTheFlag => 60,
            MatchPhase.Draft => MaxPlayers * DraftPasses * DraftTurnSeconds + DraftBufferSeconds,
            MatchPhase.Planning => 45,
            MatchPhase.Battle => 90,
            MatchPhase.RoundResults => 15,
            MatchPhase.FinalResults => null,
            _ => throw new ArgumentOutOfRangeException(nameof(phase))
        };

        internal void RequireRound(RoundId round)
        {
            if (round.Value < 1 || round.Value > Rounds)
                throw new ArgumentOutOfRangeException(nameof(round));
        }
    }

    public enum UnitKind { Infantry, Scout, Engineer, Mortar }

    public readonly struct UnitDefinition
    {
        public UnitKind Kind { get; }
        public int StockPerPlayer { get; }
        public int Cost { get; }
        public int Manpower { get; }

        internal UnitDefinition(UnitKind kind, int stockPerPlayer, int cost, int manpower)
        {
            Kind = kind;
            StockPerPlayer = stockPerPlayer;
            Cost = cost;
            Manpower = manpower;
        }
    }

    public sealed class UnitCatalog
    {
        public static UnitCatalog Mvp { get; } = new UnitCatalog();
        public IReadOnlyList<UnitDefinition> Units { get; } = Array.AsReadOnly(new[]
        {
            new UnitDefinition(UnitKind.Infantry, 4, 1, 1),
            new UnitDefinition(UnitKind.Scout, 1, 2, 1),
            new UnitDefinition(UnitKind.Engineer, 1, 2, 1),
            new UnitDefinition(UnitKind.Mortar, 1, 3, 2)
        });

        public UnitDefinition this[UnitKind kind]
        {
            get
            {
                foreach (UnitDefinition unit in Units)
                    if (unit.Kind == kind)
                        return unit;

                throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }
}
