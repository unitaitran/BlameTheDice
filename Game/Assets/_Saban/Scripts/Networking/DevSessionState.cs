using System;
using Saban.Core;
using Unity.Collections;
using Unity.Netcode;

namespace Saban.Networking
{
    public struct DevPhaseState : INetworkSerializable, IEquatable<DevPhaseState>
    {
        public MatchPhase Phase;
        public int Round;
        public double EndTime;
        public bool Loading;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Phase);
            serializer.SerializeValue(ref Round);
            serializer.SerializeValue(ref EndTime);
            serializer.SerializeValue(ref Loading);
        }

        public bool Equals(DevPhaseState other) =>
            Phase == other.Phase && Round == other.Round && EndTime == other.EndTime && Loading == other.Loading;
    }

    public struct DevMatchInfo : INetworkSerializable, IEquatable<DevMatchInfo>
    {
        public bool Started;
        public FixedString64Bytes MatchId;
        public uint Seed;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Started);
            serializer.SerializeValue(ref MatchId);
            serializer.SerializeValue(ref Seed);
        }

        public bool Equals(DevMatchInfo other) =>
            Started == other.Started && MatchId.Equals(other.MatchId) && Seed == other.Seed;
    }

    public struct DevPeer : INetworkSerializable, IEquatable<DevPeer>
    {
        public ulong Client;
        public int Slot;
        public FixedString64Bytes Name;
        public LobbySlotState State;
        public bool Ready;
        public int Character;
        public int SpawnPoint;
        public int SampleValue;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Client);
            serializer.SerializeValue(ref Slot);
            serializer.SerializeValue(ref Name);
            serializer.SerializeValue(ref State);
            serializer.SerializeValue(ref Ready);
            serializer.SerializeValue(ref Character);
            serializer.SerializeValue(ref SpawnPoint);
            serializer.SerializeValue(ref SampleValue);
        }

        public bool Equals(DevPeer other) => Client == other.Client && Slot == other.Slot &&
            Name.Equals(other.Name) && State == other.State && Ready == other.Ready && Character == other.Character &&
            SpawnPoint == other.SpawnPoint && SampleValue == other.SampleValue;
    }

    public enum LobbyAction : byte { Ready, Start, Character }

    public sealed class DevSessionState : NetworkBehaviour
    {
        [UnityEngine.SerializeField] private NetworkBootstrap bootstrap;
        private readonly NetworkVariable<DevPhaseState> phase = new NetworkVariable<DevPhaseState>();
        private readonly NetworkVariable<DevMatchInfo> match = new NetworkVariable<DevMatchInfo>();
        private NetworkList<DevPeer> peers;

        internal DevPhaseState Phase => phase.Value;
        internal DevMatchInfo Match => match.Value;
        internal int PlayerCount => IsSpawned ? peers.Count : 0;
        internal NetworkList<DevPeer> Peers => peers;

        private void Awake() => peers = new NetworkList<DevPeer>();

        public void Configure(NetworkBootstrap source) => bootstrap = source;

        public override void OnNetworkSpawn()
        {
            phase.OnValueChanged += OnPhaseChanged;
            match.OnValueChanged += OnMatchChanged;
            peers.OnListChanged += OnPeersChanged;
            if (IsServer)
            {
                phase.Value = default;
                match.Value = default;
                peers.Clear();
                bootstrap.PublishPeers();
            }

            bootstrap.Refresh();
        }

        public override void OnNetworkDespawn()
        {
            phase.OnValueChanged -= OnPhaseChanged;
            match.OnValueChanged -= OnMatchChanged;
            peers.OnListChanged -= OnPeersChanged;
            bootstrap.Refresh();
        }

        internal void SetPhase(DevPhaseState value) => phase.Value = value;
        internal void SetMatch(DevMatchInfo value) => match.Value = value;

        internal DevPeer FindPeer(ulong client)
        {
            if (IsSpawned)
            {
                foreach (DevPeer peer in peers)
                    if (peer.Client == client && peer.State == LobbySlotState.Active)
                        return peer;
            }

            return default;
        }

        /// <summary>Server: replaces the list contents in slot order, touching only entries that changed.</summary>
        internal void SetPeers(System.Collections.Generic.IReadOnlyList<DevPeer> desired)
        {
            for (int index = 0; index < desired.Count; index++)
            {
                if (index >= peers.Count)
                    peers.Add(desired[index]);
                else if (!peers[index].Equals(desired[index]))
                    peers[index] = desired[index];
            }

            while (peers.Count > desired.Count)
                peers.RemoveAt(peers.Count - 1);
        }

        internal void SendSample(int targetSlot, ulong requestId, uint sequence) =>
            SampleRpc(targetSlot, requestId, sequence);

        internal void SendReady(bool ready, uint sequence) => ReadyRpc(ready, sequence);

        internal void SendStart(uint sequence) => StartRpc(sequence);

        internal void SendCharacter(int character, uint sequence) => CharacterRpc(character, sequence);

        internal void DeliverToken(ulong client, ulong high, ulong low) =>
            TokenRpc(high, low, RpcTarget.Single(client, RpcTargetUse.Temp));

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void SampleRpc(int targetSlot, ulong requestId, uint sequence, RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            SampleResult result = bootstrap.HandleSample(sender, targetSlot, requestId, sequence);
            SampleOutcomeRpc(result, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void SampleOutcomeRpc(SampleResult result, RpcParams rpcParams = default) =>
            bootstrap.SampleOutcome(result);

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void ReadyRpc(bool ready, uint sequence, RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            LobbyRejection result = bootstrap.HandleReady(sender, ready, sequence);
            if (result != LobbyRejection.None)
                LobbyOutcomeRpc(LobbyAction.Ready, result, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void CharacterRpc(int character, uint sequence, RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            LobbyRejection result = bootstrap.HandleCharacter(sender, character, sequence);
            if (result != LobbyRejection.None)
                LobbyOutcomeRpc(LobbyAction.Character, result, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void StartRpc(uint sequence, RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            LobbyRejection result = bootstrap.HandleStart(sender, sequence);
            if (result != LobbyRejection.None)
                LobbyOutcomeRpc(LobbyAction.Start, result, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void LobbyOutcomeRpc(LobbyAction action, LobbyRejection result, RpcParams rpcParams = default) =>
            bootstrap.LobbyOutcome(action, result);

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void TokenRpc(ulong high, ulong low, RpcParams rpcParams = default) =>
            bootstrap.ReceiveToken(high, low);

        private void OnPhaseChanged(DevPhaseState previous, DevPhaseState current) => bootstrap.Refresh();

        private void OnMatchChanged(DevMatchInfo previous, DevMatchInfo current) => bootstrap.Refresh();

        private void OnPeersChanged(NetworkListEvent<DevPeer> change) => bootstrap.Refresh();
    }
}
