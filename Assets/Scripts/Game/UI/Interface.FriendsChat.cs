using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Okey.Core;

namespace Okey.Game
{
    public sealed partial class Interface
    {
        bool invitingFriendsInLobby;
        Snapshot cachedLobbySnapshot;
        GameObject inGameFriendsCard;
        Transform inGameFriendsContent;
        InputField inGameFriendsInput;
        Action inGameFriendsSend;
        int inGameFriendsMode; // 0: liste, 1: sohbet, 2: profil
        int inGameFriendsPage;
        int inGameChatScroll;
        FriendView inGameFriendsPeer;
        bool inGameFriendsOpenedFromNotice;
        Button pauseFriendsBtn;

        // Arkadaş profili: defter temalı canlı istatistik, bakiye (para) ve arkadaş sayısı görünümü (çevrimiçi presence).
        void FriendProfilePage(FriendView initialFriend, Action onBack = null)
        {
            if (string.IsNullOrEmpty(initialFriend.id)) { (onBack ?? FriendsPage)(); return; }
            var hub = app.Friends;
            string friendId = initialFriend.id;
            FriendView latest = hub?.FindFriend(friendId) ?? initialFriend;

            string StatusSub(FriendView f) => f.online
                ? "ÇEVRİMİÇİ" + (string.IsNullOrEmpty(f.status) ? "" : "  ·  " + f.status.ToUpperInvariant())
                : (f.lastSeen ?? "ÇEVRİMDIŞI").ToUpperInvariant();

            NotebookPanel(latest.name, StatusSub(latest), onBack ?? FriendsPage);

            Transform body = null;
            void Render()
            {
                if (!card) return;
                if (body) { body.gameObject.SetActive(false); UnityEngine.Object.Destroy(body.gameObject); }
                body = Rect(card, 0, -4, 560, 520);

                var f = hub?.FindFriend(friendId) ?? latest;
                latest = f;
                var p = f.profile;

                if (f.online && p.available)
                {
                    string avatarName = AvatarNames[Mathf.Clamp(p.avatar, 0, AvatarNames.Length - 1)];
                    NoteLabel(body, $"{f.name}   ·   {avatarName}", 0, 224, 26, 550, NotebookDeep, 36, FontStyle.Bold);
                    NoteLabel(body, $"Toplam {p.totalMatches} maç   ·   {p.totalWins} galibiyet   ·   Başarı %{p.WinRatePercent}",
                        0, 184, 19, 550, NotebookGreen, 28, FontStyle.Bold);
                    NoteRule(body, 160, 550, "A8231B55");

                    void Row(float y, string label, string value, string valHex = NotebookDeep)
                    {
                        NoteLabel(body, label, -10, y, 21, 530, NotebookInk, 34, FontStyle.Normal, TextAnchor.MiddleLeft);
                        NoteLabel(body, value, 10, y, 24, 530, valHex, 34, FontStyle.Bold, TextAnchor.MiddleRight);
                        NoteRule(body, y - 24, 550, "1B335C24");
                    }

                    Row(122, "Güncel Bakiye (Para)", FormatMoney((int)Math.Min(int.MaxValue, p.balance)), NotebookGreen);
                    Row(72,  "Arkadaş Sayısı", p.friendCount.ToString(), NotebookDeep);
                    Row(22,  "Okey 101  (Maç / Gal. / En İyi)", $"{p.okeyMatches}  /  {p.okeyWins}  /  {p.bestOpen}", NotebookDeep);
                    Row(-28, "Pişti  (Maç / Gal. / Pişti)", $"{p.pistiMatches}  /  {p.pistiWins}  /  {p.pistiCount}", NotebookRed);
                    Row(-78, "Türk Daması  (Maç / Gal. / Ber.)", $"{p.damaMatches}  /  {p.damaWins}  /  {p.damaDraws}", NotebookDeep);
                }
                else if (!f.online)
                {
                    NoteLabel(body, "●  ÇEVRİMDIŞI", 0, 128, 24, 520, NotebookMuted, 36, FontStyle.Bold);
                    NoteLabel(body, string.IsNullOrEmpty(f.lastSeen) ? "Çevrimdışı" : f.lastSeen, 0, 88, 19, 520, NotebookInk, 30, FontStyle.Italic);
                    NoteRule(body, 54, 460, "1B335C30");
                    NoteLabel(body, "Canlı istatistikler, güncel bakiye (para) ve arkadaş sayısı\nyalnızca arkadaşın çevrimiçiyken görüntülenir.",
                        0, -6, 19, 520, NotebookMuted, 74, FontStyle.Italic);
                }
                else
                {
                    NoteLabel(body, "●  ÇEVRİMİÇİ", 0, 128, 24, 520, NotebookGreen, 36, FontStyle.Bold);
                    if (!string.IsNullOrEmpty(f.status))
                        NoteLabel(body, f.status, 0, 88, 19, 520, NotebookInk, 30, FontStyle.Bold);
                    NoteRule(body, 54, 460, "1B335C30");
                    NoteLabel(body, "Canlı profil verisi henüz alınamadı.\nArkadaşın daha eski bir sürüm kullanıyor olabilir veya veri yenileniyor.",
                        0, -6, 18, 520, NotebookMuted, 74, FontStyle.Italic);
                }

                bool canJoin = f.online && !string.IsNullOrEmpty(f.code);
                if (canJoin)
                {
                    NoteButton(body, "✉  Mesaj Gönder", -178, () => FriendChatPage(f),
                        x: -138, w: 262, h: 48, inkHex: NotebookDeep, fontSize: 20, stamped: true, rimHex: "1B335C88");
                    NoteButton(body, $"◆  Katıl ({f.code})", -178, () => app.ConnectOnline(false, f.code),
                        x: 138, w: 262, h: 48, inkHex: NotebookGreen, fontSize: 20, stamped: true, rimHex: "175C3688");
                }
                else
                {
                    NoteButton(body, "✉  Mesaj Gönder", -178, () => FriendChatPage(f),
                        x: 0, w: 320, h: 48, inkHex: NotebookGreen, fontSize: 21, stamped: true, rimHex: "175C3688");
                }
            }

            Render();
            var updater = card.gameObject.AddComponent<FriendsPageUpdater>();
            updater.Init(hub, Render, app.Messaging);
        }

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

        // Gelen arkadaş mesajı bildirimi: menüde ve maç sırasında sağ üst köşede tıklanabilir kart gösterir.
        public void ShowIncomingMessageNotice(FriendMessage msg)
        {
            if (msg == null || Application.isBatchMode) return;
            bool inMatch = app.View?.playing == true;

            // Maç içindeyken bu arkadaşın sohbeti zaten açıksa tekrar bildirim çıkarma.
            if (inMatch && inGameFriendsCard && inGameFriendsCard.activeSelf &&
                inGameFriendsMode == 1 && string.Equals(inGameFriendsPeer.id, msg.peerId, StringComparison.Ordinal))
                return;

            if (friendNotice) { friendNotice.gameObject.SetActive(false); UnityEngine.Object.Destroy(friendNotice.gameObject); friendNotice = null; }

            float topOffset = inMatch && cemalReplies && cemalReplies.gameObject.activeSelf ? -112f : -18f;
            string bgHex = inMatch ? "111815F4" : "F5ECD7F8";
            string rimHex = inMatch ? "E9C47E99" : "1B335C99";
            string titleHex = inMatch ? Gold : NotebookDeep;
            string bodyHex = inMatch ? Cream : NotebookInk;

            var box = Surface(canvas, 0, 0, 356, 100, bgHex, radius: 13, rimHex: rimHex, shadow: true, gradient: .06f);
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(1f, 1f);
            box.anchoredPosition = new Vector2(-18f, topOffset);
            box.SetAsLastSibling();
            var boxImg = box.GetComponent<Image>();
            boxImg.raycastTarget = true;

            void OpenTargetChat()
            {
                if (friendNotice) { friendNotice.gameObject.SetActive(false); UnityEngine.Object.Destroy(friendNotice.gameObject); friendNotice = null; }
                var fresh = app.Friends?.FindFriend(msg.peerId) ?? new FriendView
                {
                    id = msg.peerId,
                    name = msg.senderName,
                    online = true,
                    status = "Çevrimiçi"
                };
                if (app.View?.playing == true) OpenInGameFriendChatFromNotice(fresh);
                else FriendChatPage(fresh);
            }

            // Kartın herhangi bir yerine tıklamak doğrudan ilgili sohbeti açar.
            var wholeBtn = box.gameObject.AddComponent<Button>();
            wholeBtn.targetGraphic = boxImg;
            wholeBtn.transition = Selectable.Transition.None;
            wholeBtn.onClick.AddListener(OpenTargetChat);

            Label(box, $"✉  {msg.senderName}", -22, 28, 15, 286, titleHex, 24, FontStyle.Bold).alignment = TextAnchor.MiddleLeft;
            string previewText = msg.HasRoomInvite
                ? $"{msg.gameName ?? "Online"} oda kodu: {msg.roomCode}"
                : (msg.text.Length > 44 ? msg.text.Substring(0, 43) + "…" : msg.text);
            var preview = Label(box, previewText, -22, 4, 13, 290, bodyHex, 22);
            preview.alignment = TextAnchor.MiddleLeft;
            if (!msg.HasRoomInvite) preview.Plain();

            if (inMatch)
            {
                Label(box, "Yanıtlamak için tıkla", -64, -27, 11, 196, HudMuted, 20, FontStyle.Italic).alignment = TextAnchor.MiddleLeft;
                Action(box, "Yanıtla", -27, OpenTargetChat, x: 112, w: 100, bg: Pine, h: 28, accentHex: Gold, fontSize: 12);
            }
            else if (msg.HasRoomInvite)
            {
                string code = msg.roomCode;
                Action(box, "Katıl", -27, () =>
                {
                    if (friendNotice) { friendNotice.gameObject.SetActive(false); UnityEngine.Object.Destroy(friendNotice.gameObject); friendNotice = null; }
                    app.ConnectOnline(false, code);
                }, x: 112, w: 96, bg: Pine, h: 28, accentHex: Gold, fontSize: 13);
                Action(box, "Sohbet", -27, OpenTargetChat, x: 12, w: 88, bg: Teal, h: 28, accentHex: SoftGold, fontSize: 12);
            }
            else
            {
                Action(box, "Mesajlar", -27, OpenTargetChat, x: 104, w: 112, bg: Teal, h: 28, accentHex: Gold, fontSize: 13);
            }

            Action(box, "✕", 32, () =>
            {
                if (friendNotice) { friendNotice.gameObject.SetActive(false); UnityEngine.Object.Destroy(friendNotice.gameObject); friendNotice = null; }
            }, x: 152, w: 26, bg: Walnut, h: 24, accentHex: null, fontSize: 12);

            friendNotice = box;
            if (mobile) mobile.App.Say($"✉ {msg.senderName}: {previewText}");
            friendNoticeUntil = Time.unscaledTime + 8.5f;
            box.gameObject.SetActive(!finale);
            app.StartCoroutine(HideFriendNotice());
            app.board?.PlayChatPop();
            RefreshPauseFriendsLabel();
        }

        // ---- Oyun İçi (Maç Sırasında) Arkadaşlar, Profil ve 1'e 1 Mesajlaşma ----

        void BuildInGameFriendsCard(Transform overlay)
        {
            var fc = Surface(overlay, 0, 0, 608, 536, "120C09F7", radius: 16, rimHex: "E9C47E66", shadow: true, gradient: .06f);
            fc.GetComponent<Image>().raycastTarget = true;
            fc.gameObject.AddComponent<ClickShield>();
            Surface(fc, 0, 256, 120, 3, Gold, radius: 2, rimHex: null, gradient: 0f);
            fc.gameObject.SetActive(false);
            inGameFriendsCard = fc.gameObject;

            var live = fc.gameObject.AddComponent<InGameFriendsLiveUpdater>();
            live.Init(this, app.Friends, app.Messaging);
        }

        void RefreshPauseFriendsLabel()
        {
            if (!pauseFriendsBtn) return;
            int unread = app.Messaging?.TotalUnreadCount ?? 0;
            int reqs = app.Friends != null ? app.Friends.Incoming().Count : 0;
            int badge = unread + reqs;
            var txt = pauseFriendsBtn.GetComponentInChildren<Text>();
            if (txt) txt.text = badge > 0 ? $"Arkadaşlar / Mesajlar ({badge})" : "Arkadaşlar / Mesajlar";
        }

        void OpenInGameFriendsList(bool fromNotice = false)
        {
            if (!inGameFriendsCard) return;
            app.Friends?.BeginIfIdle(prefs.name);
            app.Messaging?.SetActivePeer(null);
            inGameFriendsMode = 0;
            inGameFriendsOpenedFromNotice = fromNotice;
            if (pauseCard) pauseCard.SetActive(false);
            if (inGameSettingsCard) inGameSettingsCard.SetActive(false);
            if (inGameControlsCard) inGameControlsCard.SetActive(false);
            inGameFriendsCard.SetActive(true);
            RenderInGameFriendsCard();
        }

        void OpenInGameFriendChat(FriendView friend, bool fromNotice = false)
        {
            if (!inGameFriendsCard || string.IsNullOrEmpty(friend.id)) return;
            app.Friends?.BeginIfIdle(prefs.name);
            inGameFriendsPeer = app.Friends?.FindFriend(friend.id) ?? friend;
            inGameFriendsMode = 1;
            inGameChatScroll = 0;
            inGameFriendsOpenedFromNotice = fromNotice;
            app.Messaging?.SetActivePeer(inGameFriendsPeer.id);
            if (pauseCard) pauseCard.SetActive(false);
            if (inGameSettingsCard) inGameSettingsCard.SetActive(false);
            if (inGameControlsCard) inGameControlsCard.SetActive(false);
            inGameFriendsCard.SetActive(true);
            RenderInGameFriendsCard();
            RefreshPauseFriendsLabel();
        }

        void OpenInGameFriendProfile(FriendView friend)
        {
            if (!inGameFriendsCard || string.IsNullOrEmpty(friend.id)) return;
            app.Messaging?.SetActivePeer(null);
            inGameFriendsPeer = app.Friends?.FindFriend(friend.id) ?? friend;
            inGameFriendsMode = 2;
            if (pauseCard) pauseCard.SetActive(false);
            if (inGameSettingsCard) inGameSettingsCard.SetActive(false);
            if (inGameControlsCard) inGameControlsCard.SetActive(false);
            inGameFriendsCard.SetActive(true);
            RenderInGameFriendsCard();
        }

        void OpenInGameFriendChatFromNotice(FriendView friend)
        {
            if (!resume || !inGameFriendsCard) return;
            if (ChatOpen) CloseChat(false);
            if (app.RadioOpen) app.SetRadioOpen(false);
            if (emoteWheel) emoteWheel.gameObject.SetActive(false);
            if (radioPanel) radioPanel.gameObject.SetActive(false);
            tabPeeking = false;
            resumeForScores = false;
            resume.SetActive(true);
            if (dot) dot.SetActive(false);
            app.board?.ClearHover();
            if (!Application.isBatchMode)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            OpenInGameFriendChat(friend, fromNotice: true);
        }

        void CloseInGameFriends(bool returnToGame)
        {
            app.Messaging?.SetActivePeer(null);
            inGameFriendsInput = null;
            inGameFriendsSend = null;
            if (inGameFriendsCard) inGameFriendsCard.SetActive(false);
            RefreshPauseFriendsLabel();
            if (returnToGame)
            {
                Lock();
            }
            else
            {
                if (pauseCard) pauseCard.SetActive(true);
            }
        }

        bool HandleInGameFriendsEscape()
        {
            if (!inGameFriendsCard || !inGameFriendsCard.activeSelf) return false;
            if (inGameFriendsMode != 0 && !inGameFriendsOpenedFromNotice)
            {
                OpenInGameFriendsList(false);
                return true;
            }
            CloseInGameFriends(returnToGame: inGameFriendsOpenedFromNotice);
            return true;
        }

        internal void RefreshInGameFriendsIfOpen()
        {
            RefreshPauseFriendsLabel();
            if (!inGameFriendsCard || !inGameFriendsCard.activeSelf) return;
            if (inGameFriendsMode == 1 && inGameFriendsInput && inGameFriendsInput.isFocused)
            {
                // Yazı yazarken InputField'i sıfırlamadan sadece mesaj alanını yenile.
                RenderInGameChatMessagesOnly();
                return;
            }
            RenderInGameFriendsCard();
        }

        Transform inGameChatLogHost;
        Button inGameChatOlderBtn, inGameChatNewerBtn;

        void RenderInGameFriendsCard()
        {
            if (!inGameFriendsCard) return;
            if (inGameFriendsContent)
            {
                inGameFriendsContent.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(inGameFriendsContent.gameObject);
            }
            inGameFriendsInput = null;
            inGameFriendsSend = null;
            inGameChatLogHost = null;
            inGameChatOlderBtn = inGameChatNewerBtn = null;

            inGameFriendsContent = Rect(inGameFriendsCard.transform, 0, 0, 588, 512);
            if (inGameFriendsMode == 0) RenderInGameFriendsList(inGameFriendsContent);
            else if (inGameFriendsMode == 1) RenderInGameFriendChat(inGameFriendsContent);
            else RenderInGameFriendProfile(inGameFriendsContent);
        }

        void RenderInGameFriendsList(Transform root)
        {
            var hub = app.Friends;
            Label(root, "ARKADAŞLAR VE MESAJLAR", -56, 224, 19, 430, Cream, 30, FontStyle.Bold).alignment = TextAnchor.MiddleLeft;
            Action(root, "Oyuna Dön", 224, () => CloseInGameFriends(returnToGame: true), x: 222, w: 120, bg: Pine, h: 32, accentHex: Gold, fontSize: 13);
            Box(root, 0, 198, 556, 1f, "E9C47E33");

            if (hub == null || hub.Status != FriendsHub.State.Ready)
            {
                Label(root, hub?.Status == FriendsHub.State.Failed ? hub.Error : "Arkadaş listesi yükleniyor…",
                    0, 24, 15, 520, MutedCream, 64, FontStyle.Bold);
                Action(root, "← Menüye Dön", -222, () => CloseInGameFriends(returnToGame: false), x: 0, w: 220, bg: Walnut, h: 38, accentHex: SoftGold, fontSize: 14);
                return;
            }

            var friends = hub.Friends();
            string summary = friends.Count == 0
                ? "Henüz arkadaşın yok. Ana menüdeki Arkadaşlar sayfasından ekleyebilirsin."
                : $"Arkadaş: {friends.Count}   ·   Çevrimiçi: {friends.Count(f => f.online)}   ·   İsme tıklayıp profili gör";
            Label(root, summary, 0, 174, 12, 552, HudAccent, 22);

            const int perPage = 6;
            int pages = Mathf.Max(1, (friends.Count + perPage - 1) / perPage);
            inGameFriendsPage = Mathf.Clamp(inGameFriendsPage, 0, pages - 1);
            var shown = friends.Skip(inGameFriendsPage * perPage).Take(perPage).ToList();

            for (int i = 0; i < shown.Count; i++)
            {
                var f = shown[i];
                float y = 128 - i * 54f;
                var row = Surface(root, 0, y, 556, 46, "1A130EE8", radius: 9, rimHex: "E9C47E28", gradient: .04f);

                Label(row, "●", -260, 0, 14, 20, f.online ? "5BE38A" : "8A7F73", 24);

                // Tıklanabilir isim + durum: arkadaş profilini açar.
                var profileArea = Rect(row, -68, 0, 344, 42);
                var pHit = profileArea.gameObject.AddComponent<Image>();
                pHit.color = Color.clear;
                pHit.raycastTarget = true;
                var pBtn = profileArea.gameObject.AddComponent<Button>();
                pBtn.targetGraphic = pHit;
                pBtn.transition = Selectable.Transition.None;
                pBtn.onClick.AddListener(() => OpenInGameFriendProfile(f));

                var nameLbl = Label(profileArea, f.name, 0, 9, 15, 336, Cream, 22, FontStyle.Bold);
                nameLbl.alignment = TextAnchor.MiddleLeft;
                string previewLine = app.Messaging?.LastPreview(f.id);
                string sub = !string.IsNullOrEmpty(previewLine)
                    ? previewLine
                    : (f.online ? "çevrimiçi · " + (f.status ?? "Menüde") : f.lastSeen);
                var subLbl = Label(profileArea, sub, 0, -10, 11, 336, f.online ? "9BE3B0" : HudMuted, 18);
                subLbl.alignment = TextAnchor.MiddleLeft;

                int unread = app.Messaging?.UnreadCount(f.id) ?? 0;
                Action(row, "Profil", 0, () => OpenInGameFriendProfile(f),
                    x: 132, w: 66, bg: Walnut, h: 32, accentHex: SoftGold, fontSize: 12);
                Action(row, unread > 0 ? $"✉ ({unread})" : "✉ Mesaj", 0, () => OpenInGameFriendChat(f, false),
                    x: 222, w: 98, bg: unread > 0 ? Crimson : Teal, h: 32, accentHex: Gold, fontSize: 12);
            }

            if (pages > 1)
            {
                Action(root, "◀", -222, () => { inGameFriendsPage--; RenderInGameFriendsCard(); }, x: -248, w: 48, bg: Walnut, h: 36, accentHex: null, fontSize: 14);
                Action(root, "▶", -222, () => { inGameFriendsPage++; RenderInGameFriendsCard(); }, x: -192, w: 48, bg: Walnut, h: 36, accentHex: null, fontSize: 14);
            }
            Action(root, "← Menüye Dön", -222, () => CloseInGameFriends(returnToGame: false), x: 0, w: 186, bg: Walnut, h: 38, accentHex: SoftGold, fontSize: 14);
            Action(root, "↻ Yenile", -222, async () =>
            {
                string err = await hub.Refresh();
                if (err != null) Toast(err);
                RenderInGameFriendsCard();
            }, x: 214, w: 112, bg: Teal, h: 38, accentHex: SoftGold, fontSize: 13);
        }

        void RenderInGameFriendChat(Transform root)
        {
            var f = app.Friends?.FindFriend(inGameFriendsPeer.id) ?? inGameFriendsPeer;
            inGameFriendsPeer = f;
            var msgSvc = app.Messaging;

            var nameLbl = Label(root, $"✉  {f.name}", -106, 228, 18, 336, Cream, 26, FontStyle.Bold);
            nameLbl.alignment = TextAnchor.MiddleLeft;
            var statusLbl = Label(root, f.online ? "● Çevrimiçi" + (string.IsNullOrEmpty(f.status) ? "" : " · " + f.status) : "● " + (f.lastSeen ?? "Çevrimdışı"),
                -106, 206, 11, 336, f.online ? "9BE3B0" : HudMuted, 18);
            statusLbl.alignment = TextAnchor.MiddleLeft;

            Action(root, "Profil", 220, () => OpenInGameFriendProfile(f), x: 96, w: 72, bg: Walnut, h: 30, accentHex: SoftGold, fontSize: 12);
            Action(root, "← Liste", 220, () => OpenInGameFriendsList(false), x: 174, w: 74, bg: Walnut, h: 30, accentHex: SoftGold, fontSize: 12);
            Action(root, "Oyuna Dön", 220, () => CloseInGameFriends(returnToGame: true), x: 252, w: 72, bg: Pine, h: 30, accentHex: Gold, fontSize: 11);
            Box(root, 0, 190, 556, 1f, "E9C47E33");

            inGameChatOlderBtn = Action(root, "▲ Eski", -154, () => { inGameChatScroll += 3; RenderInGameChatMessagesOnly(); },
                x: -222, w: 96, bg: Walnut, h: 28, accentHex: null, fontSize: 12);
            inGameChatNewerBtn = Action(root, "▼ Yeni", -154, () => { inGameChatScroll = Mathf.Max(0, inGameChatScroll - 3); RenderInGameChatMessagesOnly(); },
                x: -118, w: 96, bg: Walnut, h: 28, accentHex: null, fontSize: 12);

            if (app.Online && !string.IsNullOrEmpty(app.TableCode))
            {
                string gameName = RoomRules.GameNames[Mathf.Clamp(app.View?.game ?? prefs.rules.Game, 0, RoomRules.GameNames.Length - 1)];
                Action(root, $"Oda Kodu Gönder ({app.TableCode})", -154, async () =>
                {
                    if (msgSvc == null) return;
                    string err = await msgSvc.SendRoomInviteAsync(f.id, f.name, prefs.name, app.TableCode, gameName);
                    Toast(err ?? $"Oda kodu {f.name} adlı arkadaşına gönderildi.");
                    RenderInGameChatMessagesOnly();
                }, x: 156, w: 236, bg: Teal, h: 28, accentHex: Gold, fontSize: 12);
            }

            // Mesaj yazma satırı
            var inputSurf = Surface(root, -64, -210, 424, 42, "1B1410F8", radius: 9, rimHex: "E9C47E77", gradient: .04f);
            inputSurf.GetComponent<Image>().raycastTarget = true;
            var inp = inputSurf.gameObject.AddComponent<InputField>();
            inp.targetGraphic = inputSurf.GetComponent<Image>();
            var inpTxt = Label(inputSurf, "", 0, 0, 14, 404, Cream, 36);
            inpTxt.alignment = TextAnchor.MiddleLeft;
            inp.textComponent = inpTxt;
            var inpPh = Label(inputSurf, "Mesajını yaz ve Enter'a bas…", 0, 0, 13, 404, HudMuted, 36, FontStyle.Italic);
            inpPh.alignment = TextAnchor.MiddleLeft;
            inp.placeholder = inpPh;
            inp.characterLimit = MessagingService.MaxMessageLength;
            inGameFriendsInput = inp;

            async void SendNow()
            {
                if (msgSvc == null || !inGameFriendsInput) return;
                string txt = inGameFriendsInput.text;
                if (string.IsNullOrWhiteSpace(txt)) return;
                inGameFriendsInput.text = "";
                inGameChatScroll = 0;
                string err = await msgSvc.SendTextAsync(f.id, f.name, prefs.name, txt);
                if (err != null) Toast(err);
                RenderInGameChatMessagesOnly();
                if (inGameFriendsInput)
                {
                    inGameFriendsInput.Select();
                    inGameFriendsInput.ActivateInputField();
                }
            }
            inGameFriendsSend = SendNow;
            Action(root, "Gönder", -210, SendNow, x: 214, w: 118, bg: Pine, h: 42, accentHex: Gold, fontSize: 15);

            RenderInGameChatMessagesOnly();
            inp.Select();
            inp.ActivateInputField();
        }

        void RenderInGameChatMessagesOnly()
        {
            if (!inGameFriendsContent || inGameFriendsMode != 1) return;
            if (inGameChatLogHost)
            {
                inGameChatLogHost.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(inGameChatLogHost.gameObject);
            }
            inGameChatLogHost = Surface(inGameFriendsContent, 0, 22, 556, 316, "0B0806B8", radius: 10, rimHex: "E9C47E22", gradient: 0f);

            var msgSvc = app.Messaging;
            var all = msgSvc != null ? msgSvc.GetMessages(inGameFriendsPeer.id) : Array.Empty<FriendMessage>();
            const int visibleRows = 6;
            if (all.Count == 0)
            {
                Label(inGameChatLogHost, "Henüz mesaj yok.\nAşağıdan mesaj yazıp arkadaşınla konuşabilirsin.",
                    0, 0, 14, 500, HudMuted, 64, FontStyle.Italic);
                if (inGameChatOlderBtn) inGameChatOlderBtn.gameObject.SetActive(false);
                if (inGameChatNewerBtn) inGameChatNewerBtn.gameObject.SetActive(false);
                return;
            }

            int maxOffset = Mathf.Max(0, all.Count - visibleRows);
            inGameChatScroll = Mathf.Clamp(inGameChatScroll, 0, maxOffset);
            if (inGameChatOlderBtn) inGameChatOlderBtn.gameObject.SetActive(inGameChatScroll < maxOffset);
            if (inGameChatNewerBtn) inGameChatNewerBtn.gameObject.SetActive(inGameChatScroll > 0);

            int start = Mathf.Max(0, all.Count - visibleRows - inGameChatScroll);
            int count = Mathf.Min(visibleRows, all.Count - start);
            for (int i = 0; i < count; i++)
            {
                var m = all[start + i];
                float y = 128 - i * 50f;
                var row = Rect(inGameChatLogHost, 0, y, 536, 46);
                Box(row, 0, -22, 526, 1f, "FFFFFF12");

                string time = MessagingService.FormatTime(m.sentAtUtc);
                string head = m.incoming ? $"{m.senderName}  ·  {time}" : $"Sen  ·  {time}";
                var align = m.incoming ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
                var headLbl = Label(row, head, 0, 12, 11, 520, m.incoming ? Gold : "7CE6B8", 18, FontStyle.Bold);
                headLbl.alignment = align;
                var bodyLbl = Label(row, m.text, 0, -7, 13, 520, Cream, 24);
                bodyLbl.alignment = align;
                bodyLbl.resizeTextForBestFit = true;
                bodyLbl.resizeTextMinSize = 10;
                bodyLbl.resizeTextMaxSize = 13;
            }
        }

        void RenderInGameFriendProfile(Transform root)
        {
            var f = app.Friends?.FindFriend(inGameFriendsPeer.id) ?? inGameFriendsPeer;
            inGameFriendsPeer = f;
            var p = f.profile;

            Label(root, f.name, -92, 224, 20, 360, Cream, 30, FontStyle.Bold).alignment = TextAnchor.MiddleLeft;
            Action(root, "← Liste", 224, () => OpenInGameFriendsList(false), x: 148, w: 84, bg: Walnut, h: 32, accentHex: SoftGold, fontSize: 13);
            Action(root, "Oyuna Dön", 224, () => CloseInGameFriends(returnToGame: true), x: 238, w: 88, bg: Pine, h: 32, accentHex: Gold, fontSize: 12);
            Box(root, 0, 198, 556, 1f, "E9C47E33");

            var panel = Surface(root, 0, 12, 556, 336, "0B0806B8", radius: 11, rimHex: "E9C47E28", gradient: 0f);
            if (f.online && p.available)
            {
                string avatarName = AvatarNames[Mathf.Clamp(p.avatar, 0, AvatarNames.Length - 1)];
                Label(panel, $"● Çevrimiçi  ·  {f.status ?? "Menüde"}  ·  {avatarName}", 0, 136, 14, 520, "9BE3B0", 24, FontStyle.Bold);
                Label(panel, $"Toplam {p.totalMatches} maç  ·  {p.totalWins} galibiyet  ·  Başarı %{p.WinRatePercent}",
                    0, 108, 14, 520, Gold, 24, FontStyle.Bold);
                Box(panel, 0, 88, 512, 1f, "E9C47E28");

                void Row(float y, string lbl, string val, string col = Cream)
                {
                    Label(panel, lbl, -8, y, 14, 500, MutedCream, 28).alignment = TextAnchor.MiddleLeft;
                    Label(panel, val, 8, y, 15, 500, col, 28, FontStyle.Bold).alignment = TextAnchor.MiddleRight;
                    Box(panel, 0, y - 20, 512, 1f, "FFFFFF12");
                }

                Row(56,  "Güncel Bakiye (Para)", FormatMoney((int)Math.Min(int.MaxValue, p.balance)), "7CE6B8");
                Row(12,  "Arkadaş Sayısı", p.friendCount.ToString(), Cream);
                Row(-32, "Okey 101  (Maç / Gal. / En İyi)", $"{p.okeyMatches}  /  {p.okeyWins}  /  {p.bestOpen}", Cream);
                Row(-76, "Pişti  (Maç / Gal. / Pişti)", $"{p.pistiMatches}  /  {p.pistiWins}  /  {p.pistiCount}", "FFD166");
                Row(-120,"Türk Daması  (Maç / Gal. / Ber.)", $"{p.damaMatches}  /  {p.damaWins}  /  {p.damaDraws}", Cream);
            }
            else if (!f.online)
            {
                Label(panel, "●  Çevrimdışı", 0, 44, 18, 480, HudMuted, 30, FontStyle.Bold);
                Label(panel, f.lastSeen ?? "Çevrimdışı", 0, 14, 14, 480, MutedCream, 24);
                Label(panel, "Canlı istatistikler, güncel bakiye (para) ve arkadaş sayısı\nyalnızca oyuncu çevrimiçiyken görüntülenir.",
                    0, -34, 14, 500, HudMuted, 56, FontStyle.Italic);
            }
            else
            {
                Label(panel, "●  Çevrimiçi", 0, 44, 18, 480, "9BE3B0", 30, FontStyle.Bold);
                Label(panel, "Canlı profil verisi henüz alınamadı.", 0, -4, 14, 480, HudMuted, 36, FontStyle.Italic);
            }

            Action(root, "✉  Mesaj Gönder", -202, () => OpenInGameFriendChat(f, false), x: 0, w: 260, bg: Pine, h: 42, accentHex: Gold, fontSize: 15);
        }
    }

    // Kart içi tıklamaların üstteki overlay (resume) butonuna bubble edip menüyü kapatmasını engeller.
    internal sealed class ClickShield : MonoBehaviour, IPointerClickHandler, IPointerDownHandler
    {
        public void OnPointerClick(PointerEventData e) { }
        public void OnPointerDown(PointerEventData e) { }
    }

    // Oyun içi Arkadaşlar / Mesajlar kartı açıkken gelen mesaj ve durum güncellemelerini canlı yansıtır ve Enter'ı dinler.
    internal sealed class InGameFriendsLiveUpdater : MonoBehaviour
    {
        Interface ui;
        FriendsHub hub;
        MessagingService messaging;
        bool dirty;

        public void Init(Interface ui, FriendsHub hub, MessagingService messaging)
        {
            this.ui = ui;
            this.hub = hub;
            this.messaging = messaging;
            if (hub) hub.Changed += MarkDirty;
            if (messaging != null) messaging.Changed += MarkDirty;
        }

        void MarkDirty() => dirty = true;

        void Update()
        {
            if (dirty)
            {
                dirty = false;
                ui?.RefreshInGameFriendsIfOpen();
            }
            var kb = Keyboard.current;
            if (kb != null && ui != null && ui.TrySubmitInGameFriendChat(kb))
                return;
        }

        void OnDestroy()
        {
            if (hub) hub.Changed -= MarkDirty;
            if (messaging != null) messaging.Changed -= MarkDirty;
        }
    }

    public sealed partial class Interface
    {
        internal bool TrySubmitInGameFriendChat(Keyboard kb)
        {
            if (!inGameFriendsCard || !inGameFriendsCard.activeSelf || inGameFriendsMode != 1) return false;
            if (!inGameFriendsInput || !inGameFriendsInput.isFocused) return false;
            if (!kb.enterKey.wasPressedThisFrame && !kb.numpadEnterKey.wasPressedThisFrame) return false;
            inGameFriendsSend?.Invoke();
            return true;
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
