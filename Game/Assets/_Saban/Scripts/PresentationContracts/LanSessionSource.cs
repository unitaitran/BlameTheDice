using System;
using System.Collections.Generic;
using Saban.Core;
using UnityEngine;

namespace Saban.Presentation
{
    public enum LanSessionStatus { Idle, Connecting, Host, Client, Leaving }

    public enum LanNotice
    {
        None, InvalidEndpoint, StartFailed, Disconnected, SceneLoadFailed, RequestAccepted, RequestRejected,
        RoomFull, MatchInProgress, VersionMismatch, DuplicateIdentity, JoinRefused, StartRejected, ReadyRejected, CharacterRejected, Reconnecting, Reconnected, ReconnectExpired, HostLeft
    }

    public enum LobbyPeerState { Joining, Connected, AwaitingReconnect, Departed }

    /// <summary>One roster row. Slot is the stable player identity, independent of the NGO ClientId.</summary>
    public readonly struct LobbyPeerView
    {
        public int Slot { get; }
        public string DisplayName { get; }
        public LobbyPeerState State { get; }
        public bool Ready { get; }
        public bool IsHost { get; }
        public bool IsLocal { get; }
        /// <summary>Index 0–5 on the six-position spawn ring once the match starts; -1 in the Lobby.</summary>
        public int SpawnPoint { get; }
        /// <summary>Chosen general (0 .. MatchRules.CharacterCount - 1); several players may share one.</summary>
        public int Character { get; }

        public LobbyPeerView(int slot, string displayName, LobbyPeerState state, bool ready, bool isHost,
            bool isLocal, int spawnPoint, int character = 0)
        {
            Slot = slot;
            DisplayName = displayName;
            State = state;
            Ready = ready;
            IsHost = isHost;
            IsLocal = isLocal;
            SpawnPoint = spawnPoint;
            Character = character;
        }
    }

    public readonly struct LanSessionSnapshot
    {
        public LanSessionStatus Status { get; }
        public LanNotice Notice { get; }
        public MatchPhase Phase { get; }
        public int Round { get; }
        public double PhaseEndServerTime { get; }
        public int LocalSlot { get; }
        public int PlayerCount { get; }
        public int LocalSampleValue { get; }
        public bool InputEnabled { get; }
        /// <summary>Host only: everyone active is ready and at least MinPlayers are present.</summary>
        public bool CanStartScene { get; }
        public int MaxPlayers { get; }
        public IReadOnlyList<LobbyPeerView> Peers { get; }
        public bool LocalReady { get; }
        public bool CanToggleReady { get; }
        public bool CanReturnToLobby { get; }
        public bool MatchStarted { get; }
        /// <summary>Short display form of the server MatchId; empty in the Lobby.</summary>
        public string MatchCode { get; }
        public uint MatchSeed { get; }
        public bool HasReconnectToken { get; }

        public LanSessionSnapshot(LanSessionStatus status, LanNotice notice, MatchPhase phase, int round,
            double phaseEndServerTime, int localSlot, int playerCount, int localSampleValue,
            bool inputEnabled, bool canStartScene, int maxPlayers, IReadOnlyList<LobbyPeerView> peers,
            bool localReady, bool canToggleReady, bool canReturnToLobby, bool matchStarted, string matchCode,
            uint matchSeed, bool hasReconnectToken)
        {
            Status = status;
            Notice = notice;
            Phase = phase;
            Round = round;
            PhaseEndServerTime = phaseEndServerTime;
            LocalSlot = localSlot;
            PlayerCount = playerCount;
            LocalSampleValue = localSampleValue;
            InputEnabled = inputEnabled;
            CanStartScene = canStartScene;
            MaxPlayers = maxPlayers;
            Peers = peers ?? Array.Empty<LobbyPeerView>();
            LocalReady = localReady;
            CanToggleReady = canToggleReady;
            CanReturnToLobby = canReturnToLobby;
            MatchStarted = matchStarted;
            MatchCode = matchCode ?? string.Empty;
            MatchSeed = matchSeed;
            HasReconnectToken = hasReconnectToken;
        }
    }

    public abstract class LanSessionSource : MonoBehaviour
    {
        public abstract LanSessionSnapshot Snapshot { get; }
        public abstract double ServerTime { get; }
        public abstract event Action Changed;
        /// <summary>Name sent with the next Host or Join; the server may shorten it or add a suffix.</summary>
        public abstract string DisplayName { get; set; }
        public abstract void Host(string port);
        public abstract void Join(string address, string port);
        public abstract void Leave();
        public abstract void SetReady(bool ready);
        /// <summary>Asks for a general; the server refuses a change while ready or outside the lobby.</summary>
        public abstract void SelectCharacter(int character);
        /// <summary>Request match start; the server rejects it unless the sender is the host and all are ready.</summary>
        public abstract void StartScene();
        public abstract void ReturnToLobby();
        public abstract void SendSample();
    }
}
