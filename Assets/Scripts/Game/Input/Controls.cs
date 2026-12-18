using System.Linq;
using Okey.Core;
using Okey.Core.Bot;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Okey.Game
{
    public sealed class Controls
    {
        readonly Bootstrap app;
        const float MaxYaw = 110, Down = -80, Up = 35;
        static readonly Vector2 Forward = new(0, -32);
        Vector2 look = Forward, target = Forward;
        float sendAt;
        bool usingProp;
        public Controls(Bootstrap app) => this.app = app;

        internal static Vector2 ClampLook(Vector2 angles) => new(
            Mathf.Clamp(angles.x, -MaxYaw, MaxYaw), Mathf.Clamp(angles.y, Down, Up));

        public void Tick(Snapshot v, bool playing)
        {
            var k = Keyboard.current;
            var m = Mouse.current;
            if (k == null || m == null) return;
            var net = app.link;
            if (k.kKey.wasPressedThisFrame && v.phase == Phase.HandEnd) net.Send(Intent.ConfirmEnd);
            var chair = v.chairs[v.me];
            if (chair.prop == PropState.Rest) usingProp = false;
            if (!playing)
            {
                target = look;
                if (usingProp) Use(chair.prop, false);
                return;
            }
            target = ClampLook(target + m.delta.ReadValue() * app.settings.sensitivity);
            look = Vector2.Lerp(look, target, 1 - Mathf.Exp(-32 * Time.unscaledDeltaTime));
            if (k.spaceKey.wasPressedThisFrame) look = target = Forward;
            var hit = app.board.Point(look, out var aim, out var prop);
            if (Time.time >= sendAt) { sendAt = Time.time + .1f; net.LookRpc(look, aim); }

            if (k.eKey.wasPressedThisFrame)
            {
                usingProp = false;
                if (chair.prop != PropState.Rest) net.Send(Intent.Prop, (int)PropState.Rest);
                else if (prop.HasValue) net.Send(Intent.Prop, (int)prop.Value);
            }
            else if (chair.prop != PropState.Rest && usingProp != k.bKey.isPressed)
                Use(chair.prop, k.bKey.isPressed);
            if (!hit) return;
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

        void Use(PropState prop, bool pressed)
        {
            usingProp = pressed;
            var pose = prop is PropState.TeaHand or PropState.TeaMouth
                ? (pressed ? PropState.TeaMouth : PropState.TeaHand)
                : (pressed ? PropState.CigaretteMouth : PropState.CigaretteHand);
            app.link.Send(Intent.Prop, (int)pose);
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
