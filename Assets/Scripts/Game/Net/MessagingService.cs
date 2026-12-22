using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Unity.Services.Friends;
using UnityEngine;

namespace Okey.Game
{
    /// <summary>Unity Friends MessageAsync/MessageReceived üzerinden giden JSON mesaj yükü.</summary>
    [Serializable]
    public sealed class FriendChatPayload
    {
        public string text;
        public string roomCode;
        public string gameName;
        public string senderName;
        public string sentAtUtc;
    }

    /// <summary>Tek bir arkadaş mesajı kaydı (gelen veya giden, isteğe bağlı Oda Kodu davetiyle).</summary>
    [Serializable]
    public sealed class FriendMessage
    {
        public string peerId;
        public string senderName;
        public string text;
        public string roomCode;
        public string gameName;
        public string sentAtUtc;
        public bool incoming;

        public bool HasRoomInvite => !string.IsNullOrEmpty(roomCode);
    }

    [Serializable]
    public sealed class FriendThreadData
    {
        public string peerId;
        public string peerName;
        public int unread;
        public List<FriendMessage> messages = new();
    }

    [Serializable]
    public sealed class FriendChatStoreData
    {
        public List<FriendThreadData> threads = new();
    }

    /// <summary>Birim testleri için soyut mesaj taşıyıcı arayüzü.</summary>
    public interface IFriendMessageTransport
    {
        bool IsReady { get; }
        string NotReadyReason { get; }
        Task SendAsync(string targetUserId, FriendChatPayload payload);
    }

    internal sealed class UnityFriendsMessageTransport : IFriendMessageTransport
    {
        readonly FriendsHub hub;
        public UnityFriendsMessageTransport(FriendsHub hub) => this.hub = hub;
        public bool IsReady => hub != null && hub.Status == FriendsHub.State.Ready;
        public string NotReadyReason => hub?.Error ?? "Arkadaş servisi henüz hazır değil.";

        public Task SendAsync(string targetUserId, FriendChatPayload payload)
        {
            return FriendsService.Instance.MessageAsync(targetUserId, payload);
        }
    }

    /// <summary>
    /// Arkadaşlar arası 1-on-1 metin mesajlaşma ve hızlı Oda Kodu paylaşım servisi.
    /// Unity Gaming Services Friends (IMessagingService) üzerinden çalışır ve konuşma geçmişini yerel saklar.
    /// </summary>
    public sealed class MessagingService
    {
        public const int MaxMessageLength = 200;
        public const int MaxMessagesPerThread = 40;
        const string PrefKey = "okey_friend_messages_v1";

        readonly IFriendMessageTransport transport;
        readonly bool persist;
        readonly Dictionary<string, FriendThreadData> threads = new(StringComparer.Ordinal);
        string activePeerId;

        public event Action Changed;
        public event Action<FriendMessage> MessageArrived;

        public MessagingService(FriendsHub hub)
            : this(new UnityFriendsMessageTransport(hub), persist: !Application.isBatchMode) { }

        public MessagingService(IFriendMessageTransport transport, bool persist = false, FriendChatStoreData initial = null)
        {
            this.transport = transport;
            this.persist = persist;
            var loaded = initial ?? (persist ? Load() : new FriendChatStoreData());
            if (loaded?.threads != null)
            {
                foreach (var t in loaded.threads)
                {
                    if (t == null || string.IsNullOrEmpty(t.peerId)) continue;
                    t.messages ??= new List<FriendMessage>();
                    threads[t.peerId] = t;
                }
            }
        }

        public int TotalUnreadCount => threads.Values.Sum(t => Math.Max(0, t.unread));

        public int UnreadCount(string peerId) =>
            !string.IsNullOrEmpty(peerId) && threads.TryGetValue(peerId, out var t) ? Math.Max(0, t.unread) : 0;

        public IReadOnlyList<FriendMessage> GetMessages(string peerId) =>
            !string.IsNullOrEmpty(peerId) && threads.TryGetValue(peerId, out var t)
                ? t.messages : (IReadOnlyList<FriendMessage>)Array.Empty<FriendMessage>();

        public string LastPreview(string peerId)
        {
            if (string.IsNullOrEmpty(peerId) || !threads.TryGetValue(peerId, out var t) || t.messages.Count == 0)
                return null;
            var last = t.messages[t.messages.Count - 1];
            string body = last.HasRoomInvite ? $"Masa daveti ({last.roomCode})" : last.text;
            if (body.Length > 34) body = body.Substring(0, 33) + "…";
            return (last.incoming ? "" : "Sen: ") + body;
        }

        public void SetActivePeer(string peerId)
        {
            activePeerId = string.IsNullOrEmpty(peerId) ? null : peerId;
            if (!string.IsNullOrEmpty(activePeerId)) MarkRead(activePeerId);
        }

        public void MarkRead(string peerId)
        {
            if (string.IsNullOrEmpty(peerId) || !threads.TryGetValue(peerId, out var t) || t.unread == 0) return;
            t.unread = 0;
            Save();
            Changed?.Invoke();
        }

        public async Task<string> SendTextAsync(string peerId, string peerName, string senderName, string rawText)
        {
            string clean = SanitizeText(rawText);
            if (clean.Length == 0) return "Boş mesaj gönderilemez.";
            return await SendPayloadAsync(peerId, peerName, new FriendChatPayload
            {
                text = clean,
                senderName = string.IsNullOrWhiteSpace(senderName) ? "Oyuncu" : senderName.Trim(),
                sentAtUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
            });
        }

        public async Task<string> SendRoomInviteAsync(string peerId, string peerName, string senderName, string roomCode, string gameName)
        {
            string code = RelayConnector.NormalizeCode(roomCode);
            if (string.IsNullOrEmpty(code)) return "Geçerli bir oda kodu yok.";
            string game = string.IsNullOrWhiteSpace(gameName) ? "Kahvehane" : gameName.Trim();
            return await SendPayloadAsync(peerId, peerName, new FriendChatPayload
            {
                text = $"{game} masasına davet! Oda Kodu: {code}",
                roomCode = code,
                gameName = game,
                senderName = string.IsNullOrWhiteSpace(senderName) ? "Oyuncu" : senderName.Trim(),
                sentAtUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
            });
        }

        async Task<string> SendPayloadAsync(string peerId, string peerName, FriendChatPayload payload)
        {
            if (string.IsNullOrEmpty(peerId)) return "Geçersiz arkadaş seçimi.";
            if (transport == null || !transport.IsReady) return transport?.NotReadyReason ?? "Arkadaş servisi hazır değil.";
            try
            {
                await transport.SendAsync(peerId, payload);
            }
            catch (Exception e)
            {
                return FriendsHub.Describe(e);
            }

            var thread = GetOrCreateThread(peerId, peerName);
            Append(thread, new FriendMessage
            {
                peerId = peerId,
                senderName = payload.senderName,
                text = payload.text,
                roomCode = payload.roomCode,
                gameName = payload.gameName,
                sentAtUtc = payload.sentAtUtc,
                incoming = false
            });
            Save();
            Changed?.Invoke();
            return null;
        }

        public void ReceiveIncoming(string senderId, string fallbackSenderName, FriendChatPayload payload)
        {
            if (string.IsNullOrEmpty(senderId) || payload == null) return;
            string cleanText = SanitizeText(payload.text);
            string code = RelayConnector.NormalizeCode(payload.roomCode);
            if (cleanText.Length == 0 && code.Length == 0) return;
            if (cleanText.Length == 0) cleanText = $"Oda Kodu: {code}";

            string who = !string.IsNullOrWhiteSpace(payload.senderName) ? payload.senderName.Trim()
                : !string.IsNullOrWhiteSpace(fallbackSenderName) ? fallbackSenderName.Trim() : "Arkadaşın";
            var msg = new FriendMessage
            {
                peerId = senderId,
                senderName = who,
                text = cleanText,
                roomCode = code.Length > 0 ? code : null,
                gameName = string.IsNullOrWhiteSpace(payload.gameName) ? null : payload.gameName.Trim(),
                sentAtUtc = string.IsNullOrWhiteSpace(payload.sentAtUtc)
                    ? DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture) : payload.sentAtUtc,
                incoming = true
            };

            var thread = GetOrCreateThread(senderId, who);
            Append(thread, msg);
            if (!string.Equals(activePeerId, senderId, StringComparison.Ordinal))
                thread.unread++;
            Save();
            MessageArrived?.Invoke(msg);
            Changed?.Invoke();
        }

        FriendThreadData GetOrCreateThread(string peerId, string peerName)
        {
            if (!threads.TryGetValue(peerId, out var t))
            {
                t = new FriendThreadData { peerId = peerId, peerName = peerName ?? "Arkadaş" };
                threads[peerId] = t;
            }
            else if (!string.IsNullOrWhiteSpace(peerName))
            {
                t.peerName = peerName;
            }
            return t;
        }

        static void Append(FriendThreadData thread, FriendMessage msg)
        {
            thread.messages.Add(msg);
            while (thread.messages.Count > MaxMessagesPerThread)
                thread.messages.RemoveAt(0);
        }

        public static string SanitizeText(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            var sb = new StringBuilder(Math.Min(raw.Length, MaxMessageLength));
            foreach (char c in raw.Trim())
            {
                if (char.IsControl(c) || c == '<' || c == '>') continue;
                sb.Append(c);
                if (sb.Length >= MaxMessageLength) break;
            }
            return sb.ToString().Trim();
        }

        public static string FormatTime(string isoUtc)
        {
            if (DateTime.TryParse(isoUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt))
                return dt.ToLocalTime().ToString("HH:mm");
            return "";
        }

        public string Serialize()
        {
            var data = new FriendChatStoreData { threads = threads.Values.ToList() };
            return JsonUtility.ToJson(data);
        }

        public static FriendChatStoreData Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new FriendChatStoreData();
            try { return JsonUtility.FromJson<FriendChatStoreData>(json) ?? new FriendChatStoreData(); }
            catch (ArgumentException) { return new FriendChatStoreData(); }
        }

        FriendChatStoreData Load() => Deserialize(PlayerPrefs.GetString(PrefKey, ""));

        void Save()
        {
            if (!persist) return;
            PlayerPrefs.SetString(PrefKey, Serialize());
            PlayerPrefs.Save();
        }
    }
}
