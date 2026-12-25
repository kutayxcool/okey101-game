using System;
using System.Collections.Generic;
using System.Linq;
using Okey.Core;
using Okey.Core.Bot;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Okey.Game
{
    public sealed partial class Controls
    {
        readonly Bootstrap app;
        const float MaxYaw = 128, Down = -80, Up = 35;
        internal static readonly Vector2 Forward = new(0, -32);
        Vector2 look = Forward, target = Forward;
        const float FlipHoldSeconds = 2f;
        float sendAt, pendingAt, holdStart, radioSyncAt, numpadLockUntil;
        Action pendingGrab, holdReleaseAction;
        int holdTileId = -1;
        // Sürükle-bırak: ıstakadaki taşa basılı tutup imleci/bakışı başka hedefe götürünce taş alınır, bırakınca oraya konur.
        int dragCandidate = -1, pressIndex = -1;
        Spot pressSpot;
        bool dragging;
        bool usingProp, holdTriggered;
        float sipUntil, nextSip;
        int movingMeld = -1;
        int placeRotation;
        Spot? activeRadioKnob, hoveredRadioKnob;

        public bool TopDown { get; private set; }
        public bool EmoteOpen { get; private set; }
        public bool RadioOpen { get; private set; }
        public bool MovingMeld => movingMeld >= 0;
        public Spot? ActiveRadioKnob => activeRadioKnob;
        public Spot? HoveredRadioKnob => hoveredRadioKnob;
        public string HoverPrompt { get; private set; }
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

        // Deneme çekimleri: söz panelini açar, bakışı çevirir.
        internal void ShowEmote(bool on) => EmoteOpen = on;
        internal void Aim(Vector2 at) => look = target = ClampLook(at);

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

            if ((k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) && v.phase == Phase.HandEnd)
                net.Send(Intent.ConfirmEnd);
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
                HoverPrompt = null;
                if (EmoteOpen) CloseEmote();
                if (RadioOpen) SetRadioOpen(false);
                if (TopDown) SetTopDown(false);
                if (usingProp) Use(chair.prop, false);
                return;
            }

            // Masalarda imleç açık; Alt (sol ya da sağ) basılıyken kilitlenir ve fareyle Okey'deki gibi etrafa bakılır.
            // Kilit her kare eşitlenir: yoksa Alt'a basınca imleç serbest kalıyor, bakış ekran kenarında takılıyordu.
            if (!Application.isBatchMode)
            {
                bool cursorFree = app.CursorFree;
                var want = cursorFree ? CursorLockMode.None : CursorLockMode.Locked;
                if (Cursor.lockState != want)
                {
                    Cursor.lockState = want;
                    Cursor.visible = cursorFree;
                }
            }

            // Radio quick hotkeys: Y opens panel, M switches channel, N/-> skips +1 min, -/+ adjusts volume.
            if (k.yKey.wasPressedThisFrame)
            {
                SetRadioOpen(!RadioOpen);
                return;
            }
            if (k.mKey.wasPressedThisFrame && app.board?.Radio != null)
            {
                app.board.Radio.NextChannel();
                SyncRadio(net);
                app.Toast($"Radyo: {app.board.Radio.CurrentName} ({app.board.Radio.CurrentFreq})");
            }
            if ((k.nKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame && app.board?.Sport == null) && app.board?.Radio != null)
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
            if ((k.minusKey.wasPressedThisFrame || k.numpadMinusKey.wasPressedThisFrame || k.leftBracketKey.wasPressedThisFrame) && app.board?.Radio != null)
            {
                app.board.Radio.ChangeVolume(-.1f);
                SyncRadio(net);
                app.Toast($"Radyo Sesi: %{Mathf.RoundToInt(app.board.Radio.Volume * 100)}");
            }
            if ((k.equalsKey.wasPressedThisFrame || k.numpadPlusKey.wasPressedThisFrame || k.rightBracketKey.wasPressedThisFrame) && app.board?.Radio != null)
            {
                app.board.Radio.ChangeVolume(.1f);
                SyncRadio(net);
                app.Toast($"Radyo Sesi: %{Mathf.RoundToInt(app.board.Radio.Volume * 100)}");
            }
            if (RadioOpen)
            {
                HoverPrompt = null;
                return;
            }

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
            if (!EmoteOpen && app.CemalReplyOpen)
            {
                // F1-F3: oyun tuşlarıyla (1-5 bahis/hamle) çakışmasın.
                int reply = k.f1Key.wasPressedThisFrame ? 0 : k.f2Key.wasPressedThisFrame ? 1 :
                    k.f3Key.wasPressedThisFrame ? 2 : -1;
                if (reply >= 0) { app.SendCemalReply(reply); return; }
            }
            if (EmoteOpen)
            {
                // 1-9 ve 0 ilk on sözü söyletir; kalanlar fareyle seçilir.
                var digits = new[] { k.digit1Key, k.digit2Key, k.digit3Key, k.digit4Key, k.digit5Key,
                    k.digit6Key, k.digit7Key, k.digit8Key, k.digit9Key, k.digit0Key };
                int quick = Array.FindIndex(digits, d => d.wasPressedThisFrame);
                if (quick >= 0) app.SendEmote(quick);
                return;
            }

            if (app.board.Sport != null) { SportInput(v, net, k, m); return; }
            if (k.spaceKey.wasPressedThisFrame && v.game != RoomRules.BilekGuresi) SetTopDown(!TopDown); // bilek güreşinde Space basma tuşudur
            bool zooming = k.shiftKey.isPressed;
            app.board.Zooming = zooming;

            if (!TopDown && !app.TableCursor)
            {
                float sens = app.settings.sensitivity * (zooming ? .42f : 1f);
                target = ClampLook(target + m.delta.ReadValue() * sens);
                look = Vector2.Lerp(look, target, 1 - Mathf.Exp(-32 * Time.unscaledDeltaTime));
                if (k.cKey.wasPressedThisFrame) look = target = Forward;
            }

            Vector2? cursor = TopDown || app.TableCursor ? m.position.ReadValue() : null;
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
                else if (chair.prop is PropState.TeaHand or PropState.TeaMouth)
                {
                    if (!usingProp && chair.prop == PropState.TeaHand && chair.sip < Chair.Empty &&
                        k.bKey.wasPressedThisFrame && Time.unscaledTime >= nextSip)
                        Use(chair.prop, true);
                    if (usingProp && !k.bKey.isPressed) Use(chair.prop, false);
                }
                else if (chair.prop is PropState.CigaretteHand or PropState.CigaretteMouth)
                {
                    // Her çekiş en az 1 sn sürer; halka ve dönüş sırasında yeni çekiş başlamaz.
                    bool ready = Time.unscaledTime >= nextSip;
                    if (!usingProp && chair.prop == PropState.CigaretteHand && chair.cigLit && ready && k.bKey.wasPressedThisFrame)
                        Use(chair.prop, true);
                    else if (usingProp && !k.bKey.isPressed) Use(chair.prop, false);
                    else if (!usingProp && chair.prop == PropState.CigaretteHand && chair.cigLit && k.oKey.wasReleasedThisFrame)
                    {
                        if (ready)
                        {
                            nextSip = Time.unscaledTime + Match.RingLock;
                            net.Send(Intent.SmokeRing);
                        }
                    }
                }
                else if ((chair.prop is PropState.RosaryHand or PropState.RosaryPull)
                    && usingProp != k.bKey.isPressed)
                {
                    Use(chair.prop, k.bKey.isPressed);
                }
            }

            if (v.IsDama && v.dama != null)
            {
                DamaInput(v, net, hit, prop, m);
                return;
            }
            if (v.IsPisti && v.pisti != null)
            {
                PistiInput(v, net, hit, prop, m);
                return;
            }
            if (v.IsCasino && v.casino != null)
            {
                CasinoInput(v, net, hit, prop, m, tablePoint);
                return;
            }
            if (v.IsParlor && v.parlor != null)
            {
                ParlorInput(v, net, hit, prop, m);
                return;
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

            // Right-Click actions intentionally disabled during gameplay: Left-Click only picks up and places tiles.
            HoverPrompt = BuildHoverPrompt(v, chair, hit, prop, selected.Count);

            if (v.assisted && (k.gKey.wasPressedThisFrame || k.hKey.wasPressedThisFrame))
            {
                Arrange(k.hKey.wasPressedThisFrame ? 1 : 0);
                return;
            }
            if (k.vKey.wasPressedThisFrame)
            {
                AutoOpen();
                return;
            }
            if (k.xKey.wasPressedThisFrame)
            {
                AutoLayoff();
                return;
            }

            // 101 Okey Numpad hızlı kontrolleri (yalnızca yerel oyuncunun sırasında, animasyon kilitliyken çift tetiklenmez):
            // Numpad 4: soldaki atıktan çek ve ıstakaya koy | Numpad 5: ortadaki desteden çek | Numpad 6: eldeki/seçili taşı sağa at.
            if (v.phase != Phase.HandEnd && v.turn == v.me && pendingGrab == null &&
                Time.time >= numpadLockUntil && !app.board.IsTileAnimating)
            {
                if (k.numpad4Key.wasPressedThisFrame)
                {
                    if (v.phase != Phase.MustDraw) app.Toast("Şu anda taş çekme aşamasında değilsin.");
                    else if (v.held >= 0) app.Toast("Önce elindeki taşı ıstakaya bırak.");
                    else if (v.mustDrawStack) app.Toast("Geri koyduğun taşı tekrar alamazsın; ortadan çek.");
                    else
                    {
                        int ls = (v.me + 3) % 4;
                        if (v.chairs[ls].discards == null || v.chairs[ls].discards.Length == 0)
                            app.Toast("Solda alınacak atık taş yok.");
                        else
                        {
                            numpadLockUntil = Time.time + .55f;
                            QueueGrab(app.board.DiscardWorld(ls), () => net.Send(Intent.TakeDiscard, value: 1, seat: ls, sub: -1));
                        }
                    }
                    return;
                }
                if (k.numpad5Key.wasPressedThisFrame)
                {
                    if (v.phase != Phase.MustDraw) app.Toast("Şu anda taş çekme aşamasında değilsin.");
                    else if (v.held >= 0) app.Toast("Önce elindeki taşı ıstakaya bırak.");
                    else
                    {
                        numpadLockUntil = Time.time + .55f;
                        QueueGrab(app.board.StackWorld, () => net.Send(Intent.DrawStack, value: 1));
                    }
                    return;
                }
                if (k.numpad6Key.wasPressedThisFrame)
                {
                    int discardId = v.held >= 0 ? v.held : (selected.Count == 1 ? selected[0] : -1);
                    if (v.phase != Phase.MustDiscard) app.Toast("Önce bir taş çekmelisin.");
                    else if (discardId < 0) app.Toast("Atmak istediğin taşı eline al veya seç.");
                    else
                    {
                        numpadLockUntil = Time.time + .45f;
                        net.Send(Intent.Discard, ids: new[] { discardId }, seat: v.me);
                    }
                    return;
                }
            }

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
                if (m.leftButton.isPressed && !holdTriggered && dragCandidate == holdTileId &&
                    (!hit || hit.spot != pressSpot || hit.index != pressIndex))
                {
                    // Taş yerinden çıktı: çevirme sayacını iptal et, taşı ele al.
                    holdTriggered = true;
                    holdReleaseAction = null;
                    dragging = true;
                    if (v.held != holdTileId) net.Send(Intent.Pick, holdTileId);
                }
                if (m.leftButton.isPressed)
                {
                    if (!holdTriggered && Time.time - holdStart >= FlipHoldSeconds)
                    {
                        if (v.mode == RuleMode.Strict && !new Tile(holdTileId).IsJoker(v.Wild))
                            app.Toast(Snapshot.FlipWarning);
                        else net.Send(Intent.FlipTile, holdTileId);
                        holdTriggered = true;
                        holdReleaseAction = null;
                    }
                }
                else
                {
                    if (dragging) DropDragged(holdTileId, hit, v, net, onFelt, placePoint);
                    else if (!holdTriggered) holdReleaseAction?.Invoke();
                    holdTileId = dragCandidate = -1;
                    holdReleaseAction = null;
                    holdTriggered = dragging = false;
                }
            }

            if (!m.leftButton.wasPressedThisFrame || pendingGrab != null) return;
            if (TopDown && app.OverHelpers(m.position.ReadValue())) return;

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
            if (!TopDown)
            {
                if (hit.spot is Spot.RadioVolume or Spot.RadioTune or Spot.RadioSkip)
                {
                    if (hit.spot == Spot.RadioSkip)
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
            }

            int leftSeat = (v.me + 3) % 4;
            int sub = hit.subIndex;
            bool free = v.mode == RuleMode.Free;
            if (hit.spot == Spot.Pile && x == leftSeat && v.mustDrawStack)
            {
                app.Toast("Geri koyduğun taşı tekrar alamazsın; ortadan çek.");
                return;
            }
            if (hit.spot == Spot.Slot && k.ctrlKey.isPressed && v.rack[x] >= 0)
            {
                int id = v.rack[x];
                if (!selected.Remove(id)) selected.Add(id);
                net.Send(Intent.Select, ids: selected.ToArray());
                return;
            }

            if (v.held >= 0 || selected.Count > 0)
            {
                var ids = v.held >= 0 ? new[] { v.held } : selected.ToArray();
                if (hit.spot == Spot.Slot)
                {
                    if (v.held >= 0 && v.rack[x] == v.held) net.Send(Intent.Drop);
                    else net.Send(Intent.MoveRack, x, ids);
                }
                else if (hit.spot == Spot.Pile && ids.Length == 1)
                {
                    if (free || x == v.me || (x == leftSeat && ids[0] == v.taken))
                        net.Send(Intent.Discard, ids: ids, seat: x);
                }
                else if (hit.spot == Spot.Meld && ids.Length == 1)
                {
                    bool swap = k.altKey.isPressed || k.shiftKey.isPressed;
                    net.Send(swap ? Intent.Swap : Intent.Meld, x, ids, sub: PreferLeft(hit, v));
                }
                else if ((hit.spot is Spot.Center or Spot.Stack or Spot.Meld) &&
                    (selected.Count > 0 || free || TopDown))
                    PlaceAt(ids, v, placePoint);
                return;
            }

            if (hit.spot == Spot.Slot && v.rack[x] >= 0)
            {
                int id = v.rack[x];
                BeginHold(id, () => net.Send(Intent.Pick, id));
                dragCandidate = id;
                pressSpot = hit.spot;
                pressIndex = x;
            }
            else if (hit.spot == Spot.Stack)
                QueueGrab(hit.transform.position, () => net.Send(Intent.DrawStack));
            else if (hit.spot == Spot.Pile && (free || x == leftSeat))
                QueueGrab(hit.transform.position, () => net.Send(Intent.TakeDiscard, seat: x, sub: free ? sub : -1));
            else if (hit.spot == Spot.Meld && (uint)x < v.table.Length)
            {
                if (TopDown && (!free || k.ctrlKey.isPressed))
                {
                    if (free || v.table[x].owner == v.me)
                    {
                        movingMeld = x;
                        placeRotation = v.table[x].rotation & 3;
                    }
                    else app.Toast("Klasik modda yalnızca kendi perini taşıyabilirsin.");
                }
                else if ((uint)sub < v.table[x].ids.Length)
                {
                    var pos = hit.transform.position;
                    BeginHold(v.table[x].ids[sub], free
                        ? () => QueueGrab(pos, () => net.Send(Intent.TakeFromMeld, x, sub: sub))
                        : null);
                }
            }
        }

        // Sürüklenen taşı bırakıldığı hedefe koyar: ıstaka yuvası, atık yığını, per veya (kuş bakışında) çuha.
        void DropDragged(int id, Hit hit, Snapshot v, Session net, bool onFelt, Vector3 point)
        {
            var ids = new[] { id };
            int leftSeat = (v.me + 3) % 4;
            bool free = v.mode == RuleMode.Free;
            if (!hit)
            {
                if (TopDown && onFelt) PlaceAt(ids, v, point);
                else net.Send(Intent.Drop);
                return;
            }
            int x = hit.index;
            if (hit.spot == Spot.Slot)
            {
                if (v.rack[x] == id) net.Send(Intent.Drop);
                else net.Send(Intent.MoveRack, x, ids);
            }
            else if (hit.spot == Spot.Pile && (free || x == v.me || (x == leftSeat && id == v.taken)))
                net.Send(Intent.Discard, ids: ids, seat: x);
            else if (hit.spot == Spot.Meld)
                net.Send((Keyboard.current?.altKey.isPressed ?? false) ? Intent.Swap : Intent.Meld, x, ids, sub: PreferLeft(hit, v));
            else if ((hit.spot is Spot.Center or Spot.Stack) && (free || TopDown))
                PlaceAt(ids, v, point);
            else net.Send(Intent.Drop); // geçersiz yere bırakılırsa taş yerine döner
        }

        // Türk Daması: kendi taşına tıklayıp geçerli hedef kareye tıkla; zorunlu yemede yalnızca o taşlar oynar.
        void DamaInput(Snapshot v, Session net, Hit hit, PropState? prop, Mouse m)
        {
            app.board.HidePreview();
            var dama = app.board.Dama;
            var d = v.dama;
            if (dama == null || d == null) return;
            if (prop.HasValue || v.chairs[v.me].prop != PropState.Rest)
            {
                dama.Hover(-1);
                HoverPrompt = BuildHoverPrompt(v, v.chairs[v.me], null, prop, 0);
                return;
            }
            if (app.CursorFree && app.OverHelpers(m.position.ReadValue())) { dama.Hover(-1); return; }

            bool myTurn = d.stage == 0 && d.SeatOf(d.turnSide) == v.me;
            int mySide = d.Side(v.me);
            int sq = hit && hit.spot == Spot.DamaSquare ? hit.index : -1;
            dama.Hover(sq);

            if (!myTurn)
            {
                HoverPrompt = d.stage == 0 ? "Rakibin hamlesi bekleniyor…  ·  [Alt] Etrafa bak  ·  [Boşluk] Kuş bakışı" : null;
                return;
            }

            if (m.rightButton.wasPressedThisFrame && d.chainSquare < 0 && dama.SelectedSquare >= 0)
            {
                dama.Select(-1);
                return;
            }

            if (sq >= 0)
            {
                var piece = (Okey.Core.Dama.DamaPiece)d.board[sq];
                bool isMine = piece != Okey.Core.Dama.DamaPiece.Empty && Okey.Core.Dama.DamaGame.Owner(piece) == mySide;
                if (dama.SelectedSquare >= 0 && dama.IsLegalTarget(sq))
                    HoverPrompt = $"[Sol Tık] {Okey.Core.Dama.DamaGame.SquareName(sq)} karesine {(d.mandatoryCapture ? "atla / ye" : "oyna")}";
                else if (isMine)
                    HoverPrompt = dama.IsMovable(sq)
                        ? $"[Sol Tık] {(Okey.Core.Dama.DamaGame.IsDama(piece) ? "Dama" : "Taş")} seç ({Okey.Core.Dama.DamaGame.SquareName(sq)})"
                        : (d.mandatoryCapture ? "Zorunlu yeme var: parlayan taşı seç" : "Bu taşın geçerli hamlesi yok");
                else
                    HoverPrompt = d.chainSquare >= 0
                        ? "Çoklu yeme sürüyor: yeşil hedef kareye tıkla"
                        : (d.mandatoryCapture ? "Zorunlu yeme var: turuncu halkalı taşlardan birini seç" : "Oynamak istediğin kendi taşına tıkla");
            }
            else
            {
                HoverPrompt = d.chainSquare >= 0
                    ? "Çoklu yeme sürüyor: sonraki hedef kareye tıkla"
                    : (d.mandatoryCapture ? "Sıra sende (Zorunlu Yeme): turuncu halkalı taşı seç" : "Sıra sende: bir taşına sol tıkla  ·  [Boşluk] Kuş bakışı  ·  [Alt] Etrafa bak");
            }

            if (!m.leftButton.wasPressedThisFrame || sq < 0) return;

            if (dama.SelectedSquare >= 0 && dama.IsLegalTarget(sq))
            {
                net.Send(Intent.DamaMove, dama.SelectedSquare, sub: sq);
                if (d.chainSquare < 0) dama.Select(-1);
                return;
            }

            var clickedPiece = (Okey.Core.Dama.DamaPiece)d.board[sq];
            if (clickedPiece != Okey.Core.Dama.DamaPiece.Empty && Okey.Core.Dama.DamaGame.Owner(clickedPiece) == mySide)
            {
                if (d.chainSquare >= 0 && sq != d.chainSquare)
                {
                    app.Toast("Çoklu yeme zincirini aynı taşla tamamlamalısın.");
                    return;
                }
                if (dama.IsMovable(sq))
                {
                    dama.Select(dama.SelectedSquare == sq && d.chainSquare < 0 ? -1 : sq);
                }
                else
                {
                    app.Toast(d.mandatoryCapture
                        ? (d.maxCapture ? "Zorunlu yeme var! En çok taş yiyen hamleyi yapmalısın." : "Zorunlu yeme var! Yeme yapabilen taşı seç.")
                        : "Bu taşın geçerli hamlesi yok.");
                }
            }
        }

        // Pişti: elindeki karta bak (ya da kuş bakışında üstüne gel) ve sol tıkla ortaya at.
        void PistiInput(Snapshot v, Session net, Hit hit, PropState? prop, Mouse m)
        {
            app.board.HidePreview();
            var cards = app.board.Cards;
            bool busy = cards != null && cards.IsDealing;
            int id = !busy && hit && hit.spot == Spot.Card && cards != null && cards.InHand(hit.index) ? hit.index : -1;
            cards?.Hover(id);
            bool myTurn = v.turn == v.me && v.pisti.stage == 0;
            string name = id >= 0 ? new Okey.Core.Pisti.Card(id).ToString() : null;
            HoverPrompt = prop.HasValue || v.chairs[v.me].prop != PropState.Rest ? BuildHoverPrompt(v, v.chairs[v.me], null, prop, 0)
                : busy ? (cards.IsShuffling ? "Deste karıştırılıyor…" : "Kartlar dağıtılıyor…")
                : id >= 0 ? (myTurn ? $"[Sol Tık] {name} At" : $"{name}  •  Sıranı bekle")
                : myTurn ? "Sıra sende: elindeki bir karta bakıp sol tıkla" : null;
            if (busy || !m.leftButton.wasPressedThisFrame || id < 0) return;
            if (TopDown && app.OverHelpers(m.position.ReadValue())) return;
            if (!myTurn) { app.Toast("Sıra sende değil."); return; }
            cards.Hover(-1);
            net.Send(Intent.PlayCard, id);
        }

        // Kart masası: eldeki karta tıklayınca at ya da seç; desteye, yere ve perlere tıklayınca çek, al, işle.
        void ParlorInput(Snapshot v, Session net, Hit hit, PropState? prop, Mouse m)
        {
            app.board.HidePreview();
            var p = v.parlor;
            var table = app.board.Parlor;
            if (table == null) return;
            if (prop.HasValue || v.chairs[v.me].prop != PropState.Rest)
            {
                table.Hovered = -1;
                HoverPrompt = BuildHoverPrompt(v, v.chairs[v.me], null, prop, 0);
                return;
            }
            HoverPrompt = null;
            if (RoomRules.IsDiceGame(v.game)) { DiceInput(v, net, hit, m); return; }
            if (RoomRules.IsBoardGame(v.game)) { BoardInput(v, net, hit, m); return; }
            if (RoomRules.IsPartyGame(v.game)) { PartyInput(v, net, hit, m); return; }
            if (app.CursorFree && app.OverHelpers(m.position.ReadValue())) { table.Hovered = -1; return; }
            bool left = m.leftButton.wasPressedThisFrame, right = m.rightButton.wasPressedThisFrame;
            bool mine = p.turnSeat == v.me;
            int handIndex = hit && hit.spot == Spot.Card && hit.index < p.hand.Length ? hit.index : -1;
            table.Hovered = handIndex;
            if (right && table.Selected.Count > 0) { table.Selected.Clear(); app.UI?.ParlorRefreshBar(); return; }
            bool selecting = (v.game == RoomRules.Batak && p.stage == (int)Okey.Core.Cards.BatakStage.Burying) || v.game == RoomRules.Konken;
            if (handIndex >= 0)
            {
                int card = p.hand[handIndex];
                string name = card == 52 ? "Joker" : Okey.Core.Casino.Cards.Text(card);
                if (selecting)
                {
                    HoverPrompt = $"[Sol Tık] {name} {(table.Selected.Contains(handIndex) ? "seçimini kaldır" : "seç")}   •   [Sağ Tık] Seçimi bırak";
                    if (left)
                    {
                        if (!table.Selected.Remove(handIndex))
                        {
                            if (v.game == RoomRules.Batak && table.Selected.Count >= 4) app.Toast("En çok 4 kart gömebilirsin.");
                            else table.Selected.Add(handIndex);
                        }
                        app.UI?.ParlorRefreshBar();
                        app.board.Parlor.Refresh(v);
                    }
                    return;
                }
                bool legal = p.legal.Contains(card);
                HoverPrompt = mine ? (legal ? $"[Sol Tık] {name} at" : $"{name} şimdi atılamaz") : name;
                if (left && mine)
                {
                    if (!legal) { app.Toast("Bu kart şimdi atılamaz."); return; }
                    if (v.game == RoomRules.PisYedili && Okey.Core.Casino.Cards.Rank(card) == 11) app.UI?.AskSuit(card);
                    else net.Send(Intent.CardPlay, card);
                }
                return;
            }
            if (!mine || !hit) return;
            if (hit.spot == Spot.Stack)
            {
                bool can = v.game == RoomRules.PisYedili ? !p.hasDrawn : v.game == RoomRules.Konken && p.phase == (int)Okey.Core.Cards.KonkenPhase.Draw;
                if (!can) return;
                HoverPrompt = "[Sol Tık] Desteden çek";
                if (left) net.Send(Intent.CardDraw);
            }
            else if (hit.spot == Spot.Pile && v.game == RoomRules.Konken)
            {
                var sel = table.Selected.Where(k => k < p.hand.Length).Select(k => p.hand[k]).ToArray();
                if (p.phase == (int)Okey.Core.Cards.KonkenPhase.Draw)
                {
                    HoverPrompt = "[Sol Tık] Yerdeki kartı al (bu el kullanmalısın)";
                    if (left) net.Send(Intent.CardTakeDiscard);
                }
                else if (sel.Length == 1)
                {
                    HoverPrompt = "[Sol Tık] Seçili kartı yere at";
                    if (left) { net.Send(Intent.CardDiscard, sel[0]); table.Selected.Clear(); app.UI?.ParlorRefreshBar(); }
                }
            }
            else if (hit.spot == Spot.Meld && v.game == RoomRules.Konken && p.phase == (int)Okey.Core.Cards.KonkenPhase.Act)
            {
                var sel = table.Selected.Where(k => k < p.hand.Length).Select(k => p.hand[k]).ToArray();
                if (sel.Length != 1) { HoverPrompt = "İşlemek için elinden tek kart seç"; return; }
                HoverPrompt = "[Sol Tık] Seçili kartı bu pere işle";
                if (left) { net.Send(Intent.CardLayOff, hit.index, sub: sel[0]); table.Selected.Clear(); app.UI?.ParlorRefreshBar(); }
            }
        }

        // Kumar masası: bahis halkasına (yirmibir) ya da kendi rulet halına tıklayarak fiş koy.
        void CasinoInput(Snapshot v, Session net, Hit hit, PropState? prop, Mouse m, Vector3 tablePoint)
        {
            app.board.HidePreview();
            var c = v.casino;
            var table = app.board.Casino;
            if (prop.HasValue || v.chairs[v.me].prop != PropState.Rest)
            {
                HoverPrompt = BuildHoverPrompt(v, v.chairs[v.me], null, prop, 0);
                return;
            }
            HoverPrompt = null;
            if (app.CursorFree && app.OverHelpers(m.position.ReadValue())) return;
            bool left = m.leftButton.wasPressedThisFrame, right = m.rightButton.wasPressedThisFrame;
            int chip = app.casinoChip;
            if (v.game == RoomRules.Blackjack && c.stage == (int)Okey.Core.Casino.BjStage.Betting && hit && hit.spot == Spot.CasinoBet && hit.index == v.me)
            {
                HoverPrompt = $"[Sol Tık] +{CasinoHost.Money(chip)}   •   [Sağ Tık] Bahsi geri al   •   Bahis: {CasinoHost.Money(c.pending[v.me])}";
                if (left) net.Send(Intent.CasinoBet, c.pending[v.me] + chip);
                else if (right) net.Send(Intent.CasinoBet, 0);
                return;
            }
            if (v.game == RoomRules.Roulette && c.stage == (int)Okey.Core.Casino.RouletteStage.Betting && table != null &&
                table.BetAt(tablePoint, out var kind, out int a))
            {
                int mult = 36 / Okey.Core.Casino.Roulette.Cover(kind, a).Length - 1;
                HoverPrompt = $"[Sol Tık] {Okey.Core.Casino.Roulette.BetName(kind, a)} ({mult}:1) +{CasinoHost.Money(chip)}   •   [Sağ Tık] Bahisleri temizle";
                if (left) net.Send(Intent.RouletteBet, ids: new[] { (int)kind, a, chip });
                else if (right) net.Send(Intent.RouletteClear);
            }
        }

        void CancelPlacement()
        {
            pendingGrab = holdReleaseAction = null;
            movingMeld = holdTileId = dragCandidate = -1;
            holdTriggered = dragging = false;
            placeRotation = 0;
            app.board.HidePreview();
        }

        internal void Arrange(int layout)
        {
            CancelPlacement();
            app.link.Send(Intent.AutoArrange, layout);
        }

        internal void AutoOpen()
        {
            CancelPlacement();
            app.link.Send(Intent.AutoOpen);
        }

        internal void AutoLayoff()
        {
            CancelPlacement();
            app.link.Send(Intent.AutoLayoff);
        }

        internal void OnFocusChanged(bool hasFocus)
        {
            if (!hasFocus)
            {
                CancelPlacement();
                activeRadioKnob = hoveredRadioKnob = null;
                target = look;
            }
        }

        string BuildHoverPrompt(Snapshot v, Chair chair, Hit hit, PropState? prop, int selectedCount)
        {
            if (v == null || app.board == null || app.board.EndScene) return null;
            bool hasTiles = v.held >= 0 || selectedCount > 0;
            bool singleTile = (v.held >= 0 && selectedCount == 0) || (v.held < 0 && selectedCount == 1);
            bool free = v.mode == RuleMode.Free;
            int leftSeat = (v.me + 3) % 4;

            // 1. Side-table & held props in first-person view
            if (!TopDown)
            {
                if (chair.prop is PropState.CigaretteHand or PropState.CigaretteMouth && app.board.LookingAtAshtray())
                    return "[Q] Küllükte Söndür   •   [E] Sehpaya Bırak";

                if (prop.HasValue && chair.prop == PropState.Rest)
                {
                    return prop.Value switch
                    {
                        PropState.TeaHand => "[E] Çayı Al   •   [R] Taze Çay İste",
                        PropState.TeaClink => "[E / R] Kaşık Tıngırdat (Taze Çay İste)",
                        PropState.CigaretteHand => "[E] Sigarayı Al",
                        PropState.CigaretteUnlit => "[E] Paketten Yeni Sigara Al",
                        PropState.CigaretteLighting => "Önce Paketten [E] ile Sigara Al",
                        PropState.RosaryHand => "[E] Tespihi Al",
                        PropState.Treat => "[E] " + (Treats.Of(chair.treat)?.Use ?? "Al"),
                        _ => null
                    };
                }

                if (chair.prop == PropState.CigaretteUnlit && prop == PropState.CigaretteLighting)
                    return "[E] Çakmakla Sigarayı Yak";
            }

            // 2. Scene raycast targets (tiles, rack slots, draw stacks, discard piles, melds, radio)
            if (hit)
            {
                int x = hit.index;
                switch (hit.spot)
                {
                    case Spot.RadioVolume:
                        return $"[Sol Tık + Sürükle] Radyo Sesi (%{Mathf.RoundToInt((app.board.Radio?.Volume ?? 0f) * 100)})   •   [Y] Radyo Menüsü";
                    case Spot.RadioTune:
                        return $"[Sol Tık + Sürükle] Kanal ({app.board.Radio?.CurrentName ?? "Kapalı"})   •   [Y] Radyo Menüsü";
                    case Spot.RadioSkip:
                        return "[Sol Tık] +1 Dk İleri Sar   •   [Y] Radyo Menüsü";

                    case Spot.Stack:
                        return hasTiles
                            ? (selectedCount >= 3 || free || TopDown ? "[Sol Tık] Masaya Koy" : "Önce elindeki taşı ıstakaya veya atığa bırak")
                            : v.count == 0 ? "[Sol Tık] Deste bitti: eli bitir" : "[Sol Tık] Ortadan Taş Çek";

                    case Spot.Slot:
                        if (hasTiles)
                            return v.held >= 0 && v.rack[x] == v.held
                                ? "[Sol Tık] Taşı Yuvasına Bırak"
                                : "[Sol Tık] Bu Yuvaya Yerleştir";
                        if ((uint)x < 30 && v.rack[x] >= 0)
                            return "[Sol Tık] Taşı Al   •   [Ctrl + Sol Tık] Çoklu Seç   •   [Basılı Tut] Ters Çevir";
                        return null;

                    case Spot.Pile:
                        if (singleTile)
                        {
                            int tileId = v.held >= 0 ? v.held : -1;
                            if (x == leftSeat && tileId >= 0 && tileId == v.taken)
                                return "[Sol Tık] Aldığın Taşı Sola İade Et";
                            if (free || x == v.me)
                                return "[Sol Tık] Taşı Atık Yığınına At";
                        }
                        if (!hasTiles && (uint)x < 4 && v.chairs[x].discards != null && v.chairs[x].discards.Length > 0)
                        {
                            if (free || x == leftSeat)
                                return "[Sol Tık] Yandan Taş Al   •   [Shift] Atıkları Aç";
                            return "[Shift] Atık Yığınını İncele";
                        }
                        return null;

                    case Spot.Meld:
                        if (singleTile)
                            return "[Sol Tık] Pere İşle / Okey Al";
                        if (selectedCount >= 2)
                            return "[Sol Tık] Masaya Aç";
                        if (TopDown || free)
                            return "[Ctrl + Sol Tık] Peri Taşı";
                        return "[Space] Kuş Görünümü ile Masayı Düzenle";

                    case Spot.Center:
                        if (selectedCount >= 2 || (hasTiles && (TopDown || free)))
                            return "[Sol Tık] Masaya Aç / Koy   •   [R] 90° Çevir   •   [V] Otomatik Yere Ser";
                        return null;
                }
            }

            // 3. Held prop usage hints when not aiming at a table tile
            if (!TopDown && chair.prop != PropState.Rest)
            {
                return chair.prop switch
                {
                    PropState.TeaHand => chair.sip < Chair.Empty
                        ? "[B] Çaydan Yudum Al   •   [E] Sehpaya Bırak"
                        : "[E] Boş Bardağı Sehpaya Bırak",
                    PropState.CigaretteHand => "[B] Nefes Çek   •   [O] Duman Halkası   •   [Q] Söndür / Fırlat   •   [E] Bırak",
                    PropState.CigaretteUnlit => "Sehpadaki Çakmağa Bakıp [E] ile Sigarayı Yak",
                    PropState.RosaryHand => "[B] Tespih Çek   •   [E] Sehpaya Bırak",
                    _ => null
                };
            }

            return null;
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
            if (prop is PropState.TeaHand or PropState.TeaMouth or PropState.CigaretteHand or PropState.CigaretteMouth)
            {
                if (pressed) sipUntil = Time.unscaledTime + Match.MinimumSip;
                else nextSip = Mathf.Max(sipUntil, Time.unscaledTime) + Match.TeaReturn;
            }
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
