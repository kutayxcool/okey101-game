using System;
using System.Collections.Generic;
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
        const float MaxYaw = 128, Down = -80, Up = 35;
        static readonly Vector2 Forward = new(0, -32);
        Vector2 look = Forward, target = Forward;
        const float FlipHoldSeconds = 2f;
        float sendAt, pendingAt, holdStart, radioSyncAt;
        Action pendingGrab, holdReleaseAction;
        int holdTileId = -1;
        bool usingProp, holdTriggered;
        int movingMeld = -1;
        int placeRotation;
        Spot? activeRadioKnob, hoveredRadioKnob;

        public bool TopDown { get; private set; }
        public bool EmoteOpen { get; private set; }
        public bool RadioOpen { get; private set; }
        public bool MovingMeld => movingMeld >= 0;
        public Spot? ActiveRadioKnob => activeRadioKnob;
        public Spot? HoveredRadioKnob => hoveredRadioKnob;
        public float FlipProgress => holdTileId >= 0 && !holdTriggered
            ? Mathf.Clamp01((Time.time - holdStart - .22f) / (FlipHoldSeconds - .22f))
            : 0f;

        public Controls(Bootstrap app) => this.app = app;

        internal static Vector2 ClampLook(Vector2 angles) => new(
            Mathf.Clamp(angles.x, -MaxYaw, MaxYaw), Mathf.Clamp(angles.y, Down, Up));

        void SyncCursor()
        {
            if (Application.isBatchMode) return;
            bool free = TopDown || EmoteOpen || RadioOpen;
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
        }

        public void SetRadioOpen(bool open)
        {
            if (RadioOpen == open) return;
            RadioOpen = open;
            if (open && EmoteOpen) EmoteOpen = false;
            SyncCursor();
        }

        public void SetTopDown(bool active)
        {
            if (TopDown == active) return;
            TopDown = active;
            if (!active)
            {
                movingMeld = -1;
                placeRotation = 0;
                app.board?.HidePreview();
            }
            if (app.board != null) app.board.TopDown = active;
            SyncCursor();
        }

        public void CloseEmote()
        {
            if (!EmoteOpen) return;
            EmoteOpen = false;
            SyncCursor();
        }

        void QueueGrab(Vector3 worldPos, Action sendAction)
        {
            if (pendingGrab != null) return;
            var roomPos = app.board.RoomRoot.InverseTransformPoint(worldPos);
            var seatPos = app.board.MySeat.InverseTransformPoint(worldPos);
            float dist = Vector3.Distance(new Vector3(.35f, 1.15f, -1.65f), seatPos);
            float delay = Mathf.Clamp(.22f + dist * .08f, .24f, .44f);
            app.link.Send(Intent.Reach, x: roomPos.x, z: roomPos.z);
            pendingGrab = sendAction;
            pendingAt = Time.time + delay;
        }

        public void Tick(Snapshot v, bool playing)
        {
            var k = Keyboard.current;
            var m = Mouse.current;
            if (k == null || m == null) return;
            var net = app.link;

            if (pendingGrab != null && Time.time >= pendingAt)
            {
                var action = pendingGrab;
                pendingGrab = null;
                action();
            }

            if (k.kKey.wasPressedThisFrame && v.phase == Phase.HandEnd) net.Send(Intent.ConfirmEnd);
            var chair = v.chairs[v.me];
            if (chair.prop == PropState.Rest) usingProp = false;
            if (movingMeld >= v.table.Length) movingMeld = -1;

            if (!playing)
            {
                target = look;
                app.board.Zooming = false;
                app.board.HidePreview();
                pendingGrab = null;
                holdTileId = -1;
                holdReleaseAction = null;
                holdTriggered = false;
                movingMeld = -1;
                placeRotation = 0;
                activeRadioKnob = hoveredRadioKnob = null;
                if (EmoteOpen) CloseEmote();
                if (RadioOpen) SetRadioOpen(false);
                if (TopDown) SetTopDown(false);
                if (usingProp) Use(chair.prop, false);
                return;
            }

            // Radio quick hotkeys (Seat 0 sits next to the radio): Y opens panel, M switches channel, -/+ adjusts volume.
            if (k.yKey.wasPressedThisFrame)
            {
                if (v.me != 0) app.Toast("Radyo 1. oyuncunun yanında; şarkıyı o değiştirir.");
                else SetRadioOpen(!RadioOpen);
                return;
            }
            if (v.me == 0 && k.mKey.wasPressedThisFrame && app.board?.Radio != null)
            {
                app.board.Radio.NextChannel();
                SyncRadio(net);
                app.Toast($"Radyo: {app.board.Radio.CurrentName} ({app.board.Radio.CurrentFreq})");
            }
            if (v.me == 0 && (k.nKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame) && app.board?.Radio != null)
            {
                if (app.board.Radio.SeekForward(60f))
                {
                    SyncRadio(net, seek: true);
                    app.Toast($"Radyo +1 dk ileri sarıldı ({app.board.Radio.CurrentTimeText})");
                }
                else
                {
                    app.Toast("Önce radyodan bir kanal aç!");
                }
            }
            if (v.me == 0 && (k.minusKey.wasPressedThisFrame || k.numpadMinusKey.wasPressedThisFrame || k.leftBracketKey.wasPressedThisFrame) && app.board?.Radio != null)
            {
                app.board.Radio.ChangeVolume(-.1f);
                SyncRadio(net);
                app.Toast($"Radyo Sesi: %{Mathf.RoundToInt(app.board.Radio.Volume * 100)}");
            }
            if (v.me == 0 && (k.equalsKey.wasPressedThisFrame || k.numpadPlusKey.wasPressedThisFrame || k.rightBracketKey.wasPressedThisFrame) && app.board?.Radio != null)
            {
                app.board.Radio.ChangeVolume(.1f);
                SyncRadio(net);
                app.Toast($"Radyo Sesi: %{Mathf.RoundToInt(app.board.Radio.Volume * 100)}");
            }
            if (RadioOpen) return;

            // Active physical 3D radio knob turning (hold Left Click on knob and drag mouse left/right!).
            if (activeRadioKnob.HasValue)
            {
                var radio = app.board.Radio;
                if (m.leftButton.isPressed && radio != null)
                {
                    float dx = m.delta.ReadValue().x;
                    bool changed = activeRadioKnob.Value == Spot.RadioVolume
                        ? radio.DragVolume(dx)
                        : radio.DragTune(dx);
                    var knobPos = activeRadioKnob.Value == Spot.RadioVolume ? radio.VolKnobWorld : radio.TuneKnobWorld;
                    var rp = app.board.RoomRoot.InverseTransformPoint(knobPos);
                    if (Time.time >= radioSyncAt)
                    {
                        radioSyncAt = Time.time + .22f;
                        net.Send(Intent.Reach, x: rp.x, z: rp.z);
                        if (changed) SyncRadio(net);
                    }
                    else if (changed && activeRadioKnob.Value == Spot.RadioTune)
                    {
                        SyncRadio(net);
                    }
                }
                else
                {
                    SyncRadio(net);
                    activeRadioKnob = null;
                }
                return;
            }

            // Quick-phrase kahvehane emote wheel (T key).
            if (k.tKey.wasPressedThisFrame)
            {
                EmoteOpen = !EmoteOpen;
                SyncCursor();
            }
            if (EmoteOpen)
            {
                int quick = k.digit1Key.wasPressedThisFrame ? 0 :
                    k.digit2Key.wasPressedThisFrame ? 1 :
                    k.digit3Key.wasPressedThisFrame ? 2 :
                    k.digit4Key.wasPressedThisFrame ? 3 :
                    k.digit5Key.wasPressedThisFrame ? 4 :
                    k.digit6Key.wasPressedThisFrame ? 5 : -1;
                if (quick >= 0) app.SendEmote(quick);
                return;
            }

            if (k.spaceKey.wasPressedThisFrame) SetTopDown(!TopDown);
            bool zooming = k.shiftKey.isPressed;
            app.board.Zooming = zooming;

            if (!TopDown)
            {
                float sens = app.settings.sensitivity * (zooming ? .42f : 1f);
                target = ClampLook(target + m.delta.ReadValue() * sens);
                look = Vector2.Lerp(look, target, 1 - Mathf.Exp(-32 * Time.unscaledDeltaTime));
                if (k.cKey.wasPressedThisFrame) look = target = Forward;
            }

            Vector2? cursor = TopDown ? m.position.ReadValue() : null;
            var hit = app.board.Point(look, cursor, out var aim, out var prop, out var tablePoint);
            hoveredRadioKnob = hit && hit.spot is Spot.RadioVolume or Spot.RadioTune or Spot.RadioSkip ? hit.spot : null;
            if (Time.time >= sendAt) { sendAt = Time.time + .1f; net.LookRpc(look, aim); }

            // Side table props: Tea (drink & spoon clink refill), Cigarette (pack, lighter, Q stub/flick), Rosary (tespih).
            if (!TopDown)
            {
                if (k.qKey.wasPressedThisFrame && chair.prop is PropState.CigaretteHand or PropState.CigaretteMouth or PropState.CigaretteUnlit)
                {
                    usingProp = false;
                    if (app.board.LookingAtAshtray())
                    {
                        net.Send(Intent.StubCigarette);
                    }
                    else
                    {
                        var tgt = app.board.AimRoomTarget();
                        net.Send(Intent.FlickCigarette, value: Mathf.RoundToInt(tgt.y * 100f), x: tgt.x, z: tgt.z);
                    }
                }
                else if (k.rKey.wasPressedThisFrame && chair.prop == PropState.Rest &&
                    prop is PropState.TeaHand or PropState.TeaClink)
                {
                    net.Send(Intent.Prop, (int)PropState.TeaClink);
                }
                else if (k.eKey.wasPressedThisFrame)
                {
                    usingProp = false;
                    if (chair.prop == PropState.CigaretteUnlit && prop == PropState.CigaretteLighting)
                        net.Send(Intent.Prop, (int)PropState.CigaretteLighting);
                    else if (chair.prop != PropState.Rest)
                        net.Send(Intent.Prop, (int)PropState.Rest);
                    else if (prop.HasValue)
                        net.Send(Intent.Prop, (int)prop.Value);
                }
                else if (chair.prop == PropState.CigaretteUnlit && k.bKey.wasPressedThisFrame)
                {
                    app.Toast("Önce sehpadaki çakmağa bakıp E ile sigarayı yak!");
                }
                else if (chair.prop is PropState.TeaHand or PropState.TeaMouth or PropState.CigaretteHand
                    or PropState.CigaretteMouth or PropState.RosaryHand or PropState.RosaryPull
                    && usingProp != k.bKey.isPressed)
                {
                    Use(chair.prop, k.bKey.isPressed);
                }
            }

            var selected = Enumerable.Range(0, 30).Where(j => (chair.selected & (1 << j)) != 0)
                .Select(j => v.rack[j]).ToList();
            int placeCount = movingMeld >= 0 ? v.table[movingMeld].ids.Length
                : (selected.Count > 0 ? selected.Count : (v.held >= 0 ? 1 : 0));

            bool lookingTea = !TopDown && chair.prop == PropState.Rest && prop is PropState.TeaHand or PropState.TeaClink;
            if (k.rKey.wasPressedThisFrame && placeCount > 0 && (TopDown || (v.mode == RuleMode.Free && !lookingTea)))
                placeRotation = (placeRotation + 1) & 3;

            bool onFelt = Mathf.Abs(tablePoint.x) <= 1.22f && Mathf.Abs(tablePoint.z) <= 1.22f;
            bool snapped = false;
            Vector3 placePoint = tablePoint;
            if (placeCount > 0 && onFelt && (TopDown || v.mode == RuleMode.Free))
                placePoint = app.board.SnapTablePoint(tablePoint, placeCount, movingMeld, placeRotation, out snapped);

            bool showGhost = placeCount > 0 && onFelt && (
                (TopDown && (movingMeld >= 0 || !hit || hit.spot == Spot.Center)) ||
                (!TopDown && v.mode == RuleMode.Free && hit && hit.spot == Spot.Center));
            if (showGhost)
                app.board.ShowPreview(placePoint, placeCount, snapped, movingMeld >= 0 ? v.table[movingMeld].owner : v.me, placeRotation);
            else
                app.board.HidePreview();

            // Dedicated F key: place moving meld, open selected tiles, or lay off onto hovered meld.
            if (k.fKey.wasPressedThisFrame)
            {
                if (movingMeld >= 0)
                {
                    net.Send(Intent.MoveMeld, movingMeld, sub: placeRotation, x: placePoint.x, z: placePoint.z);
                    movingMeld = -1;
                    return;
                }
                var toPlace = selected.Count > 0 ? selected.ToArray() : (v.held >= 0 ? new[] { v.held } : null);
                if (toPlace != null)
                {
                    if (hit && hit.spot == Spot.Meld && toPlace.Length == 1)
                    {
                        int left = PreferLeft(hit, v);
                        net.Send(k.altKey.isPressed ? Intent.Swap : Intent.Meld, hit.index,
                            ids: v.held >= 0 ? null : toPlace, sub: left);
                    }
                    else if (TopDown || (hit && hit.spot == Spot.Center))
                    {
                        PlaceAt(toPlace, v, placePoint);
                    }
                    else
                    {
                        SetTopDown(true);
                    }
                }
                return;
            }

            // Track 2-second Left Click hold to flip a tile (e.g. Okey face-down/face-up).
            if (holdTileId >= 0)
            {
                if (m.leftButton.isPressed)
                {
                    if (!holdTriggered && Time.time - holdStart >= FlipHoldSeconds)
                    {
                        net.Send(Intent.FlipTile, holdTileId);
                        holdTriggered = true;
                        holdReleaseAction = null;
                    }
                }
                else
                {
                    if (!holdTriggered) holdReleaseAction?.Invoke();
                    holdTileId = -1;
                    holdReleaseAction = null;
                    holdTriggered = false;
                }
            }

            bool leftClick = m.leftButton.wasPressedThisFrame;
            bool rightClick = m.rightButton.wasPressedThisFrame;
            if (!leftClick && !rightClick) return;

            // Dropping a meld currently being moved in Top-Down view.
            if (TopDown && movingMeld >= 0)
            {
                net.Send(Intent.MoveMeld, movingMeld, sub: placeRotation, x: placePoint.x, z: placePoint.z);
                movingMeld = -1;
                return;
            }

            // In Top-Down view, clicking anywhere on the felt places selected/held tiles even if outside collider edge.
            if (TopDown && !hit)
            {
                if (onFelt)
                {
                    var toPlace = selected.Count > 0 ? selected.ToArray() : (v.held >= 0 ? new[] { v.held } : null);
                    if (toPlace != null) PlaceAt(toPlace, v, placePoint);
                }
                return;
            }

            if (!hit) return;
            int x = hit.index;
            if (TopDown)
            {
                HandleTopDownClick(v, hit, x, selected, placePoint, leftClick, rightClick, k);
                return;
            }

            if (leftClick)
            {
                if (hit.spot is Spot.RadioVolume or Spot.RadioTune or Spot.RadioSkip)
                {
                    if (v.me != 0)
                    {
                        app.Toast("Radyo 1. oyuncunun sağ arkasında; düğmeleri o çevirebilir.");
                    }
                    else if (hit.spot == Spot.RadioSkip)
                    {
                        var rp = app.board.RoomRoot.InverseTransformPoint(hit.transform.position);
                        net.Send(Intent.Reach, x: rp.x, z: rp.z);
                        if (app.board.Radio != null && app.board.Radio.SeekForward(60f))
                        {
                            SyncRadio(net, seek: true);
                            app.Toast($"Radyo +1 dk ileri sarıldı ({app.board.Radio.CurrentTimeText})");
                        }
                        else
                        {
                            app.Toast("Önce radyodan bir kanal aç!");
                        }
                    }
                    else
                    {
                        activeRadioKnob = hit.spot;
                        var rp = app.board.RoomRoot.InverseTransformPoint(hit.transform.position);
                        net.Send(Intent.Reach, x: rp.x, z: rp.z);
                        radioSyncAt = Time.time + .18f;
                    }
                    return;
                }
                if (hit.spot == Spot.Stack)
                {
                    if (v.held >= 0) { app.Toast("Elinde taş varken başka taş alamazsın; önce elindeki taşı bırak."); return; }
                    QueueGrab(hit.transform.position, () => net.Send(Intent.DrawStack));
                }
                else if (hit.spot == Spot.Pile && (x == (v.me + 3) % 4 || v.mode == RuleMode.Free || zooming))
                {
                    if (v.held >= 0) { app.Toast("Elinde taş varken başka taş alamazsın; önce elindeki taşı bırak."); return; }
                    int targetSeat = x, targetSub = hit.subIndex;
                    QueueGrab(hit.transform.position, () => net.Send(Intent.TakeDiscard, seat: targetSeat, sub: targetSub));
                }
                else if (hit.spot == Spot.Meld && v.held < 0 && selected.Count == 0)
                {
                    int targetMeld = x, targetSub = hit.subIndex;
                    if ((uint)targetMeld < v.table.Length && (uint)targetSub < v.table[targetMeld].ids.Length)
                    {
                        int tid = v.table[targetMeld].ids[targetSub];
                        var pos = hit.transform.position;
                        BeginHold(tid, v.mode == RuleMode.Free
                            ? () => QueueGrab(pos, () => net.Send(Intent.TakeFromMeld, targetMeld, sub: targetSub))
                            : null);
                    }
                }
                else if (hit.spot == Spot.Slot && v.rack[x] >= 0)
                {
                    int id = v.rack[x];
                    if (k.ctrlKey.isPressed)
                    {
                        if (!selected.Remove(id)) selected.Add(id);
                        net.Send(Intent.Select, ids: selected.ToArray());
                    }
                    else if (v.held >= 0 && v.held != id)
                    {
                        app.Toast("Elinde taş varken başka taş alamazsın; önce elindeki taşı bırak.");
                    }
                    else
                    {
                        int heldNow = v.held;
                        BeginHold(id, () => net.Send(heldNow == id ? Intent.Drop : Intent.Pick, id));
                    }
                }
            }
            if (!rightClick) return;
            if (hit.spot == Spot.Slot)
            {
                if (selected.Count == 0 && v.held >= 0) selected.Add(v.held);
                if (selected.Count > 0) net.Send(Intent.MoveRack, x, selected.ToArray());
            }
            else if (hit.spot == Spot.Pile && (x == v.me || v.mode == RuleMode.Free))
            {
                net.Send(Intent.Discard, ids: v.held < 0 && selected.Count == 1 ? selected.ToArray() : null, seat: x);
            }
            else if (hit.spot == Spot.Meld && (v.held >= 0 || selected.Count == 1))
            {
                net.Send(k.altKey.isPressed ? Intent.Swap : Intent.Meld, x,
                    ids: v.held >= 0 ? null : selected.ToArray(), sub: PreferLeft(hit, v));
            }
            else if (selected.Count > 0 && (hit.spot == Spot.Center || hit.spot == Spot.Stack || hit.spot == Spot.Meld))
            {
                PlaceAt(selected.ToArray(), v, placePoint);
            }
            else if (v.mode == RuleMode.Free && v.held >= 0 && hit.spot == Spot.Center)
            {
                PlaceAt(new[] { v.held }, v, placePoint);
            }
        }

        void HandleTopDownClick(Snapshot v, Hit hit, int x, List<int> selected,
            Vector3 tablePoint, bool leftClick, bool rightClick, Keyboard k)
        {
            var net = app.link;
            if (hit.spot == Spot.Slot)
            {
                if (leftClick && v.rack[x] >= 0)
                {
                    int id = v.rack[x];
                    if (k.ctrlKey.isPressed)
                    {
                        if (!selected.Remove(id)) selected.Add(id);
                        net.Send(Intent.Select, ids: selected.ToArray());
                    }
                    else if (v.held >= 0 && v.held != id)
                    {
                        app.Toast("Elinde taş varken başka taş alamazsın; önce elindeki taşı bırak.");
                    }
                    else
                    {
                        int heldNow = v.held;
                        BeginHold(id, () => net.Send(heldNow == id ? Intent.Drop : Intent.Pick, id));
                    }
                }
                else if (rightClick)
                {
                    if (selected.Count == 0 && v.held >= 0) selected.Add(v.held);
                    if (selected.Count > 0) net.Send(Intent.MoveRack, x, selected.ToArray());
                }
                return;
            }
            if (hit.spot == Spot.Meld)
            {
                if (v.held >= 0 || selected.Count == 1)
                {
                    net.Send(k.altKey.isPressed ? Intent.Swap : Intent.Meld, x,
                        ids: v.held >= 0 ? null : selected.ToArray(), sub: PreferLeft(hit, v));
                }
                else if (selected.Count > 1)
                {
                    PlaceAt(selected.ToArray(), v, tablePoint);
                }
                else if (rightClick || (leftClick && v.mode == RuleMode.Strict))
                {
                    // Pick up meld to relocate it anywhere on the felt!
                    if (v.mode == RuleMode.Free || v.table[x].owner == v.me)
                    {
                        movingMeld = x;
                        placeRotation = v.table[x].rotation & 3;
                    }
                    else
                        app.Toast("Klasik modda yalnızca kendi perini taşıyabilirsin.");
                }
                else if (leftClick && v.mode == RuleMode.Free)
                {
                    int targetMeld = x, targetSub = hit.subIndex;
                    QueueGrab(hit.transform.position, () => net.Send(Intent.TakeFromMeld, targetMeld, sub: targetSub));
                }
                return;
            }
            if (hit.spot == Spot.Center)
            {
                var toPlace = selected.Count > 0 ? selected.ToArray() : (v.held >= 0 ? new[] { v.held } : null);
                if (toPlace != null) PlaceAt(toPlace, v, tablePoint);
                return;
            }
            if (hit.spot == Spot.Stack)
            {
                if (leftClick && selected.Count == 0 && v.held < 0)
                    QueueGrab(hit.transform.position, () => net.Send(Intent.DrawStack));
                else if (v.mode == RuleMode.Free || selected.Count > 0)
                {
                    var toPlace = selected.Count > 0 ? selected.ToArray() : (v.held >= 0 ? new[] { v.held } : null);
                    if (toPlace != null) PlaceAt(toPlace, v, tablePoint);
                    else if (leftClick) QueueGrab(hit.transform.position, () => net.Send(Intent.DrawStack));
                }
                return;
            }
            if (hit.spot == Spot.Pile)
            {
                if (rightClick && (x == v.me || v.mode == RuleMode.Free))
                    net.Send(Intent.Discard, ids: v.held < 0 && selected.Count == 1 ? selected.ToArray() : null, seat: x);
                else if (leftClick && (x == (v.me + 3) % 4 || v.mode == RuleMode.Free || k.shiftKey.isPressed))
                {
                    if (v.held >= 0) { app.Toast("Elinde taş varken başka taş alamazsın; önce elindeki taşı bırak."); return; }
                    int targetSeat = x, targetSub = hit.subIndex;
                    QueueGrab(hit.transform.position, () => net.Send(Intent.TakeDiscard, seat: targetSeat, sub: targetSub));
                }
            }
        }

        void SyncRadio(Session net, bool seek = false)
        {
            var r = app.board?.Radio;
            if (r != null) net.Send(Intent.Radio, r.ChannelIndex, sub: seek ? 1 : -1, x: r.Volume, z: r.PlaybackTime);
        }

        void BeginHold(int tileId, Action onShortClick)
        {
            holdTileId = tileId;
            holdStart = Time.time;
            holdTriggered = false;
            holdReleaseAction = onShortClick;
        }

        int PreferLeft(Hit hit, Snapshot v)
        {
            if (hit.subIndex < 0 || (uint)hit.index >= v.table.Length) return 0;
            return hit.subIndex < v.table[hit.index].ids.Length / 2 ? 1 : 0;
        }

        void PlaceAt(int[] ids, Snapshot v, Vector3 tablePoint)
        {
            var groups = Split(ids, v);
            var forward = (app.board.MySeat.rotation * Quaternion.Euler(0, 90f * placeRotation, 0)) * Vector3.forward;
            float cx = Mathf.Clamp(tablePoint.x, -1.16f, 1.16f);
            float cz = Mathf.Clamp(tablePoint.z, -1.16f, 1.16f);
            for (int i = 0; i < groups.Length; i++)
            {
                float offset = (i - (groups.Length - 1) * .5f) * .096f;
                groups[i].hasPos = true;
                groups[i].x = Mathf.Clamp(cx + forward.x * offset, -1.16f, 1.16f);
                groups[i].z = Mathf.Clamp(cz + forward.z * offset, -1.16f, 1.16f);
                groups[i].rotation = placeRotation;
            }
            app.link.Send(Intent.OpenMelds, groups: groups);
        }

        void Use(PropState prop, bool pressed)
        {
            usingProp = pressed;
            var pose = prop switch
            {
                PropState.TeaHand or PropState.TeaMouth => pressed ? PropState.TeaMouth : PropState.TeaHand,
                PropState.RosaryHand or PropState.RosaryPull => pressed ? PropState.RosaryPull : PropState.RosaryHand,
                _ => pressed ? PropState.CigaretteMouth : PropState.CigaretteHand
            };
            app.link.Send(Intent.Prop, (int)pose);
        }

        // Account for every selected tile, including invalid leftovers in free mode.
        static Group[] Split(int[] ids, Snapshot v)
        {
            if (ids.Length == 1) return new[] { new Group { ids = ids } };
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
