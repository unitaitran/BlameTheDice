using System.Collections.Generic;
using System.Linq;
using Saban.Combat;
using Saban.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Saban.Networking
{
    public sealed partial class NetworkCombatSource
    {
        private readonly List<CombatReserve> reserves = new List<CombatReserve>();
        private readonly Dictionary<int, UnitId[]> groups = new Dictionary<int, UnitId[]>();
        private readonly List<LineRenderer> groupRoutes = new List<LineRenderer>();
        private readonly List<LineRenderer> groupMarkers = new List<LineRenderer>();
        private CombatCamera rig;
        private int selectedReserve;
        private Vector2 dragOrigin;
        private bool dragging;
        private LineRenderer waypoint, dragBox;
        private double nextPreview;
        private string aimHint = string.Empty;
        private static readonly Color Good = new Color(.34f, .9f, .48f);
        private static readonly Color Caution = new Color(1, .68f, .2f);
        private static readonly Color Bad = new Color(1, .34f, .24f);

        public override IReadOnlyList<CombatReserve> Reserves => reserves;
        public override int SelectedReserve => selectedReserve;
        public override string AimHint => aimHint;

        public override void SelectReserve(int id)
        {
            if (Phase == MatchPhase.Planning && reserves.Any(r => r.Id == id))
            {
                selectedReserve = id;
                nextPreview = 0;
            }
        }

        public override void AmbushSelection() => SendStance(SquadOrder.Ambush);
        public override void HoldSelection() => SendStance(SquadOrder.Hold);
        public override void RetreatSelection() => SendStance(SquadOrder.Retreat);

        private void SendStance(SquadOrder order)
        {
            if (Phase != MatchPhase.Battle || Remaining <= 0)
                return;
            foreach (CombatSquad squad in selected)
                state.SendOrder(Round, squad.Id, order, Vector2.zero);
        }

        private void RefreshReserves()
        {
            reserves.Clear();
            DraftNetSnapshot store = bootstrap.Draft.Latest;
            if (Phase != MatchPhase.Planning || store.Round != Round || store.Owner == null)
            {
                selectedReserve = 0;
                return;
            }

            for (int index = 0; index < store.Owner.Length; index++)
            {
                int unit = index + 1;
                if (store.Owner[index] == LocalSlot && store.State[index] == (byte)UnitState.PendingDeployment &&
                    board.Squad(new UnitId(unit)) == null)
                    reserves.Add(new CombatReserve(unit, (UnitKind)store.Kind[index]));
            }

            if (!reserves.Any(r => r.Id == selectedReserve))
                selectedReserve = 0;
        }

        private void ReadTacticalInput()
        {
            if (view == null)
                return;

            bool planning = Phase == MatchPhase.Planning;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.fKey.wasPressedThisFrame)
                    FocusSelection();
                if (!planning)
                {
                    ReadGroups(keyboard);
                    if (keyboard.mKey.wasPressedThisFrame)
                        AmbushSelection();
                }
            }

            if (!planning && input.FindAction("SelectAll").WasPressedThisFrame())
                SetSelection(board.Squads.Where(IsMine), false);

            Vector2 pointer = input.FindAction("Point").ReadValue<Vector2>();
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool hasGround = TryGround(pointer, out Vector2 ground);
            if (planning)
            {
                if (selectedReserve != 0 && !overUi && hasGround)
                {
                    PreviewDeployment(ground);
                    if (input.FindAction("Command").WasPressedThisFrame())
                    {
                        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-saban-tactical-ui") >= 0)
                            Debug.Log($"[Saban Tactical UI] input point={pointer} ground={ground} reserve={selectedReserve}");
                        state.SendPlacement(Round, new UnitId(selectedReserve), ground);
                    }
                }
                else ClearAim();
                return;
            }

            var selectAction = input.FindAction("Select");
            if (selectAction.WasPressedThisFrame() && !overUi)
            {
                dragging = true;
                dragOrigin = pointer;
            }

            if (dragging)
            {
                DrawDragBox(pointer);
                if (selectAction.WasReleasedThisFrame() || !selectAction.IsPressed())
                {
                    dragging = false;
                    if (!overUi && hasGround)
                        FinishSelection(pointer, ground, keyboard?.shiftKey.isPressed ?? false);
                }
            }

            if (!dragging && dragBox != null)
                dragBox.enabled = false;

            if (!overUi && hasGround && selected.Count > 0 && !dragging)
                AimOrders(ground, keyboard);
            else
                HidePreview();

            if (input.FindAction("Hold").WasPressedThisFrame())
                HoldSelection();
            if (input.FindAction("Retreat").WasPressedThisFrame())
                RetreatSelection();
        }

        private void AimOrders(Vector2 ground, Keyboard keyboard)
        {
            bool escort = keyboard?.gKey.isPressed ?? false;
            CombatSquad target = Pick(ground, escort);
            SquadOrder order = escort ? SquadOrder.Escort : target != null ? SquadOrder.Attack : SquadOrder.Move;
            Vector2 destination = target?.Position ?? ground;
            bool send = input.FindAction("Command").WasPressedThisFrame();
            if (!send && Time.unscaledTimeAsDouble < nextPreview)
                return;
            nextPreview = Time.unscaledTimeAsDouble + .1;
            CombatSquad[] units = selected.Where(s => target == null || !s.Id.Equals(target.Id)).ToArray();
            MapRect? hazard = MapStatus.Corridor > 0 && MapStatus.Stage is StrikeStage.Forecast or StrikeStage.Warning
                ? DienBienLayout.Corridors[MapStatus.Corridor - 1] : (MapRect?)null;
            TacticalMovePlan plan = TacticalMovePlan.Build(board.Map, units, destination, order == SquadOrder.Move, hazard);
            ShowRoutes(units, plan, destination, escort && target == null);
            if (!send || (escort && target == null))
                return;
            bool queue = keyboard?.shiftKey.isPressed ?? false;
            for (int index = 0; index < units.Length; index++)
            {
                if (plan.Paths[index].Count == 0)
                    continue;
                state.SendOrder(Round, units[index].Id, order, plan.Targets[index], target?.Id, queue);
            }
        }

        private void ReadGroups(Keyboard keyboard)
        {
            for (int i = 0; i < 6; i++)
            {
                if (!keyboard[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame)
                    continue;

                if (keyboard.ctrlKey.isPressed)
                    groups[i] = selected.Where(IsMine).Select(s => s.Id).ToArray();
                else if (groups.TryGetValue(i, out UnitId[] ids))
                    SetSelection(ids.Select(board.Squad).Where(IsMine), false);
            }
        }

        public static IEnumerable<CombatSquad> FilterSelection(IEnumerable<CombatSquad> units, int slot) =>
            units.Where(s => s != null && s.IsActive && s.Owner.Value == slot).Distinct();

        private bool IsMine(CombatSquad squad) => squad != null && squad.IsActive && squad.Owner.Value == LocalSlot;

        private void SetSelection(IEnumerable<CombatSquad> units, bool appendToSelection)
        {
            if (!appendToSelection)
                selected.Clear();

            foreach (CombatSquad unit in FilterSelection(units, LocalSlot))
                if (IsMine(unit) && !selected.Contains(unit))
                    selected.Add(unit);
        }

        private void FinishSelection(Vector2 pointer, Vector2 ground, bool appendToSelection)
        {
            if ((dragOrigin - pointer).sqrMagnitude < 10 * 10)
            {
                SetSelection(new[] { Pick(ground, true) }, appendToSelection);
                return;
            }

            Vector2 min = Vector2.Min(pointer, dragOrigin), max = Vector2.Max(pointer, dragOrigin);
            var box = Rect.MinMaxRect(min.x, min.y, max.x + .01f, max.y + .01f);
            SetSelection(board.Squads.Where(s => IsMine(s) && box.Contains(view.WorldToScreenPoint(ToWorld(s.Position)))), appendToSelection);
        }

        private void FocusSelection()
        {
            if (selected.Count == 0)
            {
                BaseState home = board.Bases.FirstOrDefault(b => b.Slot.Value == LocalSlot);
                if (home != null)
                    rig.Look(home.Position, 35);
            }
            else
            {
                Vector2 centre = Vector2.zero;
                foreach (CombatSquad squad in selected)
                    centre += squad.Position;
                rig.Look(centre / selected.Count, 30);
            }
        }

        private void PreviewDeployment(Vector2 ground)
        {
            BaseState home = board.Bases.FirstOrDefault(b => b.Slot.Value == LocalSlot);
            bool legal = home != null && Vector2.Distance(home.Position, ground) <= board.Rules.BaseRadius &&
                board.Map.IsWalkable(ground) && board.Squads.All(s => Vector2.Distance(s.Position, ground) >= 2 * board.Rules.SquadRadius);
            SetWaypoint(ground, legal ? Good : Bad);
            aimHint = legal ? "Có thể đặt quân" : "Chọn chỗ trống trong căn cứ của bạn";
        }

        private void ShowRoutes(CombatSquad[] units, TacticalMovePlan plan, Vector2 end, bool escortWithoutTarget)
        {
            Color color = escortWithoutTarget || plan.Blocked > 0 ? Bad : plan.Hazard ? Caution : Good;
            SetWaypoint(end, color);
            for (int i = 0; i < units.Length; i++)
            {
                if (groupRoutes.Count <= i)
                {
                    groupRoutes.Add(CombatLook.NewLine("Group route " + i, boardRoot.transform, color, .1f));
                    groupMarkers.Add(CombatLook.NewLine("Group target " + i, boardRoot.transform, color, .1f, true));
                }
                LineRenderer route = groupRoutes[i], marker = groupMarkers[i];
                List<Vector2> path = plan.Paths[i];
                route.enabled = !escortWithoutTarget && path.Count > 0;
                marker.enabled = !escortWithoutTarget;
                Tint(route, color);
                Tint(marker, path.Count == 0 ? Bad : color);
                CombatLook.Circle(marker, plan.Targets[i], .4f, .21f, 1, 20);
                route.positionCount = path.Count + 1;
                route.SetPosition(0, ToWorld(units[i].Position));
                for (int point = 0; point < path.Count; point++)
                    route.SetPosition(point + 1, ToWorld(path[point]));
            }
            for (int i = units.Length; i < groupRoutes.Count; i++)
            {
                groupRoutes[i].enabled = groupMarkers[i].enabled = false;
            }
            aimHint = escortWithoutTarget ? "Chọn một tổ cùng phe để hộ tống" :
                plan.Blocked > 0 ? $"Bị chặn: {plan.Blocked}/{units.Length} tổ không nhận lệnh" :
                plan.Hazard ? "Qua vùng bom · tiếp tục không bảo đảm an toàn" : string.Empty;
        }

        private void SetWaypoint(Vector2 point, Color color)
        {
            if (waypoint == null)
                waypoint = CombatLook.NewLine("Command marker", boardRoot.transform, color, .15f, true);
            Tint(waypoint, color);
            waypoint.enabled = true;
            CombatLook.Circle(waypoint, point, .62f, .21f, 1, 20);
        }

        private void DrawDragBox(Vector2 pointer)
        {
            if ((dragOrigin - pointer).sqrMagnitude < 10 * 10)
                return;
            if (dragBox == null)
                dragBox = CombatLook.NewLine("Squad selection", boardRoot.transform, Caution, .09f, true);
            Vector2 min = Vector2.Min(pointer, dragOrigin), max = Vector2.Max(pointer, dragOrigin);
            Vector2[] corners = { min, new Vector2(max.x, min.y), max, new Vector2(min.x, max.y) };
            dragBox.positionCount = 4;
            for (int i = 0; i < corners.Length; i++)
            {
                if (!TryGround(corners[i], out Vector2 ground))
                {
                    dragBox.enabled = false;
                    return;
                }
                dragBox.SetPosition(i, ToWorld(ground));
            }
            dragBox.enabled = true;
        }

        private bool TryGround(Vector2 pointer, out Vector2 point)
        {
            var plane = new Plane(Vector3.up, Vector3.zero);
            Ray ray = view.ScreenPointToRay(pointer);
            if (plane.Raycast(ray, out float distance))
            {
                Vector3 location = ray.GetPoint(distance);
                point = new Vector2(location.x, location.z);
                return true;
            }
            point = default;
            return false;
        }

        private void ClearAim()
        {
            dragging = false;
            if (dragBox != null) dragBox.enabled = false;
            HidePreview();
        }

        private void HidePreview()
        {
            if (waypoint != null) waypoint.enabled = false;
            foreach (LineRenderer route in groupRoutes) route.enabled = false;
            foreach (LineRenderer marker in groupMarkers) marker.enabled = false;
            aimHint = string.Empty;
        }

        private static Vector3 ToWorld(Vector2 point) => new Vector3(point.x, .2f, point.y);
        private static void Tint(LineRenderer line, Color color) => line.startColor = line.endColor = color;
    }
}
