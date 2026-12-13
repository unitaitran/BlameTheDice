using System;
using System.Collections;
using System.IO;
using System.Linq;

using Saban.Combat;
using Saban.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace Saban.Networking
{
    /// <summary>Opt-in development player review. Uses real uGUI raycasts and Input System mouse/keyboard events.</summary>
    internal sealed class TacticalInputReview
    {
        private readonly NetworkBootstrap bootstrap;
        private readonly string directory;
        private readonly Action<string> fail;
        private NetworkCombatSource source;
        private Mouse mouse;
        private Keyboard keyboard;
        private Vector2 pointer;
        private bool failed;
        private readonly System.Collections.Generic.List<InputDevice> muted = new System.Collections.Generic.List<InputDevice>();
        private void IsolateInput()
        {
            foreach (InputDevice device in InputSystem.devices.ToArray())
                if (device.enabled && (device is Mouse || device is Keyboard))
                { muted.Add(device); InputSystem.DisableDevice(device); }
        }
        public TacticalInputReview(NetworkBootstrap bootstrap, string directory, Action<string> fail)
        { this.bootstrap = bootstrap; this.directory = directory; this.fail = fail; }

        private void Check(bool condition, string label)
        {
            Debug.Log($"[Saban Tactical UI] {(condition ? "PASS" : "FAIL")} {label}");
            if (!condition) { failed = true; fail("Tactical UI: " + label); }
        }
        private IEnumerator Wait(Func<bool> ready, string label, float seconds = 4)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!failed && !ready() && Time.realtimeSinceStartup < end) yield return null;
            Check(ready(), label);
        }
        private IEnumerator Point(Vector2 position, bool left = false, bool right = false)
        {
            pointer = position;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position,
                buttons = (ushort)((left ? 1 : 0) | (right ? 2 : 0)) });
            yield return null;
            yield return null;
        }
        private IEnumerator Click(Vector2 position, bool right = false)
        {
            yield return Point(position);
            yield return Point(position, !right, right);
            yield return Point(position);
        }
        private IEnumerator Keypress(params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }
        private Vector2 ScreenPoint(Vector2 position)
        {
            Camera camera = Camera.allCameras.OrderByDescending(c => c.depth).First();
            return camera.WorldToScreenPoint(new Vector3(position.x, 0, position.y));
        }
        private IEnumerator Capture(string name, int width, int height, Vector2? aim = null)
        {
            Screen.SetResolution(width, height, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(.6f);
            if (aim.HasValue)
            {
                yield return Point(ScreenPoint(aim.Value));
                yield return new WaitForSecondsRealtime(.2f);
            }
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(directory, name + "-" + width + ".png"));
            yield return new WaitForSecondsRealtime(.3f);
        }
        public IEnumerator Planning()
        {
            source = UnityEngine.Object.FindAnyObjectByType<NetworkCombatSource>();
            IsolateInput();
            mouse = InputSystem.AddDevice<Mouse>("TacticalReviewMouse");
            keyboard = InputSystem.AddDevice<Keyboard>("TacticalReviewKeyboard");
            source.Controls.devices = new InputDevice[] { mouse, keyboard };
            EventSystem.current.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().actionsAsset.devices = new InputDevice[] { mouse, keyboard };
            try
            {
                Directory.CreateDirectory(directory);
                yield return new WaitForSecondsRealtime(.4f);
                Check(source != null && source.Reserves.Count > 0, "planning has pending reserves in real HUD");
                if (failed) yield break;
                yield return Capture("planning", 2560, 1440);
                yield return Capture("planning", 1280, 720);
                Button button = GameObject.Find("Quân chờ đặt").GetComponentsInChildren<Button>()
                    .First(b => b.gameObject.activeInHierarchy);
                Vector2 screen = RectTransformUtility.WorldToScreenPoint(null,
                    ((RectTransform)button.transform).TransformPoint(((RectTransform)button.transform).rect.center));
                var results = new System.Collections.Generic.List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screen }, results);
                Check(results.Any(r => r.gameObject.GetComponentInParent<Button>() == button), "reserve button receives real UI raycast");
                yield return Click(screen);
                yield return Wait(() => source.SelectedReserve > 0, "left click selects reserve button");
                if (failed) yield break;
                int reserve = source.SelectedReserve;
                Vector2 home = source.Board.Bases.First(b => b.Slot.Value == source.LocalSlot).Position;
                // Click-through prevention: right click the same HUD surface must not place the reserve.
                yield return Click(screen, true);
                Check(source.Board.Squad(new UnitId(reserve)) == null, "right click over UI cannot place a squad");
                yield return Keypress(Key.F);
                yield return new WaitForSecondsRealtime(.3f);
                Vector2 spot = Enumerable.Range(0, 36).Select(i => home + new Vector2(Mathf.Cos(i * Mathf.PI / 18), Mathf.Sin(i * Mathf.PI / 18)) * 2.5f)
                    .First(p => source.Board.Map.IsWalkable(p) && source.Board.Squads.All(s => Vector2.Distance(s.Position, p) > 1.3f));
                Debug.Log($"[Saban Tactical UI] placing reserve={reserve} point={spot} screen={ScreenPoint(spot)}");
                yield return Click(ScreenPoint(spot), true);
                Debug.Log($"[Saban Tactical UI] placement hint={source.AimHint} reply={source.LastReply}");
                yield return Capture("planning-click", 1280, 720);
                yield return Wait(() => source.Board.Squad(new UnitId(reserve)) != null, "right click ground deploys selected reserve through RPC");
                yield return Capture("planning-placed", 1280, 720);
                CombatCamera rig = Camera.allCameras.OrderByDescending(c => c.depth).First().GetComponent<CombatCamera>();
                for (int i = 0; i < source.Board.Map.Bases.Count; i++)
                {
                    rig.Look(source.Board.Map.Bases[i], 38);
                    yield return Capture("camera-base-" + (i + 1), 1280, 720);
                }
                yield return Keypress(Key.F);
            }
            finally { Cleanup(); }
        }

        public IEnumerator Battle()
        {
            IsolateInput();
            mouse = InputSystem.AddDevice<Mouse>("TacticalReviewMouse");
            keyboard = InputSystem.AddDevice<Keyboard>("TacticalReviewKeyboard");
            source.Controls.devices = new InputDevice[] { mouse, keyboard };
            EventSystem.current.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().actionsAsset.devices = new InputDevice[] { mouse, keyboard };
            try
            {
                yield return Keypress(Key.Q);
                int owned = source.Board.Squads.Count(s => s.Owner.Value == source.LocalSlot && s.IsActive);
                Check(source.Selected.Count == owned, "Q selects every own squad");
                yield return Keypress(Key.LeftCtrl, Key.Digit1);
                yield return Click(ScreenPoint(new Vector2(28, 18)));
                yield return Keypress(Key.Digit1);
                Check(source.Selected.Count == owned, "Ctrl+1 / 1 recalls the full owned group");
                yield return Keypress(Key.F);
                yield return new WaitForSecondsRealtime(.3f);
                Camera camera = Camera.allCameras.OrderByDescending(c => c.depth).First();
                Vector3 before = camera.transform.position;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
                yield return new WaitForSecondsRealtime(.25f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                Check(Vector3.Distance(before, camera.transform.position) > .5f, "D pans tactical camera in Battle");
                yield return Keypress(Key.F);
                before = camera.transform.position;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(Screen.width / 2f, Screen.height / 2f), scroll = new Vector2(0, 120) });
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(Screen.width / 2f, Screen.height / 2f) });
                Check(Vector3.Distance(before, camera.transform.position) > .5f, "wheel zooms tactical camera");
                yield return Keypress(Key.F);
                // A box wholly outside HUD covers our local formation.
                var points = source.Selected.Select(s => ScreenPoint(s.Position)).ToArray();
                Vector2 min = points.Aggregate(Vector2.Min) - Vector2.one * 22;
                Vector2 max = points.Aggregate(Vector2.Max) + Vector2.one * 22;
                yield return Point(min);
                yield return Point(min, true);
                yield return Point(max, true);
                yield return Point(max);
                Check(source.Selected.Count > 0 && source.Selected.All(s => s.Owner.Value == source.LocalSlot), "drag box selects only own force");
                yield return Keypress(Key.Q);
                yield return new WaitForSecondsRealtime(2.2f);
                CombatSquad lead = source.Selected.First();
                Vector2 moveTo = lead.Position + new Vector2(0, lead.Position.y > 18 ? -3 : 3);
                var startPositions = source.Selected.ToDictionary(s => s.Id, s => s.Position);
                yield return Click(ScreenPoint(moveTo), true);
                yield return Wait(() => source.Selected.All(s => Vector2.Distance(startPositions[s.Id], s.Position) > .05f),
                    "right click moves every selected squad through RPC");
                yield return new WaitForSecondsRealtime(2.2f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift));
                yield return null;
                yield return Click(ScreenPoint(moveTo + Vector2.right * 2), true);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return new WaitForSecondsRealtime(.3f);
                yield return Wait(() => source.LastReply == OrderResult.Accepted,
                    "Shift right click sends an accepted queued move for the selected force");
                yield return new WaitForSecondsRealtime(2.2f);
                yield return Keypress(Key.H);
                yield return Wait(() => source.Selected.All(s => s.Order == SquadOrder.Hold), "H holds the entire selection");
                yield return new WaitForSecondsRealtime(2.2f);
                yield return Keypress(Key.R);
                yield return Wait(() => source.Selected.Any(s => s.Order == SquadOrder.Retreat), "R retreats without teleporting");
                yield return new WaitForSecondsRealtime(2.2f);
                lead = source.Selected.First();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.G));
                yield return null;
                yield return Click(ScreenPoint(lead.Position), true);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return Wait(() => source.Selected.Where(s => !s.Id.Equals(lead.Id)).All(s => s.Order == SquadOrder.Escort),
                    "G right click escorts only a friendly target");
                yield return new WaitForSecondsRealtime(2.2f);
                yield return Keypress(Key.M);
                yield return Wait(() => source.Selected.All(s => s.Order == SquadOrder.Ambush), "M stance reaches host and returns in snapshot");
                yield return Capture("battle-input", 2560, 1440);
                yield return Capture("battle-input", 1280, 720);
                Debug.Log("[Saban Tactical UI] review finished");
            }
            finally { Cleanup(); }
        }
        public IEnumerator SixAtBridge()
        {
            IsolateInput();
            mouse = InputSystem.AddDevice<Mouse>("TacticalReviewMouse");
            keyboard = InputSystem.AddDevice<Keyboard>("TacticalReviewKeyboard");
            source.Controls.devices = new InputDevice[] { mouse, keyboard };
            EventSystem.current.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().actionsAsset.devices = new InputDevice[] { mouse, keyboard };
            var replies = new System.Collections.Generic.List<OrderResult>();
            bootstrap.Combat.ReplyReceived += replies.Add;
            try
            {
                yield return Keypress(Key.Q);
                Check(source.Selected.Count == 6, "targeted round2 Q selects max force of six real owned squads");
                if (failed) yield break;
                CombatCamera rig = Camera.allCameras.OrderByDescending(c => c.depth).First().GetComponent<CombatCamera>();
                Vector2 cursor = new Vector2(28, 27);
                rig.Look(cursor, 35);
                yield return new WaitForSecondsRealtime(.3f);
                yield return Point(ScreenPoint(cursor));
                yield return new WaitForSecondsRealtime(.3f);
                var routes = source.GetComponentsInChildren<LineRenderer>().Where(l => l.enabled && l.name.StartsWith("Group route ")).OrderBy(l => l.name).ToArray();
                Check(routes.Length == 6, "bridge preview renders all six real routes");
                if (failed) yield break;
                Vector2[] endpoints = routes.Select(l => { Vector3 p = l.GetPosition(l.positionCount-1); return new Vector2(p.x,p.z); }).ToArray();
                Check(endpoints.All(source.Board.Map.IsWalkable), "bridge preview has no blocked formation endpoint");
                Check(!source.AimHint.Contains("Bị chặn"), "six reachable squads do not conceal a partial failure");
                yield return Capture("six-bridge-preview", 2560, 1440, cursor);
                yield return Capture("six-bridge-preview", 1280, 720, cursor);
                yield return Point(ScreenPoint(cursor));
                // Freeze the exact displayed endpoints at the current resolution, in selection order.
                endpoints = routes.Select(l => { Vector3 p = l.GetPosition(l.positionCount-1); return new Vector2(p.x,p.z); }).ToArray();
                var shownTargets = source.Selected.Select((s,i)=>new { s.Id, Point=endpoints[i] }).ToDictionary(x=>x.Id,x=>x.Point);
                var starts = source.Selected.ToDictionary(s=>s.Id,s=>s.Position);
                replies.Clear();
                yield return Click(ScreenPoint(cursor), true);
                yield return Wait(() => replies.Count >= 6, "bridge group sends six RPC replies", 5);
                Check(replies.Count == 6 && replies.All(r=>r==OrderResult.Accepted), "all six bridge commands accepted by host");
                Check(source.Selected.All(s=>Vector2.Distance(shownTargets[s.Id],bootstrap.Combat.Field.Squad(s.Id).Destination)<.06f),
                    "host destinations equal the rendered group preview endpoints");
                yield return Wait(() => source.Selected.All(s=>Vector2.Distance(s.Position,starts[s.Id])>.05f), "all six bridge squads move through authoritative snapshots", 5);
                yield return Capture("six-bridge-moving", 1280, 720);
            }
            finally
            {
                bootstrap.Combat.ReplyReceived -= replies.Add;
                Cleanup();
            }
        }

        private void Cleanup()
        {
            source.Controls.devices = null;
            EventSystem.current.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().actionsAsset.devices = null;
            if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            foreach (InputDevice device in muted) if (device.added) InputSystem.EnableDevice(device);
            muted.Clear();
        }
    }
}
