using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Okey.Core;

namespace Okey.Game
{
    public sealed partial class Interface
    {
        bool invitingFriendsInLobby;
        Snapshot cachedLobbySnapshot;

        // Defter temalı 1'e 1 arkadaş sohbet sayfası (çizgili kâğıt, mürekkep yazı, tek tıkla Oda Koduna katılma).
        void FriendChatPage(FriendView friend)
        {
            if (string.IsNullOrEmpty(friend.id)) { FriendsPage(); return; }
            var msgSvc = app.Messaging;
            msgSvc?.SetActivePeer(friend.id);

            string statusSub = friend.online
                ? "ÇEVRİMİÇİ" + (string.IsNullOrEmpty(friend.status) ? "" : "  ·  " + friend.status.ToUpperInvariant())
                : (friend.lastSeen ?? "ÇEVRİMDIŞI").ToUpperInvariant();
            NotebookPanel(friend.name, statusSub, () =>
            {
                msgSvc?.SetActivePeer(null);
                FriendsPage();
            });

            bool hasActiveCode = app.Online && !string.IsNullOrEmpty(app.TableCode);
            if (hasActiveCode)
            {
                string gameName = RoomRules.GameNames[Mathf.Clamp(prefs.rules.Game, 0, RoomRules.GameNames.Length - 1)];
                NoteButton(card, $"✉  Oda Kodunu Gönder ({app.TableCode})", 252, async () =>
                {
                    if (msgSvc == null) return;
                    string err = await msgSvc.SendRoomInviteAsync(friend.id, friend.name, prefs.name, app.TableCode, gameName);
                    Toast(err ?? $"Oda kodu {friend.name} adlı arkadaşına gönderildi.");
                }, x: 0, w: 540, h: 40, inkHex: NotebookGreen, fontSize: 18, stamped: true, rimHex: "175C3688");
            }
            else if (friend.online && !string.IsNullOrEmpty(friend.code))
            {
                NoteButton(card, $"◆  Masasına Katıl ({friend.code})", 252, () =>
                {
                    msgSvc?.SetActivePeer(null);
                    app.ConnectOnline(false, friend.code);
                }, x: 0, w: 540, h: 40, inkHex: NotebookGreen, fontSize: 18, stamped: true, rimHex: "175C3688");
            }
            else
            {
                NoteLabel(card, "Defter üzerinden doğrudan mesajlaş; arkadaşın çevrimiçiyse anında iletilir.", 0, 252, 16, 550, NotebookMuted, 28, FontStyle.Italic);
            }
            NoteRule(card, 224, 556);

            Transform msgList = null;
            int scrollOffset = 0; // 0 = en yeni mesajlar
            const int visibleRows = 6;
            Button olderBtn = null, newerBtn = null;

            void RenderMessages()
            {
                if (!card) return;
                if (msgList) { msgList.gameObject.SetActive(false); UnityEngine.Object.Destroy(msgList.gameObject); }
                msgList = Rect(card, 0, 24, 556, 376);

                var all = msgSvc != null ? msgSvc.GetMessages(friend.id) : Array.Empty<FriendMessage>();
                if (all.Count == 0)
                {
                    NoteLabel(msgList, "Henüz mesaj yok.\nAşağıdan ilk mesajını yazıp gönderebilirsin.", 0, 20, 19, 520, NotebookMuted, 70, FontStyle.Italic);
                    if (olderBtn) olderBtn.gameObject.SetActive(false);
                    if (newerBtn) newerBtn.gameObject.SetActive(false);
                    return;
                }

                int maxOffset = Mathf.Max(0, all.Count - visibleRows);
                scrollOffset = Mathf.Clamp(scrollOffset, 0, maxOffset);
                if (olderBtn) olderBtn.gameObject.SetActive(scrollOffset < maxOffset);
                if (newerBtn) newerBtn.gameObject.SetActive(scrollOffset > 0);

                int start = Mathf.Max(0, all.Count - visibleRows - scrollOffset);
                int count = Mathf.Min(visibleRows, all.Count - start);
                for (int i = 0; i < count; i++)
                {
                    var m = all[start + i];
                    float y = 152 - i * 60;
                    DrawNotebookMessageRow(msgList, y, m, msgSvc);
                }
            }

            olderBtn = NoteButton(card, "▲ Eski", -180, () => { scrollOffset += 3; RenderMessages(); }, x: -222, w: 108, h: 32, inkHex: NotebookMuted, fontSize: 15);
            newerBtn = NoteButton(card, "▼ Yeni", -180, () => { scrollOffset = Mathf.Max(0, scrollOffset - 3); RenderMessages(); }, x: -104, w: 108, h: 32, inkHex: NotebookMuted, fontSize: 15);

            NoteRule(card, -200, 556, "1B335C38");
            var input = NoteField("", -236, 404, -74, charLimit: MessagingService.MaxMessageLength, height: 48, placeholderText: "Mesajını yaz… (Enter)");
            async void SendNow()
            {
                if (msgSvc == null) return;
                string txt = input.text;
                if (string.IsNullOrWhiteSpace(txt)) return;
                input.text = "";
                scrollOffset = 0;
                string err = await msgSvc.SendTextAsync(friend.id, friend.name, prefs.name, txt);
                if (err != null) Toast(err);
                RenderMessages();
            }
            NoteButton(card, "Gönder", -236, SendNow, x: 204, w: 136, h: 48, inkHex: NotebookGreen, fontSize: 20, stamped: true, rimHex: "175C3688");

            RenderMessages();
            var live = card.gameObject.AddComponent<NotebookChatUpdater>();
            live.Init(msgSvc, friend.id, RenderMessages, input, SendNow);
        }

        void DrawNotebookMessageRow(Transform parent, float y, FriendMessage m, MessagingService msgSvc)
        {
            var row = Rect(parent, 0, y, 552, 54);
            NoteRule(row, -26, 548, "1B335C1E");

            string time = MessagingService.FormatTime(m.sentAtUtc);
            string head = m.incoming ? $"{m.senderName}  ·  {time}" : $"Sen  ·  {time}";
            TextAnchor align = m.incoming ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            string headCol = m.incoming ? NotebookMuted : NotebookGreen;
            string bodyCol = m.incoming ? NotebookDeep : NotebookInk;

            float textWidth = m.HasRoomInvite ? 378f : 532f;
            float textX = m.HasRoomInvite ? (m.incoming ? -80f : -80f) : 0f;
            if (m.HasRoomInvite) align = TextAnchor.MiddleLeft;

            NoteLabel(row, head, textX, 14, 13, textWidth, headCol, 20, FontStyle.Italic, align);
            var bodyLbl = NoteLabel(row, m.text, textX, -9, 17, textWidth, bodyCol, 28, FontStyle.Bold, align);
            if (!m.HasRoomInvite) bodyLbl.Plain();
            bodyLbl.resizeTextForBestFit = true;
            bodyLbl.resizeTextMinSize = 12;
            bodyLbl.resizeTextMaxSize = 17;

            if (m.HasRoomInvite)
            {
                string code = m.roomCode;
                NoteButton(row, $"Katıl · {code}", 0, () =>
                {
                    msgSvc?.SetActivePeer(null);
                    app.ConnectOnline(false, code);
                }, x: 196, w: 148, h: 36, inkHex: NotebookRed, fontSize: 16, stamped: true, rimHex: "A8231B88");
            }
        }

        // Online bekleme odasından tek tıkla arkadaşa Oda Kodu gönderme sayfası (defter teması).
        void RoomInviteFriendsPage(Snapshot lobbySnap)
        {
            if (!app.Online || string.IsNullOrEmpty(app.TableCode)) { Lobby(lobbySnap); return; }
            invitingFriendsInLobby = true;
            cachedLobbySnapshot = lobbySnap;

            var hub = app.Friends;
            var msgSvc = app.Messaging;
            if (hub != null && hub.Status != FriendsHub.State.Starting && hub.Status != FriendsHub.State.Ready)
                hub.Begin(prefs.name);

            string gameName = RoomRules.GameNames[Mathf.Clamp(lobbySnap?.game ?? prefs.rules.Game, 0, RoomRules.GameNames.Length - 1)];
            NotebookPanel("Arkadaşa Kod Gönder", $"ODA KODU: {app.TableCode}  ·  {gameName.ToUpperInvariant()}", () =>
            {
                invitingFriendsInLobby = false;
                Lobby(cachedLobbySnapshot ?? lobbySnap);
            });

            NoteLabel(card, $"Tek tıkla arkadaşlarına {gameName} masa kodunu ({app.TableCode}) mesaj olarak gönder:",
                0, 246, 17, 554, NotebookInk, 34, FontStyle.Bold);
            NoteRule(card, 222, 556);

            Transform list = null;
            int pageIndex = 0;
            const int perPage = 6;
            Button prev = null, next = null;
            var sentIds = new HashSet<string>(StringComparer.Ordinal);

            void Render()
            {
                if (!card) return;
                if (list) { list.gameObject.SetActive(false); UnityEngine.Object.Destroy(list.gameObject); }
                list = Rect(card, 0, -14, 556, 396);

                if (hub == null || hub.Status != FriendsHub.State.Ready)
                {
                    NoteLabel(list, hub?.Status == FriendsHub.State.Failed ? hub.Error : "Arkadaş listesi yükleniyor…",
                        0, 40, 19, 520, NotebookMuted, 60, FontStyle.Bold);
                    prev.gameObject.SetActive(false);
                    next.gameObject.SetActive(false);
                    return;
                }

                var friends = hub.Friends();
                if (friends.Count == 0)
                {
                    NoteLabel(list, "Henüz ekli arkadaşın yok.\nAna menüdeki Arkadaşlar bölümünden arkadaş ekleyebilirsin.",
                        0, 40, 19, 520, NotebookMuted, 70, FontStyle.Italic);
                    prev.gameObject.SetActive(false);
                    next.gameObject.SetActive(false);
                    return;
                }

                int pages = Mathf.Max(1, (friends.Count + perPage - 1) / perPage);
                pageIndex = Mathf.Clamp(pageIndex, 0, pages - 1);
                prev.gameObject.SetActive(pages > 1);
                next.gameObject.SetActive(pages > 1);

                var shown = friends.Skip(pageIndex * perPage).Take(perPage).ToList();
                for (int i = 0; i < shown.Count; i++)
                {
                    var f = shown[i];
                    var row = Rect(list, 0, 162 - i * 58, 552, 52);
                    NoteRule(row, -25, 552, "1B335C22");
                    NoteLabel(row, "●", -258, 0, 18, 26, f.online ? NotebookGreen : "8A7F73", 32);
                    NoteLabel(row, f.name, -66, 10, 21, 340, NotebookDeep, 26, FontStyle.Bold, TextAnchor.MiddleLeft);
                    NoteLabel(row, f.online ? "çevrimiçi · " + f.status : f.lastSeen, -66, -12, 15, 340,
                        f.online ? NotebookGreen : NotebookMuted, 22, FontStyle.Normal, TextAnchor.MiddleLeft);

                    bool alreadySent = sentIds.Contains(f.id);
                    Button sendBtn = null;
                    sendBtn = NoteButton(row, alreadySent ? "Gönderildi ✓" : "✉ Gönder", 0, async () =>
                    {
                        if (msgSvc == null || sentIds.Contains(f.id)) return;
                        string err = await msgSvc.SendRoomInviteAsync(f.id, f.name, prefs.name, app.TableCode, gameName);
                        if (err != null) { Toast(err); return; }
                        sentIds.Add(f.id);
                        if (sendBtn) sendBtn.GetComponentInChildren<Text>().text = "Gönderildi ✓";
                        Toast($"Oda kodu {f.name} adlı arkadaşına gönderildi.");
                    }, x: 196, w: 146, h: 38, inkHex: alreadySent ? NotebookMuted : NotebookGreen, fontSize: 17, stamped: !alreadySent, rimHex: "175C3688");
                }
            }

            prev = NoteButton(card, "◀", -246, () => { pageIndex--; Render(); }, x: -236, w: 56, h: 40, inkHex: NotebookInk, fontSize: 20);
            next = NoteButton(card, "▶", -246, () => { pageIndex++; Render(); }, x: -168, w: 56, h: 40, inkHex: NotebookInk, fontSize: 20);
            NoteButton(card, "←  Bekleme Odasına Dön", -246, () =>
            {
                invitingFriendsInLobby = false;
                Lobby(cachedLobbySnapshot ?? lobbySnap);
            }, x: 120, w: 292, h: 44, inkHex: NotebookDeep, fontSize: 19, stamped: true, rimHex: "1B335C88");

            Render();
            var updater = card.gameObject.AddComponent<FriendsPageUpdater>();
            updater.Init(hub, Render);
        }

        // Gelen arkadaş mesajı bildirimi: oda kodu varsa tek tıkla Katıl, normal mesajsa hızlı yanıt / bildirim.
        public void ShowIncomingMessageNotice(FriendMessage msg)
        {
            if (msg == null || Application.isBatchMode) return;
            if (app.View?.playing == true)
            {
                Toast(msg.HasRoomInvite
                    ? $"✉ {msg.senderName}: {msg.gameName ?? "Masa"} daveti ({msg.roomCode})"
                    : $"✉ {msg.senderName}: {msg.text}");
                return;
            }
            if (friendNotice) UnityEngine.Object.Destroy(friendNotice.gameObject);
            var box = Surface(canvas, 0, 0, 344, 96, "F5ECD7F8", radius: 12, rimHex: "1B335C99", shadow: true, gradient: .04f);
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(1f, 1f);
            box.anchoredPosition = new Vector2(-18, -18);
            Label(box, $"✉  {msg.senderName}", -18, 25, 16, 280, NotebookDeep, 24, FontStyle.Bold).alignment = TextAnchor.MiddleLeft;
            string previewText = msg.HasRoomInvite
                ? $"{msg.gameName ?? "Online"} oda kodu: {msg.roomCode}"
                : (msg.text.Length > 42 ? msg.text.Substring(0, 41) + "…" : msg.text);
            var preview = Label(box, previewText, -18, 1, 13, 280, NotebookInk, 22);
            preview.alignment = TextAnchor.MiddleLeft;
            if (!msg.HasRoomInvite) preview.Plain();
            if (msg.HasRoomInvite)
            {
                string code = msg.roomCode;
                Action(box, "Katıl", -26, () =>
                {
                    if (friendNotice) UnityEngine.Object.Destroy(friendNotice.gameObject);
                    app.ConnectOnline(false, code);
                }, x: 108, w: 96, bg: Pine, h: 30, accentHex: Gold, fontSize: 13);
            }
            else
            {
                Action(box, "Mesajlar", -26, () =>
                {
                    if (friendNotice) UnityEngine.Object.Destroy(friendNotice.gameObject);
                    FriendChatPage(new FriendView { id = msg.peerId, name = msg.senderName, online = true, status = "Çevrimiçi" });
                }, x: 100, w: 112, bg: Teal, h: 30, accentHex: Gold, fontSize: 13);
            }
            Action(box, "✕", 30, () =>
            {
                if (friendNotice) UnityEngine.Object.Destroy(friendNotice.gameObject);
            }, x: 146, w: 28, bg: Walnut, h: 24, accentHex: null, fontSize: 12);
            friendNotice = box;
            if (mobile) mobile.App.Say($"✉ {msg.senderName}: {previewText}");
            friendNoticeUntil = Time.unscaledTime + 9f;
            box.gameObject.SetActive(!finale);
            app.StartCoroutine(HideFriendNotice());
        }
    }

    // Defter sohbet sayfası açıkken yeni gelen mesajları anında yeniler ve Enter ile gönderimi dinler.
    internal sealed class NotebookChatUpdater : MonoBehaviour
    {
        MessagingService service;
        string peerId;
        Action render;
        InputField input;
        Action send;
        bool dirty;

        public void Init(MessagingService service, string peerId, Action render, InputField input, Action send)
        {
            this.service = service;
            this.peerId = peerId;
            this.render = render;
            this.input = input;
            this.send = send;
            if (service != null) service.Changed += MarkDirty;
        }

        void MarkDirty() => dirty = true;

        void Update()
        {
            if (dirty)
            {
                dirty = false;
                render?.Invoke();
            }
            var kb = Keyboard.current;
            if (kb != null && input && input.isFocused &&
                (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            {
                send?.Invoke();
            }
        }

        void OnDestroy()
        {
            if (service != null)
            {
                service.Changed -= MarkDirty;
                service.SetActivePeer(null);
            }
        }
    }
}
