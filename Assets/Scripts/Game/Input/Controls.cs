using System.Linq;
using Okey.Core;
using Okey.Core.Bot;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

namespace Okey.Game
{
    public sealed class Controls
    {
        readonly Bootstrap app;
        Vector2 look = new(0, -32);
        float sendAt;
        bool looking, usingProp;
        PropState fallback = PropState.TeaHand;
        public Controls(Bootstrap app) => this.app = app;

        public void Tick(Snapshot v)
        {
            var k = Keyboard.current;
            var m = Mouse.current;
            if (k == null || m == null) return;
            var net = app.link;
            if (k.escapeKey.wasPressedThisFrame) { app.Leave(); return; }
            if (k.kKey.wasPressedThisFrame && v.phase == Phase.HandEnd) net.Send(Intent.ConfirmEnd);
            bool rotate = k.altKey.isPressed || m.middleButton.isPressed;
            if (rotate != looking)
            {
                looking = rotate;
                Cursor.lockState = rotate ? CursorLockMode.Locked : CursorLockMode.None;
            }
            if (rotate)
            {
                var d = m.delta.ReadValue() * app.settings.sensitivity;
                look.x = Mathf.Clamp(look.x + d.x, -100, 100);
                look.y = Mathf.Clamp(look.y + d.y, -75, 30);
            }
            if (k.spaceKey.wasPressedThisFrame) look = new Vector2(0, -32);
            var hit = app.board.Point(look, m.position.ReadValue(), out var aim);
            if (Time.time >= sendAt) { sendAt = Time.time + .1f; net.LookRpc(look, aim); }

            var chair = v.chairs[v.me];
            if (chair.prop == PropState.Rest) usingProp = false;
            if (k.eKey.wasPressedThisFrame)
            {
                usingProp = false;
                var pick = PropState.Rest;
                if (chair.prop == PropState.Rest)
                {
                    pick = app.board.LookedAtProp() ?? fallback;
                    fallback = pick == PropState.TeaHand ? PropState.CigaretteHand : PropState.TeaHand;
                }
                net.Send(Intent.Prop, (int)pick);
            }
            else if (chair.prop != PropState.Rest && usingProp != k.bKey.isPressed)
            {
                usingProp = k.bKey.isPressed;
                var pose = chair.prop is PropState.TeaHand or PropState.TeaMouth
                    ? (usingProp ? PropState.TeaMouth : PropState.TeaHand)
                    : (usingProp ? PropState.CigaretteMouth : PropState.CigaretteHand);
                net.Send(Intent.Prop, (int)pose);
            }
            if (rotate || !hit || EventSystem.current.IsPointerOverGameObject()) return;
            if (!m.leftButton.wasPressedThisFrame && !m.rightButton.wasPressedThisFrame) return;
            int x = hit.index;
            var selected = Enumerable.Range(0, 30).Where(j => (chair.selected & (1 << j)) != 0)
                .Select(j => v.rack[j]).ToList();
            if (m.leftButton.wasPressedThisFrame)
            {
                if (hit.spot == Spot.Stack) net.Send(Intent.DrawStack);
                if (hit.spot == Spot.Pile && x == (v.me + 3) % 4) net.Send(Intent.TakeDiscard);
                if (hit.spot != Spot.Slot || v.rack[x] < 0) return;
                int id = v.rack[x];
                if (k.ctrlKey.isPressed)
                {
                    if (!selected.Remove(id)) selected.Add(id);
                    net.Send(Intent.Select, ids: selected.ToArray());
                }
                else net.Send(v.held == id ? Intent.Drop : Intent.Pick, id);
            }
            if (!m.rightButton.wasPressedThisFrame) return;
            if (hit.spot == Spot.Slot)
            {
                if (selected.Count == 0 && v.held >= 0) selected.Add(v.held);
                if (selected.Count > 0) net.Send(Intent.MoveRack, x, selected.ToArray());
            }
            else if (hit.spot == Spot.Pile && x == v.me) net.Send(Intent.Discard);
            else if (hit.spot == Spot.Meld && v.held >= 0)
                net.Send(k.shiftKey.isPressed ? Intent.Swap : Intent.Meld, x);
            else if (selected.Count > 0 && (hit.spot == Spot.Center || hit.spot == Spot.Stack || hit.spot == Spot.Meld))
                net.Send(Intent.OpenMelds, groups: Split(selected.ToArray(), v));
        }

        // Account for every selected tile, including invalid leftovers in free mode.
        static Group[] Split(int[] ids, Snapshot v)
        {
            var hand = ids.Select(i => new Tile(i)).ToArray();
            var plan = HandPlanner.PlanHand(hand, v.Wild);
            var pairs = HandPlanner.BestPairs(hand, v.Wild);
            int[][] sets = pairs.Length * 2 == ids.Length &&
                (v.chairs[v.me].opening == Opening.Pairs || pairs.Length == 5 || plan.Groups.Sum(g => g.Length) < ids.Length)
                ? pairs : plan.Groups;
            var rest = ids.Except(sets.SelectMany(g => g)).ToArray();
            if (rest.Length > 0) sets = sets.Append(rest).ToArray();
            return sets.Select(g => new Group { ids = g }).ToArray();
        }
    }
}
