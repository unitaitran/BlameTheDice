using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Saban.Combat;
using Saban.Core;
using Saban.Networking;
using Saban.Presentation;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Saban.Tests
{
    public sealed class TacticalIntegrationTests : InputTestFixture
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static object Get(object o, string name) => o.GetType().GetField(name, Private).GetValue(o);
        static void Set(object o, string name, object value) => o.GetType().GetField(name, Private).SetValue(o, value);
        static object Call(object o, string name, params object[] args) => o.GetType().GetMethod(name, Private).Invoke(o, args);

        [UnityTest]
        public IEnumerator ReceivePreservesSelectionAcrossTargetedPhaseCyclePrunesDeathAndRecallsMixedGroupSafely()
        {
            yield return SceneManager.LoadSceneAsync("DevNetwork", LoadSceneMode.Single);
            var bootstrap = UnityEngine.Object.FindAnyObjectByType<NetworkBootstrap>();
            bootstrap.Host("17921");
            var manager = UnityEngine.Object.FindAnyObjectByType<NetworkManager>();
            var state = UnityEngine.Object.FindAnyObjectByType<DevSessionState>();
            var combat = UnityEngine.Object.FindAnyObjectByType<CombatNetworkState>();
            var source = UnityEngine.Object.FindAnyObjectByType<NetworkCombatSource>();
            float deadline = Time.realtimeSinceStartup + 10;
            while (!state.IsSpawned && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(state.IsSpawned, Is.True);
            // Controlled integration fixture: host NGO is real, the second roster entry/phase frames are injected,
            // not a second human or a full-match-flow claim. Stop only the phase driver, not presenters/NGO.
            bootstrap.enabled = false;
            // Injected phase frames represent a scene that has already completed the NGO barrier.
            Set(bootstrap, "localSceneReady", true);
            Call(state, "SetMatch", new DevMatchInfo { Started = true, MatchId = new Unity.Collections.FixedString64Bytes(Guid.NewGuid().ToString()), Seed = 1 });
            Call(state, "SetPeers", new List<DevPeer> {
                new DevPeer { Client = 0, Slot = 1, State = LobbySlotState.Active, SpawnPoint = 0 },
                new DevPeer { Client = 99, Slot = 2, State = LobbySlotState.Active, SpawnPoint = 3 } });
            Set(bootstrap, "peerViewsStale", true);
            var keyboard = InputSystem.AddDevice<Keyboard>("TacticalIntegrationKeyboard");
            source.Controls.devices = new InputDevice[] { keyboard };
            void Phase(MatchPhase phase, int round = 1) => Call(state, "SetPhase", new DevPhaseState {
                Phase = phase, Round = round, EndTime = bootstrap.ServerTime + 30 });
            CombatNetFrame Frame(MatchPhase phase, int round = 1, bool dead = false) => new CombatNetFrame {
                Phase = (byte)phase, Round = (byte)round, Merit = new int[7], Objectives = new CombatNetObjective[3],
                Squads = new[] {
                    new CombatNetSquad { Id=1, Owner=1, Kind=(byte)UnitKind.Infantry, Health=100, X=800, Y=700 },
                    new CombatNetSquad { Id=2, Owner=2, Kind=(byte)UnitKind.Infantry, Health=100, X=1000, Y=700 },
                    new CombatNetSquad { Id=3, Owner=1, Kind=(byte)UnitKind.Scout, Health=(byte)(dead?0:70), Status=(byte)(dead?SquadStatus.Defeated:SquadStatus.Active), X=800, Y=900 } } };
            IEnumerator Press(params Key[] keys)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                InputSystem.Update();
                Call(source, "Update");
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.Update();
                yield return null;
            }
            try
            {
                Phase(MatchPhase.Battle);
                Call(source, "Receive", Frame(MatchPhase.Battle));
                yield return null;
                Call(source, "SetSelection", source.Board.Squads.ToArray(), false);
                Assert.That(source.Selected.Select(s=>s.Id.Value), Is.EquivalentTo(new[]{1,3}));
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
                Assert.That(source.KeyboardEnabled, Is.True, $"fixture tactical gate phase={source.Phase} remaining={source.Remaining} active={Get(source, "active")}");
                yield return Press(Key.LeftCtrl, Key.Digit1);
                var groups = (Dictionary<int,UnitId[]>)Get(source,"groups");
                Assert.That(groups.ContainsKey(0), Is.True, "actual ReadGroups stores ctrl+1");
                // Corrupted/stale mixed group is deliberately injected; recall must use the production ownership filter.
                groups[0] = new[]{new UnitId(1),new UnitId(2),new UnitId(3)};
                foreach (MatchPhase phase in new[]{MatchPhase.RoundResults,MatchPhase.CaptureTheFlag,MatchPhase.Draft,MatchPhase.Planning})
                {
                    Phase(phase, phase == MatchPhase.RoundResults ? 1 : 2);
                    if (phase == MatchPhase.RoundResults || phase == MatchPhase.Planning)
                        Call(source,"Receive",Frame(phase,phase == MatchPhase.RoundResults ? 1 : 2));
                    yield return null;
                    Assert.That(source.Selected.Select(s=>s.Id.Value),Is.EquivalentTo(new[]{1,3}), "selection through "+phase);
                }
                Phase(MatchPhase.Battle,2);
                Call(source,"Receive",Frame(MatchPhase.Battle,2,true));
                Assert.That(source.Selected.Select(s=>s.Id.Value),Is.EqualTo(new[]{1}), "Receive prunes a selected death");
                Call(source,"SetSelection",Array.Empty<CombatSquad>(),false);
                yield return Press(Key.Digit1);
                Assert.That(source.Selected.Select(s=>s.Id.Value),Is.EqualTo(new[]{1}), "real group recall rejects enemy and dead member");
                Assert.That(source.Board.Squad(new UnitId(2)).Owner.Value,Is.EqualTo(2), "enemy really existed in fixture");

                yield return SceneManager.LoadSceneAsync("CtfArena", LoadSceneMode.Additive);
                var ctfSource = UnityEngine.Object.FindAnyObjectByType<NetworkCtfSource>();
                var ctfState = UnityEngine.Object.FindAnyObjectByType<CtfNetworkState>();
                Assert.That(ctfSource, Is.Not.Null);
                var ctfControls = (InputActionAsset)Get(ctfSource, "controls");
                ctfControls.devices = new InputDevice[] { keyboard };
                Set(bootstrap, "localArenaReady", true);
                Phase(MatchPhase.CaptureTheFlag, 2);
                Assert.That(bootstrap.Snapshot.InputEnabled, Is.False, "CTF requires a fresh authoritative frame");
                typeof(CtfNetworkState).GetProperty("Latest").SetValue(ctfState, new CtfNetSnapshot
                {
                    Round = 2, Players = Array.Empty<CtfNetPlayer>(), Flags = Array.Empty<CtfNetFlag>()
                });
                Call(source, "Update");
                uint ordersBefore = (uint)Get(combat, "inputSequence");
                uint movesBefore = (uint)Get(ctfState, "moveSequence");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D, Key.Q, Key.H));
                InputSystem.Update();
                Call(source, "Update");
                Call(ctfSource, "Update");
                Assert.That(bootstrap.Snapshot.InputEnabled, Is.True);
                Assert.That((uint)Get(ctfState, "moveSequence"), Is.GreaterThan(movesBefore), "CTF D intent reaches actual sender");
                Assert.That((uint)Get(combat, "inputSequence"), Is.EqualTo(ordersBefore), "Q/H cannot send tactical input during CTF");
                Assert.That(source.KeyboardEnabled, Is.False);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.Update();
                Phase(MatchPhase.Battle, 2);
                Call(source, "Update");
                movesBefore = (uint)Get(ctfState, "moveSequence");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D, Key.Q, Key.H));
                InputSystem.Update();
                Call(source, "Update");
                Call(ctfSource, "Update");
                Assert.That(source.KeyboardEnabled, Is.True);
                Assert.That((uint)Get(combat, "inputSequence"), Is.GreaterThan(ordersBefore), "H sends a tactical intent during Battle");
                Assert.That((uint)Get(ctfState, "moveSequence"), Is.EqualTo(movesBefore), "same D key cannot send CTF movement during Battle");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.Update();
                ctfControls.devices = null;
                yield return SceneManager.UnloadSceneAsync("CtfArena");
            }
            finally
            {
                source.Controls.devices = null;
                InputSystem.RemoveDevice(keyboard);
                manager.Shutdown();
            }
            yield return null;
        }
    }
}
