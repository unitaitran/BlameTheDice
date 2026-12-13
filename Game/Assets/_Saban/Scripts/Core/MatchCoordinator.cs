using System;

namespace Saban.Core
{
    public enum MatchFlowAction { Briefing, LoadArena, StartCtf, UnloadArena, Draft, Planning, Battle, Results, Final }

    /// <summary>Server-only clock and scene barriers. Domain objects belong to the match, never to an arena scene.</summary>
    public sealed class MatchCoordinator
    {
        public MatchId Match { get; private set; }
        public MatchPhase Phase { get; private set; }
        public int Round { get; private set; }
        public double EndsAt { get; private set; }
        public bool Loading { get; private set; }
        public bool DeveloperTiming { get; private set; }
        public double BattleSeconds => DeveloperTiming ? 12 : 90;
        public event Action<MatchFlowAction> Transition;
        private bool ctfClosed;
        private double ctfSeconds = 60, planningSeconds = 45, resultsSeconds = 15;
        public void ConfigureDurations(double ctf, double planning, double results)
        {
            if (DeveloperTiming) return;
            ctfSeconds = ctf; planningSeconds = planning; resultsSeconds = Math.Max(2, results);
        }

        public void Start(MatchId match, double now, bool developerTiming)
        {
            if (Round != 0 || match.Value == Guid.Empty || !double.IsFinite(now))
                throw new InvalidOperationException("A new match requires an idle coordinator and valid identity/clock.");
            Match = match;
            DeveloperTiming = developerTiming;
            Loading = true;
        }

        public void MatchLoaded(double now)
        {
            if (!Loading || Round != 0) return;
            Round = 1;
            Briefing(now);
        }

        private void Set(MatchPhase phase, double now, double duration, MatchFlowAction action, bool loading = false)
        {
            Phase = phase; EndsAt = now + duration; Loading = loading;
            Transition?.Invoke(action);
        }

        private void Briefing(double now) => Set(MatchPhase.Briefing, now, DeveloperTiming ? 1 : 15, MatchFlowAction.Briefing);

        public void ArenaLoaded(double now)
        {
            if (Phase != MatchPhase.CaptureTheFlag || !Loading || ctfClosed) return;
            Set(Phase, now, DeveloperTiming ? 3 : ctfSeconds, MatchFlowAction.StartCtf);
        }

        public void ArenaUnloaded(double now, double draftDeadline)
        {
            if (Phase != MatchPhase.CaptureTheFlag || !Loading || !ctfClosed) return;
            Set(MatchPhase.Draft, now, draftDeadline - now, MatchFlowAction.Draft);
        }

        public void DraftEndsAt(double deadline)
        {
            if (Phase == MatchPhase.Draft && double.IsFinite(deadline)) EndsAt = Math.Min(EndsAt, deadline);
        }

        public void Advance(double now)
        {
            if (Loading || Round == 0 || !double.IsFinite(now) || now < EndsAt) return;
            switch (Phase)
            {
                case MatchPhase.Briefing:
                    ctfClosed = false;
                    Set(MatchPhase.CaptureTheFlag, now, 0, MatchFlowAction.LoadArena, true);
                    break;
                case MatchPhase.CaptureTheFlag:
                    if (!ctfClosed)
                    {
                        ctfClosed = true;
                        EndsAt = now + (DeveloperTiming ? .25 : 4);
                    }
                    else Set(Phase, now, 0, MatchFlowAction.UnloadArena, true);
                    break;
                case MatchPhase.Draft:
                    Set(MatchPhase.Planning, now, DeveloperTiming ? 2 : planningSeconds, MatchFlowAction.Planning);
                    break;
                case MatchPhase.Planning:
                    Set(MatchPhase.Battle, now, BattleSeconds, MatchFlowAction.Battle);
                    break;
                case MatchPhase.Battle:
                    Set(MatchPhase.RoundResults, now, DeveloperTiming ? 3 : resultsSeconds, MatchFlowAction.Results);
                    break;
                case MatchPhase.RoundResults:
                    if (Round == MatchRules.Mvp.Rounds)
                        Set(MatchPhase.FinalResults, now, 0, MatchFlowAction.Final);
                    else { Round++; Briefing(now); }
                    break;
            }
        }

        public void Reset()
        {
            Match = default; Phase = MatchPhase.Lobby; Round = 0; EndsAt = 0;
            Loading = false; ctfClosed = false; DeveloperTiming = false;
        }
    }
}
