using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Friends;
using Unity.Services.Friends.Exceptions;
using Unity.Services.Friends.Models;
using UnityEngine;

namespace Okey.Game
{
    // Arkadaşın durum ve canlı profil bilgisi (Unity Friends "activity"):
    // menüde/masada durumu, online masa kodu, kalp atışı ve çevrimiçi canlı profil özeti.
    [Serializable]
    public class FriendActivity
    {
        public string status;
        public string code;
        public string at; // ISO-8601 UTC; her kalp atışında yenilenir
        public bool hasProfile;
        public int avatar;
        public int totalMatches;
        public int totalWins;
        public int okeyMatches;
        public int okeyWins;
        public int bestOpen;
        public int pistiMatches;
        public int pistiWins;
        public int pistiCount;
        public int damaMatches;
        public int damaWins;
        public int damaDraws;
        public long balance;
        public int friendCount;
    }

    public struct FriendProfile
    {
        public bool available;
        public int avatar;
        public int totalMatches, totalWins;
        public int okeyMatches, okeyWins, bestOpen;
        public int pistiMatches, pistiWins, pistiCount;
        public int damaMatches, damaWins, damaDraws;
        public long balance;
        public int friendCount;

        public int WinRatePercent => totalMatches > 0 ? Mathf.RoundToInt(100f * totalWins / totalMatches) : 0;
    }

    public struct FriendView
    {
        public string id, name, status, code, lastSeen;
        public bool online;
        public FriendProfile profile;
    }

    // Saf yardımcılar (test edilebilir): ad temizleme, çevrimiçi kararı, "son görülme" metni.
    public static class FriendText
    {
        public const double OnlineWindowMinutes = 3; // kalp atışı 60 sn; 3 dk gelmezse çevrimdışı sayılır

        public static string SanitizeName(string name)
        {
            var sb = new StringBuilder();
            foreach (char c in (name ?? "").Trim())
            {
                if (char.IsWhiteSpace(c)) { if (sb.Length > 0 && sb[sb.Length - 1] != '_') sb.Append('_'); }
                else if (char.IsLetterOrDigit(c) || c == '_' || c == '-') sb.Append(c);
                if (sb.Length >= 20) break;
            }
            string s = sb.ToString().Trim('_');
            return s.Length == 0 ? "Oyuncu" : s;
        }

        public static string Ascii(string s)
        {
            var map = new Dictionary<char, char>
            {
                ['ç'] = 'c', ['ğ'] = 'g', ['ı'] = 'i', ['ö'] = 'o', ['ş'] = 's', ['ü'] = 'u',
                ['Ç'] = 'C', ['Ğ'] = 'G', ['İ'] = 'I', ['Ö'] = 'O', ['Ş'] = 'S', ['Ü'] = 'U',
            };
            var sb = new StringBuilder();
            foreach (char c in s ?? "")
            {
                char m = map.TryGetValue(c, out var r) ? r : c;
                if (m < 128) sb.Append(m);
            }
            return sb.Length == 0 ? "Oyuncu" : sb.ToString();
        }

        public static DateTime Utc(DateTime t) =>
            t.Kind == DateTimeKind.Local ? t.ToUniversalTime() : DateTime.SpecifyKind(t, DateTimeKind.Utc);

        public static bool IsOnline(bool availableOnline, DateTime lastSeenUtc, DateTime nowUtc) =>
            availableOnline && lastSeenUtc.Year >= 2000 && (nowUtc - lastSeenUtc).TotalMinutes <= OnlineWindowMinutes;

        public static string LastSeen(DateTime lastSeenUtc, DateTime nowUtc)
        {
            if (lastSeenUtc.Year < 2000) return "henüz görülmedi";
            var d = nowUtc - lastSeenUtc;
            if (d.TotalMinutes < 1) return "son görülme az önce";
            if (d.TotalMinutes < 60) return $"son görülme {(int)d.TotalMinutes} dk önce";
            if (d.TotalHours < 24) return $"son görülme {(int)d.TotalHours} saat önce";
            if (d.TotalDays < 2) return "son görülme dün";
            if (d.TotalDays < 7) return $"son görülme {(int)d.TotalDays} gün önce";
            return $"son görülme {lastSeenUtc.ToLocalTime():dd.MM.yyyy}";
        }
    }

    // Unity Friends ile kodla arkadaş ekleme, istekler ve "son görülme". Kod = Unity oyuncu adı (Ad#1234).
    // Oyun açıkken 60 sn'de bir durum (menüde / masada / online masa kodu) bildirilir.
    public sealed class FriendsHub : MonoBehaviour
    {
        public enum State { Off, Starting, Ready, Failed }

        public State Status { get; private set; }
        public string Error { get; private set; }
        public string MyCode { get; private set; }
        public event Action Changed;
        public event Action<FriendView> FriendAlert;
        public event Action<string, string, FriendChatPayload> IncomingChat;

        readonly Dictionary<string, (bool online, string code)> knownFriends = new();
        bool seededAlerts;

        Bootstrap app;
        float nextBeat;
        string lastStatus;
        bool hooked, beating;

        void NotifyChanged()
        {
            CheckAlerts();
            Changed?.Invoke();
        }

        void CheckAlerts()
        {
            if (Status != State.Ready) return;
            var list = Friends();
            if (!seededAlerts)
            {
                seededAlerts = true;
                foreach (var f in list)
                    if (!string.IsNullOrEmpty(f.id)) knownFriends[f.id] = (f.online, f.code);
                return;
            }
            foreach (var f in list)
            {
                if (string.IsNullOrEmpty(f.id)) continue;
                bool had = knownFriends.TryGetValue(f.id, out var prev);
                knownFriends[f.id] = (f.online, f.code);
                if (!f.online) continue;
                bool cameOnline = !had || !prev.online;
                bool openedTable = !string.IsNullOrEmpty(f.code) && !string.Equals(prev.code, f.code, StringComparison.OrdinalIgnoreCase);
                if (cameOnline || openedTable)
                    FriendAlert?.Invoke(f);
            }
        }

        public static FriendsHub Attach(Bootstrap app)
        {
            var hub = app.gameObject.AddComponent<FriendsHub>();
            hub.app = app;
            return hub;
        }

        public void BeginIfIdle(string displayName)
        {
            if (Status == State.Off) Begin(displayName);
        }

        public async void Begin(string displayName)
        {
            if (Status == State.Starting || Application.isBatchMode) return;
            Status = State.Starting;
            Error = null;
            Changed?.Invoke();
            try
            {
                await RelayConnector.EnsureSignedInAsync();
                await EnsureName(displayName);
                if (!hooked)
                {
                    await FriendsService.Instance.InitializeAsync(new Unity.Services.Friends.Options.InitializeOptions()
                        .WithEvents(true).WithMemberPresence(true).WithMemberProfile(true));
                    FriendsService.Instance.RelationshipAdded += _ => NotifyChanged();
                    FriendsService.Instance.RelationshipDeleted += _ => NotifyChanged();
                    FriendsService.Instance.PresenceUpdated += _ => NotifyChanged();
                    FriendsService.Instance.MessageReceived += OnFriendMessage;
                    hooked = true;
                }
                Status = State.Ready;
                nextBeat = 0;
            }
            catch (Exception e)
            {
                Debug.LogWarning("OKEY arkadaşlar " + e);
                Status = State.Failed;
                Error = Describe(e);
            }
            NotifyChanged();
        }

        async Task EnsureName(string displayName)
        {
            string wanted = FriendText.SanitizeName(displayName);
            string current = AuthenticationService.Instance.PlayerName;
            if (string.IsNullOrEmpty(current))
            {
                try { current = await AuthenticationService.Instance.GetPlayerNameAsync(false); }
                catch (Exception) { current = null; }
            }
            string baseName = current?.Split('#')[0];
            if (baseName != wanted && baseName != FriendText.Ascii(wanted))
            {
                try { current = await AuthenticationService.Instance.UpdatePlayerNameAsync(wanted); }
                catch (Exception) { current = await AuthenticationService.Instance.UpdatePlayerNameAsync(FriendText.Ascii(wanted)); }
            }
            MyCode = current;
        }

        public static string Describe(Exception e)
        {
            if (e is FriendsServiceException f)
            {
                if (f.StatusCode == HttpStatusCode.Forbidden || f.StatusCode == HttpStatusCode.NotFound ||
                    f.StatusCode == HttpStatusCode.Unauthorized)
                    return "Arkadaş servisi bu projede kapalı. Unity Cloud panelinde Friends servisini açın.";
                return "Arkadaş servisi hata verdi: " + f.Message;
            }
            if (e is RequestFailedException r && r.ErrorCode == CommonErrorCodes.TransportError)
                return "İnternet bağlantısı yok veya Unity servislerine ulaşılamadı.";
            if (e is RequestFailedException)
                return "Unity servislerine bağlanılamadı. İnternet bağlantını kontrol et.";
            return "Arkadaş listesi açılamadı: " + e.Message;
        }

        IReadOnlyList<Relationship> List(Func<IFriendsService, IReadOnlyList<Relationship>> pick)
        {
            if (Status != State.Ready) return Array.Empty<Relationship>();
            try { return pick(FriendsService.Instance) ?? (IReadOnlyList<Relationship>)Array.Empty<Relationship>(); }
            catch (Exception) { return Array.Empty<Relationship>(); }
        }

        public string FriendName(string memberId)
        {
            if (string.IsNullOrEmpty(memberId)) return null;
            foreach (var r in List(s => s.Friends))
                if (r.Member?.Id == memberId) return r.Member.Profile?.Name;
            return null;
        }

        void OnFriendMessage(Unity.Services.Friends.Notifications.IMessageReceivedEvent e)
        {
            if (e == null || string.IsNullOrEmpty(e.UserId)) return;
            FriendChatPayload payload = null;
            try { payload = e.GetAs<FriendChatPayload>(); }
            catch (Exception ex) { Debug.LogWarning("OKEY arkadaş mesajı okunamadı: " + ex.Message); return; }
            if (payload == null) return;
            IncomingChat?.Invoke(e.UserId, FriendName(e.UserId), payload);
        }

        public List<FriendView> Friends()
        {
            var now = DateTime.UtcNow;
            return List(s => s.Friends).Select(r => View(r, now))
                .OrderByDescending(v => v.online).ThenBy(v => v.name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        public List<FriendView> Incoming() => List(s => s.IncomingFriendRequests).Select(r => View(r, DateTime.UtcNow)).ToList();
        public List<FriendView> Outgoing() => List(s => s.OutgoingFriendRequests).Select(r => View(r, DateTime.UtcNow)).ToList();

        static FriendView View(Relationship r, DateTime now)
        {
            var member = r.Member;
            var presence = member?.Presence;
            FriendActivity act = null;
            try { act = presence?.GetActivity<FriendActivity>(); }
            catch (Exception) { act = null; }
            var last = presence != null ? FriendText.Utc(presence.LastSeen) : default;
            if (act != null && DateTime.TryParse(act.at, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var beat))
            {
                beat = FriendText.Utc(beat);
                if (beat > last && beat <= now.AddMinutes(5)) last = beat;
            }
            bool online = FriendText.IsOnline(presence != null && presence.Availability == Availability.Online, last, now);
            var profile = default(FriendProfile);
            if (online && act != null && act.hasProfile)
            {
                profile = new FriendProfile
                {
                    available = true,
                    avatar = act.avatar,
                    totalMatches = Math.Max(0, act.totalMatches),
                    totalWins = Math.Max(0, act.totalWins),
                    okeyMatches = Math.Max(0, act.okeyMatches),
                    okeyWins = Math.Max(0, act.okeyWins),
                    bestOpen = Math.Max(0, act.bestOpen),
                    pistiMatches = Math.Max(0, act.pistiMatches),
                    pistiWins = Math.Max(0, act.pistiWins),
                    pistiCount = Math.Max(0, act.pistiCount),
                    damaMatches = Math.Max(0, act.damaMatches),
                    damaWins = Math.Max(0, act.damaWins),
                    damaDraws = Math.Max(0, act.damaDraws),
                    balance = Math.Max(0L, act.balance),
                    friendCount = Math.Max(0, act.friendCount),
                };
            }
            return new FriendView
            {
                id = member?.Id,
                name = member?.Profile?.Name ?? "Bilinmeyen oyuncu",
                online = online,
                status = online ? act?.status ?? "Çevrimiçi" : null,
                code = online ? act?.code : null,
                lastSeen = online ? "çevrimiçi" : FriendText.LastSeen(last, now),
                profile = profile,
            };
        }

        // Hata metni döner; başarılıysa null.
        public async Task<string> Add(string code)
        {
            code = (code ?? "").Trim();
            if (Status != State.Ready) return Error ?? "Arkadaş servisi hazır değil.";
            if (!code.Contains('#') || code.Length < 3) return "Kodu Ad#1234 biçiminde yaz.";
            if (string.Equals(code, MyCode, StringComparison.OrdinalIgnoreCase)) return "Kendini arkadaş olarak ekleyemezsin.";
            try
            {
                await FriendsService.Instance.AddFriendByNameAsync(code);
                Changed?.Invoke();
                return null;
            }
            catch (FriendsServiceException e)
            {
                if (e.ErrorCode == FriendsErrorCode.UserTargetingSelf) return "Kendini arkadaş olarak ekleyemezsin.";
                if (e.ErrorCode == FriendsErrorCode.FriendshipAlreadyExists || e.ErrorCode == FriendsErrorCode.RelationshipAlreadyExists)
                    return "Zaten arkadaşsınız ya da istek gönderilmiş.";
                if (e.StatusCode == HttpStatusCode.NotFound || e.StatusCode == HttpStatusCode.BadRequest)
                    return "Bu koda sahip oyuncu bulunamadı.";
                return Describe(e);
            }
            catch (Exception e) { return Describe(e); }
        }

        public Task<string> Accept(string memberId) => Run(() => FriendsService.Instance.AddFriendAsync(memberId));
        public Task<string> Decline(string memberId) => Run(() => FriendsService.Instance.DeleteIncomingFriendRequestAsync(memberId));
        public Task<string> Cancel(string memberId) => Run(() => FriendsService.Instance.DeleteOutgoingFriendRequestAsync(memberId));
        public Task<string> Remove(string memberId) => Run(() => FriendsService.Instance.DeleteFriendAsync(memberId));
        public Task<string> Refresh() => Run(() => FriendsService.Instance.ForceRelationshipsRefreshAsync());

        async Task<string> Run(Func<Task> action)
        {
            if (Status != State.Ready) return Error ?? "Arkadaş servisi hazır değil.";
            try
            {
                await action();
                Changed?.Invoke();
                return null;
            }
            catch (Exception e) { return Describe(e); }
        }

        public FriendView? FindFriend(string memberId)
        {
            if (string.IsNullOrEmpty(memberId) || Status != State.Ready) return null;
            var now = DateTime.UtcNow;
            foreach (var r in List(s => s.Friends))
                if (r.Member?.Id == memberId) return View(r, now);
            return null;
        }

        FriendActivity BuildActivity(string status, string code)
        {
            var stats = app?.Stats;
            var data = stats?.Data;
            return new FriendActivity
            {
                status = status,
                code = code,
                at = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                hasProfile = true,
                avatar = app?.settings?.avatar ?? 0,
                totalMatches = stats?.TotalMatches ?? 0,
                totalWins = stats?.TotalWins ?? 0,
                okeyMatches = data?.okeyMatches ?? 0,
                okeyWins = data?.okeyWins ?? 0,
                bestOpen = data?.bestOpenPoints ?? 0,
                pistiMatches = data?.pistiMatches ?? 0,
                pistiWins = data?.pistiWins ?? 0,
                pistiCount = (data?.pistiCount ?? 0) + (data?.jackPistiCount ?? 0),
                damaMatches = data?.damaMatches ?? 0,
                damaWins = data?.damaWins ?? 0,
                damaDraws = data?.damaDraws ?? 0,
                balance = stats?.CurrentBalance ?? Okey.Core.StakeLedger.DefaultStartingWallet,
                friendCount = List(s => s.Friends).Count,
            };
        }

        (string status, string code) Current()
        {
            var nm = NetworkManager.Singleton;
            bool playing = nm && nm.IsListening && app && app.View != null;
            if (!playing) return ("Menüde", null);
            return app.Online ? ("Online masada", app.TableCode) : ("LAN masasında", null);
        }

        void Update()
        {
            if (Status != State.Ready || beating) return;
            var (status, code) = Current();
            var stats = app?.Stats;
            string key = $"{status}|{code}|{stats?.TotalMatches ?? 0}|{stats?.TotalWins ?? 0}|{stats?.CurrentBalance ?? 0}|{List(s => s.Friends).Count}|{app?.settings?.avatar ?? 0}";
            if (Time.unscaledTime < nextBeat && key == lastStatus) return;
            lastStatus = key;
            Beat(Availability.Online, status, code);
        }

        async void Beat(Availability availability, string status, string code)
        {
            beating = true;
            nextBeat = Time.unscaledTime + 60f;
            try
            {
                await FriendsService.Instance.SetPresenceAsync(availability, BuildActivity(status, code));
                await FriendsService.Instance.ForceRelationshipsRefreshAsync();
                NotifyChanged();
            }
            catch (Exception e) { Debug.LogWarning("OKEY arkadaş durumu " + e.Message); }
            finally { beating = false; }
        }

        void OnApplicationQuit()
        {
            if (Status != State.Ready) return;
            // Çıkarken çevrimdışı bildir; tamamlanmazsa 3 dk sonra zaten çevrimdışı görünür.
            _ = FriendsService.Instance.SetPresenceAsync(Availability.Offline,
                new FriendActivity { status = "Çevrimdışı", at = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture) });
        }
    }
}

namespace Okey.Game
{
    // Arkadaşlar sayfası açıkken listeyi olaylarda ve 20 sn'de bir yeniden çizer ("son görülme" ve okunmamış mesajlar güncel kalsın).
    internal sealed class FriendsPageUpdater : MonoBehaviour
    {
        FriendsHub hub;
        MessagingService messaging;
        System.Action render;
        float next;
        bool dirty;

        public void Init(FriendsHub hub, System.Action render, MessagingService messaging = null)
        {
            this.hub = hub;
            this.messaging = messaging;
            this.render = render;
            if (hub) hub.Changed += MarkDirty;
            if (messaging != null) messaging.Changed += MarkDirty;
            next = Time.unscaledTime + 20f;
        }

        void MarkDirty() => dirty = true;

        void Update()
        {
            if (!dirty && Time.unscaledTime < next) return;
            dirty = false;
            next = Time.unscaledTime + 20f;
            render?.Invoke();
        }

        void OnDestroy()
        {
            if (hub) hub.Changed -= MarkDirty;
            if (messaging != null) messaging.Changed -= MarkDirty;
        }
    }
}
