using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Saban.Core;
using Saban.Combat;
using Saban.Presentation;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace Saban.Networking
{
    /// <summary>Opt-in player diagnostics: normal ready/start, six rounds, return with connections, then replay.</summary>
    internal sealed class FullMatchSmoke
    {
        private readonly NetworkBootstrap source;
        private readonly Action<string> fail, pass;
        private bool failed;
        private string captures;
        private readonly List<InputDevice> muted = new List<InputDevice>();
        private Mouse mouse;
        private UnityEngine.InputSystem.UI.InputSystemUIInputModule inputModule;
        private UnityEngine.InputSystem.Utilities.ReadOnlyArray<InputDevice>? priorInputDevices;
        private int networkObjects;
        private bool uiReview => Environment.GetCommandLineArgs().Contains("-saban-ui-review");
        public FullMatchSmoke(NetworkBootstrap source, Action<string> fail, Action<string> pass)
        { this.source = source; this.fail = fail; this.pass = pass; }
        private void Check(bool valid, string label)
        {
            Debug.Log($"[Saban Full] {(valid ? "PASS" : "FAIL")} {label}");
            if (!valid && !failed) { failed = true; fail(label); }
        }
        private IEnumerator Wait(Func<bool> condition, string label, float timeout = 45)
        {
            double end = Time.realtimeSinceStartupAsDouble + timeout;
            while (!failed && !condition() && Time.realtimeSinceStartupAsDouble < end) yield return null;
            Check(condition(), label);
        }
        private IEnumerator Capture(string label)
        {
            if (string.IsNullOrEmpty(captures)) yield break;
            Directory.CreateDirectory(captures);
            foreach (int width in uiReview ? new[] {Screen.width} : new[] {2560,1280})
            {
                Screen.SetResolution(width, width * 9 / 16, FullScreenMode.Windowed);
                yield return new WaitForSecondsRealtime(.35f);
                yield return new WaitForEndOfFrame();
                if (label.StartsWith("final-"))
                {
                    var root = UnityEngine.Object.FindObjectsByType<Canvas>()
                        .First(c => c.name == "Network combat HUD").transform;
                    Rect Bounds(string name)
                    {
                        var corners = new Vector3[4];
                        ((RectTransform)root.Find(name)).GetWorldCorners(corners);
                        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
                    }
                    var merit = Bounds("Công trạng"); var ranking = Bounds("Kết quả trận");
                    float gap = merit.yMin - ranking.yMax;
                    Check(Screen.width == width && Screen.height == width * 9 / 16, "requested Final capture resolution applied");
                    Check(gap > 0 && !merit.Overlaps(ranking), $"Final geometry {Screen.width}x{Screen.height} gap={gap:F2}px");
                    Check(!merit.Overlaps(Bounds("Mục tiêu")) && !ranking.Overlaps(Bounds("Room actions")) && ranking.yMin >= 0,
                        "Final cards clear objectives/buttons and viewport");
                    Check(root.Find("Công trạng").Cast<Transform>().Count(t => t.name.StartsWith("Phe ") && t.gameObject.activeSelf) == source.Snapshot.PlayerCount,
                        "Final all connected merit rows visible");
                }
                ScreenCapture.CaptureScreenshot(Path.Combine(captures, label + "-" + width + ".png"));
                yield return new WaitForSecondsRealtime(.15f);
            }
        }
        private static IEnumerator QueueStartClick(Mouse mouse, Vector2 point)
        {
            // After a scene reload, the UI module may have lost its cached position even when the device
            // still sits over Start. A neutral move on either side guarantees a fresh point action.
            Vector2 warm = point + new Vector2(point.x < Screen.width * .5f ? 6 : -6, 0);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = warm });
            yield return null;
            yield return null;
            foreach (ushort buttons in new ushort[] { 0, 1, 0 })
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = buttons });
                yield return null;
                yield return null;
            }
        }

        private IEnumerator ClickStart()
        {
            Button button = UnityEngine.Object.FindObjectsByType<Button>()
                .FirstOrDefault(b => b.gameObject.name == "BẮT ĐẦU" && b.IsInteractable());
            Check(button != null, "visible and interactable Start button");
            if (button == null) yield break;

            EventSystem events = EventSystem.current;
            var rect = (RectTransform)button.transform;
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            var hits = new List<RaycastResult>();
            if (events != null)
                events.RaycastAll(new PointerEventData(events) { position = point }, hits);
            GameObject top = hits.Count > 0 ? hits[0].gameObject : null;
            GameObject hitHandler = top != null ? ExecuteEvents.GetEventHandler<IPointerClickHandler>(top) : null;
            string groups = string.Join(",", button.GetComponentsInParent<CanvasGroup>(true)
                .Select(group => $"{group.name}:{group.alpha:F2}/{group.interactable}/{group.blocksRaycasts}"));
            Debug.Log($"[Saban UIStartTrace] phase={source.Snapshot.Phase} round={source.Snapshot.Round} " +
                $"status={source.Snapshot.Status} canStart={source.Snapshot.CanStartScene} " +
                $"buttonInteractable={button.IsInteractable()} selected={events?.currentSelectedGameObject?.name ?? "none"} " +
                $"point={point} bounds={RectTransformUtility.RectangleContainsScreenPoint(rect, point)} " +
                $"topHit={top?.name ?? "none"} handler={hitHandler?.name ?? "none"} groups=[{groups}] " +
                $"matchBefore={source.MatchIdText}");
            Check(events != null && top != null && hitHandler == button.gameObject,
                $"Start raycast target is the real button (top={top?.name ?? "none"}, handler={hitHandler?.name ?? "none"})");
            if (events == null || mouse == null) yield break;

            int pointerDown = 0, pointerUp = 0, pointerClick = 0, buttonClicks = 0;
            var trigger = button.gameObject.AddComponent<EventTrigger>();
            trigger.triggers = new List<EventTrigger.Entry>();
            void Trace(EventTriggerType type, Action record)
            {
                var entry = new EventTrigger.Entry { eventID = type };
                entry.callback.AddListener(_ =>
                {
                    record();
                    Debug.Log($"[Saban UIStartTrace] {type} count=" +
                        (type == EventTriggerType.PointerDown ? pointerDown :
                         type == EventTriggerType.PointerUp ? pointerUp : pointerClick));
                });
                trigger.triggers.Add(entry);
            }
            Trace(EventTriggerType.PointerDown, () => pointerDown++);
            Trace(EventTriggerType.PointerUp, () => pointerUp++);
            Trace(EventTriggerType.PointerClick, () => pointerClick++);
            UnityAction clickSpy = () =>
            {
                buttonClicks++;
                Debug.Log($"[Saban UIStartTrace] Button.onClick count={buttonClicks} status={source.Snapshot.Status} " +
                    $"canStart={source.Snapshot.CanStartScene} phase={source.Snapshot.Phase}");
            };
            button.onClick.AddListener(clickSpy);
            string matchBefore = source.MatchIdText;

            yield return QueueStartClick(mouse, point);
            Check(pointerDown == 1 && pointerUp == 1 && pointerClick == 1,
                $"one InputSystem pointer down/up/click (down={pointerDown}, up={pointerUp}, click={pointerClick})");
            Check(buttonClicks == 1, $"one production Button.onClick (count={buttonClicks})");
            if (buttonClicks == 1)
                yield return Wait(() => source.Snapshot.MatchStarted && source.MatchIdText != matchBefore,
                    "one UI click accepted by server with a fresh MatchId", 10);

            button.onClick.RemoveListener(clickSpy);
            UnityEngine.Object.Destroy(trigger);
        }
        public IEnumerator Run(bool host, string port, int players, string directory)
        {
            captures = directory;
            bool review = host && uiReview && !string.IsNullOrEmpty(captures);
            int oldDetails = PlayerPrefs.GetInt("saban.ui.mapDetails", 0);
            float oldSize = PlayerPrefs.GetFloat("saban.ui.size", 1);
            void OpenPanel(string name) => UnityEngine.Object.FindObjectsByType<Button>()
                .Single(b => b.name == name).onClick.Invoke();
            if (host)
            {
                foreach (InputDevice device in InputSystem.devices.ToArray())
                    if (device.enabled && (device is Mouse || device is Keyboard)) { muted.Add(device); InputSystem.DisableDevice(device); }
                mouse = InputSystem.AddDevice<Mouse>("FullMatchReview");
                inputModule = EventSystem.current != null
                    ? EventSystem.current.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() : null;
                Check(inputModule != null, "Input System UI module available for replay Start click");
                if (inputModule != null)
                {
                    priorInputDevices = inputModule.actionsAsset.devices;
                    inputModule.actionsAsset.devices = new InputDevice[] {mouse};
                }
            }
            try
            {
                if (review)
                {
                    float scale = Environment.GetCommandLineArgs().Contains("-saban-ui-110") ? 1.1f : 1;
                    PlayerPrefs.SetFloat("saban.ui.size", scale);
                    PlayerPrefs.SetInt("saban.ui.mapDetails", 1);
                    Debug.Log($"[Saban UIReview] scale={scale:F2} details=1");
                    yield return new WaitForSecondsRealtime(5); // Unity splash must finish before home evidence.
                    yield return Capture("home");
                    OpenPanel("Tìm phòng");
                    yield return Capture("join");
                    OpenPanel("Quay lại");
                    OpenPanel("Tạo phòng");
                    yield return Capture("create");
                    OpenPanel("Quay lại");
                    OpenPanel("Hướng dẫn");
                    yield return Capture("guide-ctf");
                    OpenPanel("Sa bàn");
                    yield return Capture("guide-tactical");
                    OpenPanel("Đóng");
                    OpenPanel("Cài đặt");
                    yield return Capture("settings");
                    OpenPanel("Đóng");
                }
                source.DisplayName = uiReview ? "Nguyễn Trường Sơn 20" : host ? "Chỉ huy" : "Đồng đội";
                if (host) source.Host(port); else source.Join("127.0.0.1",port);
                yield return Wait(() => source.Snapshot.LocalSlot > 0, "assigned lobby seat");
                if (failed) yield break;
                int localSlot=source.Snapshot.LocalSlot;
                networkObjects=NetworkManager.Singleton.SpawnManager.SpawnedObjects.Count;
                string previousMatch=null; uint previousSeed=0;
                for (int match=1;match<=2;match++)
                {
                    source.SetReady(true);
                    if (host)
                    {
                        yield return Wait(() => source.Snapshot.CanStartScene && source.Snapshot.PlayerCount == players, "everyone ready");
                        yield return Capture("lobby-"+match);
                        if (review && match == 1)
                        {
                            OpenPanel("Hướng dẫn");
                            OpenPanel("Sáu phe");
                            yield return Capture("six-roster");
                            OpenPanel("Đóng");
                        }
                        yield return ClickStart();
                    }
                    yield return Wait(() => source.Snapshot.MatchStarted && source.Snapshot.Round == 1, "match started");
                    if (failed) yield break;
                    string id=source.MatchIdText; uint seed=source.Snapshot.MatchSeed;
                    Check(id != previousMatch && (match==1 || seed!=previousSeed), "fresh MatchId and seed");
                    previousMatch=id; previousSeed=seed;
                    Recruitment army=null; CombatField field=null; ScoreLedger ledger=null;
                    var seen=new HashSet<string>(); var bought=new HashSet<string>();
                    MatchPhase oldPhase=MatchPhase.Lobby; int oldRound=0;
                    double deadline=Time.realtimeSinceStartupAsDouble+600;
                    CombatNetFrame beforeCtf=default;
                    int[] stableIds=null;
                    while (!failed && source.Snapshot.Phase != MatchPhase.FinalResults && Time.realtimeSinceStartupAsDouble<deadline)
                    {
                        var snapshot=source.Snapshot; var phase=snapshot.Phase; int round=snapshot.Round;
                        if (round>0 && (phase!=oldPhase || round!=oldRound))
                        {
                            Debug.Log($"[Saban Full] OBSERVE match={id} round={round} phase={phase} end={snapshot.PhaseEndServerTime:F3}");
                            seen.Add(round+":"+phase);
                            if (review && match == 1 && round == 1)
                            {
                                yield return Capture("phase-"+phase);
                                if (phase == MatchPhase.Battle)
                                {
                                    OpenPanel("Phím nâng cao");
                                    yield return Capture("battle-advanced");
                                    PlayerPrefs.SetInt("saban.ui.mapDetails", 0);
                                    yield return Capture("battle-compact");
                                    PlayerPrefs.SetInt("saban.ui.mapDetails", 1);
                                }
                            }
                            if (host && source.Combat.Field != null)
                            {
                                if (army==null) { army=source.Draft.Army; field=source.Combat.Field; ledger=field.Ledger; stableIds=army.Units.Keys.Select(x=>x.Value).ToArray(); }
                                Check(ReferenceEquals(army,source.Draft.Army) && ReferenceEquals(field,source.Combat.Field) && ReferenceEquals(ledger,field.Ledger), "same army/field/ledger across scenes");
                                Check(stableIds.SequenceEqual(army.Units.Keys.Select(x=>x.Value)) && army.Units.Count==7*players,"stable 7N UnitIds");
                                if (phase==MatchPhase.CaptureTheFlag) beforeCtf=CombatNetFrame.Project(field,new PlayerSlotId(localSlot),MatchPhase.Planning,1);
                                if (phase==MatchPhase.Draft && beforeCtf.Squads!=null)
                                {
                                    var after=CombatNetFrame.Project(field,new PlayerSlotId(localSlot),MatchPhase.Planning,1);
                                    Check(beforeCtf.Squads.Select(x=>$"{x.Id}:{x.X}:{x.Y}:{x.Health}:{x.Suppression}").SequenceEqual(after.Squads.Select(x=>$"{x.Id}:{x.X}:{x.Y}:{x.Health}:{x.Suppression}")),"CTF freezes persistent squads/HP/morale");
                                }
                                if (phase==MatchPhase.RoundResults) Check(!field.Running,"Battle locks at Results boundary");
                                if (phase==MatchPhase.CaptureTheFlag) Check(field.Shells.Count==0,"no stale shells in CTF");
                            }
                            if (phase==MatchPhase.RoundResults && round==6) yield return Capture("round6-results-"+match);
                            if (phase==MatchPhase.Planning && round==2) yield return Capture("planning2-"+match);
                            oldPhase=phase; oldRound=round;
                        }
                        if (phase==MatchPhase.Draft)
                        {
                            var draft=source.Draft.Latest;
                            string key=round+":"+draft.Turn;
                            if (draft.Active && draft.Turn<draft.Turns.Length && draft.Turns[draft.Turn]==localSlot && source.ServerTime>=draft.TurnStartsAt && bought.Add(key))
                            {
                                source.Draft.Send(0, UnitKind.Infantry,0,draft.Turn,Guid.NewGuid());
                                yield return new WaitForSecondsRealtime(.1f);
                                // If full/sold out, resolve without stalling the phase.
                                source.Draft.Send(1, UnitKind.Infantry,0,draft.Turn,Guid.NewGuid());
                            }
                        }
                        if (phase==MatchPhase.Battle)
                        {
                            var frame=source.Combat.Latest;
                            string key="orders:"+round;
                            if (frame.Squads!=null && frame.Round==round && bought.Add(key))
                            {
                                int n=0;
                                foreach(var unit in frame.Squads.Where(x=>x.Owner==localSlot && x.Status==(byte)SquadStatus.Active))
                                    source.Combat.SendOrder(round,new UnitId(unit.Id),SquadOrder.Move,new Vector2(24+(localSlot%3)*4,16+(n++%2)*2));
                            }
                        }
                        yield return null;
                    }
                    Check(source.Snapshot.Phase==MatchPhase.FinalResults,"reached FinalResults naturally");
                    for(int round=1;round<=6;round++)
                        foreach(var phase in new[]{MatchPhase.Briefing,MatchPhase.CaptureTheFlag,MatchPhase.Draft,MatchPhase.Planning,MatchPhase.Battle,MatchPhase.RoundResults})
                            Check(seen.Contains(round+":"+phase),$"observed round {round} {phase}");
                    yield return Wait(()=>!string.IsNullOrEmpty(source.Combat.FinalResult),"authoritative final ranking");
                    Debug.Log($"[Saban Full] FINAL match={id} seed={seed} result={source.Combat.FinalResult}");
                    yield return Capture("final-"+match);
                    if(host)
                    {
                        Check(ledger.FinalRanks().Length==7,"six-slot ranking");
                        Check(!source.Combat.Field.Running && source.Combat.Field.Shells.Count==0,"final simulation settled");
                        yield return new WaitForSecondsRealtime(2);
                        source.ReturnToLobby();
                    }
                    yield return Wait(()=>source.Snapshot.Phase==MatchPhase.Lobby && !source.Snapshot.MatchStarted,"returned keeping connection");
                    Check(source.Snapshot.Peers.All(p=>!p.Ready) && source.Snapshot.LocalSlot==localSlot,"ready false and stable slot");
                    Check(NetworkManager.Singleton.SpawnManager.SpawnedObjects.Count==networkObjects,"NetworkObject count unchanged");
                    Check(!SceneManager.GetSceneByName(NetworkBootstrap.ArenaScene).isLoaded && !SceneManager.GetSceneByName(NetworkBootstrap.MatchScene).isLoaded,"scenes unloaded");
                    // Allow all peers to inspect ready=false before anyone readies for the second match.
                    yield return new WaitForSecondsRealtime(2);
                }
                if(host) { yield return new WaitForSecondsRealtime(2); }
                source.Leave();
                yield return Wait(()=>source.Snapshot.Status==LanSessionStatus.Idle,"clean shutdown");
                if(!failed) pass("Full match twice, six rounds each, persistent state and no scene/object leak");
            }
            finally
            {
                if (review)
                {
                    PlayerPrefs.SetFloat("saban.ui.size", oldSize);
                    PlayerPrefs.SetInt("saban.ui.mapDetails", oldDetails);
                    PlayerPrefs.Save();
                }
                if (inputModule != null && inputModule.actionsAsset != null) inputModule.actionsAsset.devices = priorInputDevices;
                if(mouse!=null) InputSystem.RemoveDevice(mouse);
                foreach(var device in muted) if(device.added) InputSystem.EnableDevice(device);
            }
        }
    }
}
