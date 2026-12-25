using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Okey.Core;
using Okey.Game.Audio;
using Okey.Game.Updating;

namespace Okey.Game
{
    public sealed class Bootstrap : MonoBehaviour
    {
        public GameObject sessionPrefab;
        public RoomArt art;
        public Shader lit, unlit;
        public Material glass, smokeBillboard;
        public static Bootstrap Current { get; private set; }
        [NonSerialized] public Settings settings;
        [NonSerialized] public Session link;
        [NonSerialized] public Board board;
        [NonSerialized] public bool autoStart;
        public GameUpdateService Updater { get; private set; }
        public FriendsHub Friends { get; private set; }
        public MessagingService Messaging { get; private set; }
        public PlayerStats Stats { get; private set; }
        public IMenuMusicController MenuMusic { get; private set; }
        public UpdateCheckResult LastUpdateCheck { get; private set; }
        public bool AutoUpdateChecking { get; private set; }
        public event Action<UpdateCheckResult> AutoUpdateChecked;
        public Snapshot View { get; private set; }
        public string TableCode { get; private set; }
        public bool Online { get; private set; }
        int connectAttempt;
        public bool Host => manager.IsHost;
        public bool TopDown => controls != null && controls.TopDown;
        public bool EmoteOpen => controls != null && controls.EmoteOpen;
        public bool RadioOpen => controls != null && controls.RadioOpen;
        public bool ChatOpen => ui != null && ui.Typing;
        public bool MovingMeld => controls != null && controls.MovingMeld;
        public bool CursorFree => TopDown || EmoteOpen || RadioOpen || ChatOpen || TableCursor;
        // Kumar, kart ve zar masalarında fare imleci hep açık (düğmeler ve fişler Esc'siz tıklanır);
        // sol Alt basılıyken imleç kilitlenir ve fareyle etrafa bakılır.
        // Bilardoda nişan alırken tersidir: imleç kilitli, Alt basılıyken serbest.
        public bool TableCursor => View != null && View.playing && (View.IsCasino || View.IsParlor || View.IsDama) && !TopDown &&
            (UnityEngine.InputSystem.Keyboard.current?.altKey.isPressed == true) == (board?.Sport?.Steering == true);
        public float FlipProgress => controls != null ? controls.FlipProgress : 0f;
        public string HoverPrompt => controls?.HoverPrompt;
        public Spot? ActiveRadioKnob => controls?.ActiveRadioKnob;
        public Spot? HoveredRadioKnob => controls?.HoveredRadioKnob;
        NetworkManager manager;
        internal Interface ui;
        internal Controls Input => controls;
        internal bool DropPlanned { get; private set; }
        internal Interface UI => ui;
        internal void SetTopDown(bool on) => controls?.SetTopDown(on);
        Controls controls;
        KahvehaneMenuMusicGenerator musicGenerator;
        bool smoke, waiting, leaving, quitting, shotAuto;
        float deadline, nextMove, quitAt;
        int smokeTurn = -1;
        readonly string[] args = Environment.GetCommandLineArgs();

        // Also called by ProjectSetup so the player build retains the transparent shader variants.
        public void PreparePropMaterials()
        {
            if (!glass)
            {
                glass = Transparent(lit, new Color(.84f, .95f, 1, .19f));
                glass.SetFloat("_Smoothness", .94f);
            }
            if (!smokeBillboard) smokeBillboard = Transparent(unlit, new Color(.78f, .79f, .80f, .24f));
        }

        internal static Material Transparent(Shader shader, Color tint)
        {
            var m = new Material(shader);
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Surface", 1);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetShaderPassEnabled("ShadowCaster", false);
            return m;
        }

        string Arg(string key, string fallback)
        {
            int i = Array.IndexOf(args, key);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
        }

        void Awake()
        {
            Current = this;
            PreparePropMaterials();
            Application.runInBackground = true;
            settings = new Settings();
            settings.Apply();
            Radio.EnsureMusicFolder();
            Stats = new PlayerStats();
            Updater = GameUpdateService.CreateDefault(this);
            Friends = FriendsHub.Attach(this);
            Messaging = new MessagingService(Friends);
            Friends.IncomingChat += (senderId, fallbackName, payload) => Messaging.ReceiveIncoming(senderId, fallbackName, payload);
            Friends.FriendAlert += OnFriendAlert;
            Messaging.MessageArrived += OnFriendMessageArrived;
            var musicObj = new GameObject("MenuMuzigi");
            musicObj.transform.SetParent(transform, false);
            var musicPlayer = musicObj.AddComponent<MenuMusicPlayer>();
            musicGenerator = new KahvehaneMenuMusicGenerator();
            musicGenerator.SetTrack(settings.menuMusicTrack);
            musicPlayer.Initialize(musicGenerator, settings.menuMusic);
            musicPlayer.SetVolumeScale(settings.musicVolume);
            MenuMusic = musicPlayer;
            manager = GetComponent<NetworkManager>();
            GetComponent<UnityTransport>().DisconnectTimeoutMS = 12000; // kopuş yarım dakika sonra değil hemen anlaşılsın
            Back = Rejoin.Attach(this, manager);
            Voice = VoiceChat.Attach(this);
        }

        /// <summary>Kopunca masaya geri dönüş.</summary>
        internal Rejoin Back { get; private set; }
        /// <summary>Masadaki sesli konuşma.</summary>
        internal VoiceChat Voice { get; private set; }

        void Start()
        {
            Application.wantsToQuit += BeforeQuit;
            if (!manager.NetworkConfig.Prefabs.Contains(sessionPrefab)) manager.AddNetworkPrefab(sessionPrefab);
            manager.OnClientDisconnectCallback += Disconnected;
            manager.OnTransportFailure += Failed;
            settings.name = Arg("-name", settings.name);
            settings.address = Arg("-okeyJoin", settings.address);
            autoStart = args.Contains("-okeyAutoStart");
            // Deneme: -okeyDropAt <saniye> istemcinin hattını keser (geri dönüş sınaması); -okeyHold duman testinde de koltuğu bekletir.
            Match.HoldInTests = args.Contains("-okeyHold");
            if (float.TryParse(Arg("-okeyDropAt", ""), out float dropAt)) { DropPlanned = true; StartCoroutine(DropLater(dropAt)); }
            DropPlanned |= Match.HoldInTests;
            string table = Arg("-okeyMasaShots", "");
            if (table.Length > 0) StartCoroutine(FriendShots.Run(this, table));
            smoke = args.Contains("-okeySmoke");
            Match.AutoplayHumans = smoke;
            FrameProbe.On = args.Contains("-okeyFrameLog");
            if (int.TryParse(Arg("-okeySmokeTurns", ""), out int st)) smokeTurns = Mathf.Max(1, st);
            endShot = Arg("-okeyEndShot", "");
            if (Application.isBatchMode) Application.targetFrameRate = 35;
            if (args.Contains("-okeyMenuShot")) Interface.DebugFriendBadge = 2;
            if (int.TryParse(Arg("-okeyMap", ""), out int map)) settings.rules.Map = map;
            // Geliştirici testi: -okeyPisti 2|4 masayı (kaydetmeden) pişti olarak kurar.
            string pistiArg = Arg("-okeyPisti", "");
            if (pistiArg.Length > 0)
            {
                settings.rules.Game = RoomRules.Pisti;
                settings.rules.PistiFour = pistiArg != "2";
            }
            // Geliştirici testi: -okeyGame 2|3|4 (Yirmibir, Poker, Rulet), -okeyTournament poker turnuvası.
            if (int.TryParse(Arg("-okeyGame", ""), out int gameArg)) settings.rules.Game = gameArg;
            if (args.Contains("-okeyTournament")) settings.rules.PokerTournament = true;
            if (int.TryParse(Arg("-okeyVariant", ""), out int kind)) settings.rules.PoolVariant = kind;
            if (int.TryParse(Arg("-okeyDartPlayers", ""), out int darters)) settings.rules.DartPlayers = darters;
            // Deneme: -okeySet 5,1,4,3 masa takımını kaydetmeden giydirir (ıstaka, taş, örtü, kart sırtı).
            string[] set = Arg("-okeySet", "").Split(',');
            for (int i = 0; i < set.Length && i < 4; i++)
                if (int.TryParse(set[i], out int kind4)) TableSet.Set((TableSet.Part)i, kind4 % TableSet.Options[i].Length);
            string shots = Arg("-okeyShots", "");
            string menuShot = Arg("-okeyMenuShot", "");
            string looks = Arg("-okeyLookShots", "");
            string people = Arg("-okeyPeopleShots", "");
            if (people.Length > 0) StartCoroutine(PeopleShots.Run(people));
            string motion = Arg("-okeyMotion", "");
            bool automated = Application.isBatchMode || shots.Length > 0 || menuShot.Length > 0 || looks.Length > 0 ||
                args.Contains("-okeyHost") || args.Contains("-okeyJoin");

            if (automated)
            {
                if (!Application.isBatchMode || args.Contains("-okeySceneTest")) ui = new Interface(this);
                if (!Application.isBatchMode)
                {
                    Ambience.PrewarmClips();
                    StartCoroutine(Tiles.PrewarmAllFaces(2));
                }
                if (shots.Length > 0) { shotAuto = true; Match.AutoplayHumans = true; StartCoroutine(TakeShots(shots)); }
                if (motion.Length > 0) { Interface.IgnoreFocus = true; Match.AutoplayOkey = true; StartCoroutine(MotionShots.Run(this, motion)); }
                if (menuShot.Length > 0) StartCoroutine(TakeMenuShots(menuShot));
                if (args.Contains("-okeyBookShots") && shots.Length == 0) StartCoroutine(StartForGuide());
                if (looks.Length > 0) StartCoroutine(TakeLookShots(looks));
                if (args.Contains("-okeyHost") || args.Contains("-okeyJoin"))
                    Connect(args.Contains("-okeyHost"), settings.address, Arg("-okeyPort", "7777"));
            }
            else
            {
                ui = new Interface(this, deferMenu: true);
                StartCoroutine(StartupLoadRoutine());
            }
        }

        System.Collections.IEnumerator StartupLoadRoutine()
        {
            var splash = StartupSplash.Show();
            splash.SetProgress(0.05f, "Kahvehane hazırlanıyor…");
            yield return null;
            yield return null;

            splash.SetProgress(0.12f, "Ortam sesleri hazırlanıyor…");
            yield return Ambience.PrewarmClipsAsync();
            splash.SetProgress(0.28f, "Ana menü müziği yükleniyor…");
            yield return null;
            var themeReq = Resources.LoadAsync<AudioClip>("Audio/MainMenuTheme");
            while (!themeReq.isDone)
            {
                splash.SetProgress(Mathf.Lerp(0.28f, 0.48f, themeReq.progress), "Ana menü müziği yükleniyor…");
                yield return null;
            }
            if (!themeReq.asset && musicGenerator != null)
            {
                var task = System.Threading.Tasks.Task.Run(() => musicGenerator.GenerateStereoSamplesForTrack(0));
                while (!task.IsCompleted) yield return null;
                if (!task.IsFaulted && task.Result != null)
                    musicGenerator.CacheFromSamples(task.Result, 0);
            }

            splash.SetProgress(0.52f, "Okey taşları hazırlanıyor…");
            yield return null;
            yield return Tiles.PrewarmAllFacesAsync(p =>
                splash.SetProgress(Mathf.Lerp(0.52f, 0.86f, p), "Okey taşları hazırlanıyor…"));

            splash.SetProgress(0.90f, "Yaz-Boz defteri hazırlanıyor…");
            yield return null;
            MenuNotebook.PrewarmAssets();
            yield return null;

            splash.SetProgress(0.95f, "Masa kuruluyor…");
            yield return null;
            ui?.Menu();
            BeginAutoUpdateCheck();

            splash.SetProgress(1f, "Hoş geldiniz!");
            yield return splash.FadeOutAndClose();
            MenuReady = true;
        }

        /// <summary>Açılış ekranı kapandı, ana menü kullanılabilir (geliştirici sınamaları bunu bekler).</summary>
        internal bool MenuReady { get; private set; }

        public void Connect(bool host, string address, string port)
        {
            if (manager.IsListening || manager.ShutdownInProgress) return;
            if (!ushort.TryParse(port, out ushort number) || number == 0 ||
                !IPAddress.TryParse(address.Trim(), out var ip) || ip.AddressFamily != AddressFamily.InterNetwork)
            {
                Toast("IPv4 adresini ve bağlantı noktasını kontrol edin.");
                return;
            }
            settings.port = number;
            settings.address = ip.ToString();
            Online = false;
            TableCode = null;
            var transport = GetComponent<UnityTransport>();
            transport.SetConnectionData(host ? "127.0.0.1" : settings.address, number, host ? "0.0.0.0" : null);
            waiting = true;
            deadline = Time.time + 18;
            ui?.Connecting();
            if (!(host ? manager.StartHost() : manager.StartClient())) { Failed(); return; }
            if (host) Instantiate(sessionPrefab).GetComponent<NetworkObject>().Spawn();
        }

        // Kariyer masasının kuralları; oyuncunun kayıtlı oda ayarlarına karışmaz. Kariyer masası yokken null.
        internal RoomRules CareerRules { get; private set; }
        internal bool TableReady => !leaving && !waiting && !manager.IsListening && !manager.ShutdownInProgress;

        // Kıraathanedeki masa: yalnızca bu bilgisayarda (127.0.0.1) ve boş bir bağlantı noktasında açılır.
        internal void OpenCareerTable(RoomRules rules)
        {
            CareerRules = rules;
            Online = false;
            TableCode = null;
            if (!TableReady)
            {
                // Önceki masa hâlâ kapanıyor (Leave bu durumda çalışmaz): bahis geri verilir, kıraathanede kalınır.
                CareerRules = null;
                CareerMode.TableClosed(false);
                Toast("Masa açılamadı, yeniden dene.");
                return;
            }
            ushort free;
            using (var probe = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
                free = (ushort)((IPEndPoint)probe.Client.LocalEndPoint).Port;
            GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", free, "127.0.0.1");
            waiting = true;
            deadline = Time.time + 18;
            if (!manager.StartHost()) { Failed(); return; }
            Instantiate(sessionPrefab).GetComponent<NetworkObject>().Spawn();
        }

        /// <summary>Ortak mahallede arkadaşlara açık masa: aynı ağda boş bir bağlantı noktasında, internette kendi relay odasında.</summary>
        internal async void HostTownTable(RoomRules rules, bool online, Action<int, string> ready)
        {
            if (!TableReady) { CareerMode.TableClosed(false); Toast("Masa açılamadı, yeniden dene."); return; }
            CareerRules = rules;
            Online = online;
            TableCode = null;
            waiting = true;
            deadline = Time.time + 40;
            int attempt = ++connectAttempt;
            var transport = GetComponent<UnityTransport>();
            ushort free = 0;
            if (online)
            {
                try { TableCode = await RelayConnector.HostAsync(transport); }
                catch (Exception e)
                {
                    if (attempt != connectAttempt) return;
                    Debug.LogWarning("OKEY relay " + e);
                    Leave(RelayConnector.Describe(e));
                    return;
                }
                if (attempt != connectAttempt || !waiting) return;
            }
            else
            {
                using (var probe = new UdpClient(new IPEndPoint(IPAddress.Any, 0)))
                    free = (ushort)((IPEndPoint)probe.Client.LocalEndPoint).Port;
                transport.SetConnectionData("127.0.0.1", free, "0.0.0.0");
            }
            deadline = Time.time + 18;
            string code = TableCode;
            if (!manager.StartHost()) { Failed(); return; }
            Instantiate(sessionPrefab).GetComponent<NetworkObject>().Spawn();
            ready(free, code);
        }

        /// <summary>Arkadaşın masasına onun bilgisayarı üzerinden oturur.</summary>
        internal async void JoinTownTable(TownTable t, string address)
        {
            if (!TableReady) { CareerMode.TableClosed(false); Toast("Masaya oturulamadı, yeniden dene."); return; }
            CareerRules = null;
            Online = t.code.Length > 0;
            TableCode = Online ? t.code : null;
            waiting = true;
            deadline = Time.time + 40;
            int attempt = ++connectAttempt;
            var transport = GetComponent<UnityTransport>();
            if (Online)
            {
                try { await RelayConnector.JoinAsync(transport, t.code); }
                catch (Exception e)
                {
                    if (attempt != connectAttempt) return;
                    Debug.LogWarning("OKEY relay " + e);
                    Leave(RelayConnector.Describe(e));
                    return;
                }
                if (attempt != connectAttempt || !waiting) return;
            }
            else transport.SetConnectionData(address, (ushort)t.port);
            deadline = Time.time + 18;
            if (!manager.StartClient()) Failed();
        }

        /// <summary>Kurucunun "Yeni Maç" düğmeleri: kariyerde önce yeni bahis cepten çıkar. Bahis 0 ise öncekiyle oynanır.</summary>
        internal void NewMatch(int stake = 0)
        {
            if (stake <= 0 && CareerMode.AtTable) stake = CareerMode.State.Data.lastStake;
            if (!link || CareerMode.AtTable && !CareerMode.Rematch(stake)) return;
            link.Send(Intent.NewMatch, stake);
        }

        /// <summary>Online (Masa Kodu) via Unity Relay. Reuses the same NGO host/client + Session flow as LAN.</summary>
        public async void ConnectOnline(bool host, string code = null)
        {
            if (manager.IsListening || manager.ShutdownInProgress || waiting) return;
            code = RelayConnector.NormalizeCode(code);
            if (!host && !RelayConnector.LooksLikeCode(code)) { Toast("Geçersiz masa kodu"); return; }
            int attempt = ++connectAttempt;
            Online = true;
            TableCode = host ? null : code;
            waiting = true;
            deadline = Time.time + 30;
            ui?.Connecting("Sunucuya bağlanılıyor...");
            var transport = GetComponent<UnityTransport>();
            try
            {
                if (host) TableCode = await RelayConnector.HostAsync(transport);
                else await RelayConnector.JoinAsync(transport, code);
            }
            catch (Exception e)
            {
                if (attempt != connectAttempt) return;
                Debug.LogWarning("OKEY relay " + e);
                waiting = false;
                Online = false;
                TableCode = null;
                ui?.OnlineMenu();
                Toast(RelayConnector.Describe(e));
                return;
            }
            if (attempt != connectAttempt || !waiting) return; // cancelled while awaiting
            deadline = Time.time + 18;
            Debug.Log($"OKEY relay {(host ? "host" : "join")} code={TableCode}");
            if (!(host ? manager.StartHost() : manager.StartClient())) { Failed(); return; }
            if (host) Instantiate(sessionPrefab).GetComponent<NetworkObject>().Spawn();
        }

        void Failed()
        {
            if (Back.On) return; // geri dönüş kendisi yeniden dener
            Leave(Online ? "Masa dolu veya bağlantı kurulamadı." : "Bağlantı kurulamadı.");
        }
        void Disconnected(ulong id)
        {
            if (leaving || (manager.IsServer && id != manager.LocalClientId)) return;
            string said = manager.DisconnectReason ?? "";
            // Kapı bilerek kapandıysa (kurucu kalktı, masa dolu) geri dönülmez; hat kendiliğinden koptuysa dönülür.
            string closed = said.Contains("shutting down") ? "Kurucu (Host) masadan ayrıldı"
                : said.Contains(Session.Refusal) ? Session.Refusal : said.Contains(Session.Elsewhere) ? Session.Elsewhere : null;
            if (CareerMode.Shared)
            {
                CareerMode.Dropped();
                Leave(closed == Session.Refusal ? "Masa doldu ya da oyun başladı." : "Masayı kuran kalktı; eldeki bahsin geri geldi.");
                return;
            }
            if (Back.On) { Back.Dropped(closed); return; }
            if (closed == null && !manager.IsServer && View?.playing == true) { Back.Begin(Online, TableCode); return; }
            Leave(closed ?? (View != null ? "Bağlantı koptu" : Online ? "Masa dolu veya bağlantı kurulamadı." : "Bağlantı kurulamadı."));
        }

        public void Leave(string reason = "")
        {
            if (leaving) return;
            leaving = true;
            waiting = false;
            Back.Stop();
            if (link && !manager.IsServer && manager.IsConnectedClient) link.ByeRpc();
            connectAttempt++;
            bool wasOnline = Online;
            Online = false;
            TableCode = null;
            if (!manager.ShutdownInProgress && manager.IsListening) manager.Shutdown();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            bool played = View?.playing == true;
            board?.Dispose();
            board = null;
            controls = null;
            View = null;
            CareerRules = null;
            if (CareerMode.AtTable) CareerMode.TableClosed(played);
            else if (wasOnline) ui?.OnlineMenu(); else ui?.Menu();
            if (!string.IsNullOrEmpty(reason)) Toast(reason);
        }

        public void Toast(string msg)
        {
            Debug.Log("OKEY " + msg);
            ui?.Toast(msg);
        }

        public void BeginAutoUpdateCheck()
        {
            if (Updater == null || Updater.IsBusy || AutoUpdateChecking) return;
            AutoUpdateChecking = true;
            Updater.CheckForUpdates(result =>
            {
                AutoUpdateChecking = false;
                LastUpdateCheck = result;
                AutoUpdateChecked?.Invoke(result);
                ui?.OnAutoUpdateChecked(result);
            });
        }

        void OnFriendAlert(FriendView friend)
        {
            ui?.ShowFriendNotice(friend);
        }

        void OnFriendMessageArrived(FriendMessage msg)
        {
            ui?.ShowIncomingMessageNotice(msg);
        }

        public void ShowEmote(int seat, int phraseIndex)
        {
            board?.PlayChatPop();
            ui?.ShowBubble(seat, phraseIndex);
            if (View != null && (uint)seat < View.chairs.Length && (uint)phraseIndex < Emotes.Lines.Length)
                board?.Speak(seat, Voices.Emote(Voices.EmoteVoiceFor(View.chairs[seat].avatar), phraseIndex));
        }

        public void SendChat(string text)
        {
            if (link && !string.IsNullOrWhiteSpace(text))
                link.Send(Intent.Chat, text: text.Trim());
        }

        public void ShowChat(int seat, string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            board?.PlayChatPop();
            string who = View != null && (uint)seat < View.chairs.Length ? View.chairs[seat].name : "Oyuncu";
            ui?.AddChatMessage(seat, who, text);
        }

        // Pişti yapan oyuncu "Bu el benim!" der; herkese puanıyla duyurulur ve kutlanır.
        internal float SfxVolume => settings != null ? Mathf.Clamp01(settings.sfxVolume) : 1f;
        internal Camera MainCamera => ui != null ? ui.Camera : Camera.main;
        // Masada seçili fiş değeri (rulet ve yirmibir bahisleri).
        internal int casinoChip = 100;

        // Kumar masası olayları: ses, krupiye hareketi, kısa yazı ve karakter sözleri.
        // Kart ve zar masası olayları: masadaki ses/animasyon, bildirim ve söz.
        public void ParlorCue(int seat, int code, string message)
        {
            board?.ParlorCue(seat, code, message);
            if (View == null) return;
            if (code > ParlorHost.PartyCueBase) { PartyCue(seat, (Okey.Core.Party.PartyEventKind)(code - ParlorHost.PartyCueBase - 1), message); return; }
            if (code >= ParlorHost.DartCueBase) { SportCue(seat, code, message); return; }
            if (code >= ParlorHost.BoardCueBase) { BoardCue(seat, (Okey.Core.Board.BoardEventKind)(code - ParlorHost.BoardCueBase - 1), message); return; }
            if (code >= ParlorHost.DiceCueBase) { DiceCue(seat, (Okey.Core.Dice.DiceEventKind)(code - ParlorHost.DiceCueBase - 1), message); return; }
            var kind = (Okey.Core.Cards.CardEventKind)(code - 1);
            string who = (uint)seat < View.chairs.Length && View.chairs[seat].name != null ? (seat == View.me ? "Sen" : View.chairs[seat].name) : "";
            switch (kind)
            {
                case Okey.Core.Cards.CardEventKind.Trump:
                case Okey.Core.Cards.CardEventKind.Contract:
                case Okey.Core.Cards.CardEventKind.Eliminated:
                case Okey.Core.Cards.CardEventKind.HandOver:
                case Okey.Core.Cards.CardEventKind.SuitChosen:
                    if (!string.IsNullOrEmpty(message) && !int.TryParse(message, out _)) Toast((who.Length > 0 ? who + ": " : "") + message);
                    break;
                case Okey.Core.Cards.CardEventKind.MatchOver:
                    Toast("Maç bitti" + (string.IsNullOrEmpty(message) ? "" : " · Kazanan: " + message));
                    break;
            }
            ParlorVoice(seat, kind, message);
        }

        // Eğlence masaları: kısa yazı ve söz. Zar, gülle ve açılan kart görülmeden sonuç söylenmez.
        void PartyCue(int seat, Okey.Core.Party.PartyEventKind kind, string message)
        {
            bool mine = seat == View.me;
            string who = (uint)seat < View.chairs.Length && View.chairs[seat].name != null ? (mine ? "Sen" : View.chairs[seat].name) : "";
            var parts = (message ?? "").Split('|');
            int.TryParse(parts[0], out int a);
            int b = parts.Length > 1 && int.TryParse(parts[1], out int second) ? second : 0;
            string text = null, voice = null;
            float delay = 0;
            switch (kind)
            {
                case Okey.Core.Party.PartyEventKind.FirstRow: text = $"{who}: birinci çinko!"; voice = "parti_cinko"; break;
                case Okey.Core.Party.PartyEventKind.SecondRow: text = $"{who}: ikinci çinko!"; voice = "parti_cinko2"; break;
                case Okey.Core.Party.PartyEventKind.Tombala: text = $"{who}: Tombala!"; voice = "parti_tombala"; break;
                case Okey.Core.Party.PartyEventKind.FalseClaim: text = mine ? "Satırın dolu değil: 5 taş susacaksın" : $"{who} boşuna bağırdı"; break;
                case Okey.Core.Party.PartyEventKind.Rolled: if (a == 6) { voice = "parti_alti"; delay = 1.7f; } break;
                case Okey.Core.Party.PartyEventKind.NoMove: text = mine ? "Oynayacak piyonun yok" : null; delay = 1.7f; break;
                case Okey.Core.Party.PartyEventKind.Kicked: text = mine ? $"Piyonun kırıldı: {message}" : $"{who}: piyonu kırıldı"; voice = "parti_kizma"; delay = .9f; break;
                case Okey.Core.Party.PartyEventKind.Home: text = mine ? "Bir piyonun eve girdi" : $"{who}: bir piyonu eve girdi"; delay = .8f; break;
                case Okey.Core.Party.PartyEventKind.Laid: if (!mine) text = $"{who}: {a} tane {Okey.Core.Party.BlofGame.RankNames[Mathf.Clamp(b, 0, 13)]}"; break;
                case Okey.Core.Party.PartyEventKind.Passed: voice = UnityEngine.Random.value < .4f ? "pas" : null; break;
                case Okey.Core.Party.PartyEventKind.Called: text = $"{who}: Blöf!"; voice = "parti_blof"; break;
                case Okey.Core.Party.PartyEventKind.Caught: text = mine ? $"Yakalandın: {message}" : $"{who} yakalandı, {message}"; voice = "parti_yakalandim"; delay = 1.6f; break;
                case Okey.Core.Party.PartyEventKind.Honest: text = mine ? $"Doğruymuş: {message.Replace("aldı", "aldın")}" : $"Doğruymuş: {who} {message}"; voice = "parti_dogru"; delay = 1.6f; break;
                case Okey.Core.Party.PartyEventKind.Swept: text = "Kimse itiraz etmedi, yığın kenara gitti"; break;
                case Okey.Core.Party.PartyEventKind.Emptied: text = $"{who}: eli bitti!"; break;
                case Okey.Core.Party.PartyEventKind.RoundWon: text = mine ? "Raundu aldın!" : $"Raundu {who} aldı"; voice = "parti_bilek"; delay = .4f; break;
                case Okey.Core.Party.PartyEventKind.Placed: if (!mine) text = $"{who} hazır"; break;
                case Okey.Core.Party.PartyEventKind.Hit: voice = UnityEngine.Random.value < .5f ? "parti_isabet" : null; delay = 1f; break;
                case Okey.Core.Party.PartyEventKind.Sunk:
                    string ship = Okey.Core.Party.AmiralGame.ShipNames[Mathf.Clamp(b, 0, 4)];
                    text = mine ? $"{ship} battı!" : $"{who} gemini batırdı: {ship}"; voice = "parti_batti"; delay = 1f; break;
            }
            if (text == null && voice == null) return;
            StartCoroutine(Later(delay, () =>
            {
                if (text != null) Toast(text);
                if (voice != null && TableVoices && View != null && (uint)seat < View.chairs.Length && View.chairs[seat].name != null)
                    board?.Speak(seat, Voices.Parlor(Voices.VoiceFor(View.chairs[seat].avatar), voice));
            }));
        }

        // Dart ve bilardo: kısa yazı, sonuç göründükten sonra çıkar.
        void SportCue(int seat, int code, string message)
        {
            string who = (uint)seat < View.chairs.Length && View.chairs[seat].name != null ? (seat == View.me ? "Sen" : View.chairs[seat].name) : "";
            string text = null;
            float delay = .1f;
            if (code >= ParlorHost.PoolCueBase)
            {
                var kind = (Okey.Core.Sport.PoolEventKind)(code - ParlorHost.PoolCueBase - 1);
                if (kind is Okey.Core.Sport.PoolEventKind.Assigned) text = seat == View.me ? message : $"{who}: {(message.StartsWith("Düz") ? "düzler" : "çizgililer")} onun";
                else if (kind is Okey.Core.Sport.PoolEventKind.Foul) text = $"Faul · {who}: {message}";
                else if (kind is Okey.Core.Sport.PoolEventKind.Point) text = $"{who}: {message}";
                else if (kind is Okey.Core.Sport.PoolEventKind.Won) text = seat == View.me ? $"Kazandın · {message}" : $"{who} kazandı · {message}";
            }
            else
            {
                var kind = (Okey.Core.Sport.DartEventKind)(code - ParlorHost.DartCueBase - 1);
                delay = .75f;
                if (kind is Okey.Core.Sport.DartEventKind.Visit && seat != View.me) text = $"{who}: {message}";
                else if (kind is Okey.Core.Sport.DartEventKind.Bust or Okey.Core.Sport.DartEventKind.LegWon or Okey.Core.Sport.DartEventKind.Max) text = $"{who}: {message}";
                else if (kind is Okey.Core.Sport.DartEventKind.NewLeg) text = message;
            }
            if (!string.IsNullOrEmpty(text)) StartCoroutine(Later(delay, () => Toast(text)));
        }

        void BoardCue(int seat, Okey.Core.Board.BoardEventKind kind, string message)
        {
            if (kind is Okey.Core.Board.BoardEventKind.Moved or Okey.Core.Board.BoardEventKind.Captured || string.IsNullOrEmpty(message)) return;
            string who = (uint)seat < View.chairs.Length && View.chairs[seat].name != null ? (seat == View.me ? "Sen: " : View.chairs[seat].name + ": ") : "";
            // "Pes etti" ve "Süre bitti" kazananın değil kaybedenin başına gelir.
            Toast(kind == Okey.Core.Board.BoardEventKind.Won ? $"{message} · Kazanan: {who.TrimEnd(' ', ':')}" : kind == Okey.Core.Board.BoardEventKind.Draw ? "Berabere: " + message : who + message);
        }

        // Zar olayları: sonucu zar masada durunca söyle (yuvarlanırken söylemek sürprizi bozar).
        void DiceCue(int seat, Okey.Core.Dice.DiceEventKind kind, string message)
        {
            string who = (uint)seat < View.chairs.Length && View.chairs[seat].name != null ? (seat == View.me ? "Sen" : View.chairs[seat].name) : "";
            string voice = null, toast = null;
            float delay = 0;
            switch (kind)
            {
                case Okey.Core.Dice.DiceEventKind.Rolled:
                    var parts = (message ?? "").Split('-');
                    if (parts.Length == 2 && int.TryParse(parts[0], out int a) && int.TryParse(parts[1], out int b))
                    {
                        int hi = Mathf.Max(a, b), lo = Mathf.Min(a, b);
                        voice = hi == lo ? $"zar_{hi}{lo}" : hi == 6 && lo == 5 ? "zar_65" : null;
                    }
                    delay = 1.9f;
                    break;
                case Okey.Core.Dice.DiceEventKind.Won: toast = (seat == View.me ? "Kazandın" : $"{who} kazandı") + (message == "Mars!" ? " · Mars! (iki kat)" : ""); voice = message == "Mars!" ? "zar_mars" : "zar_geldi"; delay = 2f; break;
                case Okey.Core.Dice.DiceEventKind.Lost: toast = seat == View.me ? "Yandın" : $"{who}: yandı"; voice = "zar_yandim"; delay = 2f; break;
                case Okey.Core.Dice.DiceEventKind.Tie: toast = "Berabere, berabere kalanlar yeniden atacak"; delay = 2f; break;
                case Okey.Core.Dice.DiceEventKind.NoMoves: toast = seat == View.me ? "Oynayacak hamlen yok" : $"{who}: oynayacak hamle yok"; delay = 2f; break;
                case Okey.Core.Dice.DiceEventKind.Hit: voice = UnityEngine.Random.value < .6f ? "zar_kirdim" : null; break;
            }
            if (toast == null && voice == null) return;
            StartCoroutine(Later(delay, () =>
            {
                if (toast != null) Toast(toast);
                if (voice != null && TableVoices && (uint)seat < View.chairs.Length && View.chairs[seat].name != null)
                    board?.Speak(seat, Voices.Parlor(Voices.VoiceFor(View.chairs[seat].avatar), voice));
            }));
        }

        static System.Collections.IEnumerator Later(float seconds, System.Action act)
        {
            if (seconds > 0) yield return new WaitForSeconds(seconds);
            act();
        }

        void ParlorVoice(int seat, Okey.Core.Cards.CardEventKind kind, string message)
        {
            if (!TableVoices) return;
            if (View == null || (uint)seat >= View.chairs.Length || View.chairs[seat].name == null) return;
            string key = kind switch
            {
                Okey.Core.Cards.CardEventKind.Pass => "pas",
                Okey.Core.Cards.CardEventKind.Bid => "ihale",
                Okey.Core.Cards.CardEventKind.Trump => "koz",
                Okey.Core.Cards.CardEventKind.Contract => "secim",
                Okey.Core.Cards.CardEventKind.SuitChosen => "renk",
                Okey.Core.Cards.CardEventKind.Melded => "actim",
                Okey.Core.Cards.CardEventKind.Eliminated => "elendim",
                Okey.Core.Cards.CardEventKind.HandOver => "bittim",
                Okey.Core.Cards.CardEventKind.Skipped => "atla",
                Okey.Core.Cards.CardEventKind.Reversed => "don",
                Okey.Core.Cards.CardEventKind.Played => View.game == RoomRules.PisYedili && int.TryParse(message, out int card) && card % 13 == 6 ? "yedili" : null,
                _ => null
            };
            if (key == null) return;
            bool big = kind is Okey.Core.Cards.CardEventKind.Trump or Okey.Core.Cards.CardEventKind.Contract or Okey.Core.Cards.CardEventKind.HandOver;
            if (!big && UnityEngine.Random.value > .5f) return;
            board?.Speak(seat, Voices.Parlor(Voices.VoiceFor(View.chairs[seat].avatar), key));
        }

        public void CasinoCue(int seat, int code, string message)
        {
            board?.CasinoCue(seat, code);
            ui?.CasinoCue(seat, code, message);
            if (View == null) return;
            if (!string.IsNullOrEmpty(message) && (seat < 0 || seat == View.me || code is CasinoHost.CueShowdown or CasinoHost.CueTournamentOver or CasinoHost.CueBlackjack))
            {
                string who = seat < 0 || seat == View.me || (uint)seat >= View.chairs.Length ? "" : View.chairs[seat].name + ": ";
                Toast(who + message);
            }
            CasinoVoice(seat, code, message);
        }

        // Okey dışındaki masalarda oyuncu ve krupiye sözleri şimdilik kapalı: sık olaylarda üst üste biniyordu.
        bool TableVoices => View != null && View.game == RoomRules.Okey;

        void CasinoVoice(int seat, int code, string message)
        {
            if (!TableVoices) return;
            string key = code switch
            {
                CasinoHost.CuePokerMove => message switch { "Pas" => "pas", "Kontrol" => "kontrol", "Gör" => "gordum", "Artır" => "artir", _ => null },
                CasinoHost.CueAllIn => "hepsi",
                CasinoHost.CueShowdown => "kazandim",
                CasinoHost.CueBlackjack => "blackjack",
                CasinoHost.CueBust => "battim",
                CasinoHost.CueWin => "tuttu",
                CasinoHost.CueBjMove => message switch { "Kart" => "kart", "Dur" => "dur", "Katla" => "katla", "Böl" => "bol", _ => null },
                CasinoHost.CueNoMoreBets => "kapandi",
                CasinoHost.CueBetsOpen => "bahisler",
                _ => null
            };
            if (key == null || View == null) return;
            bool big = code is CasinoHost.CueAllIn or CasinoHost.CueShowdown or CasinoHost.CueBlackjack or CasinoHost.CueNoMoreBets;
            if (!big && UnityEngine.Random.value > .45f) return;
            if (seat < 0)
            {
                // Krupiye konuşur (yalnızca krupiyeli masalarda).
                if (View.game is RoomRules.Blackjack or RoomRules.Roulette && (code == CasinoHost.CueNoMoreBets || UnityEngine.Random.value < .5f))
                    board?.Casino?.SpeakDealer(Voices.Dealer(key));
                return;
            }
            if ((uint)seat >= View.chairs.Length || View.chairs[seat].name == null) return;
            board?.Speak(seat, Voices.Casino(Voices.VoiceFor(View.chairs[seat].avatar), key));
        }

        public void DamaCue(int seat, int code, string message)
        {
            board?.DamaCue(seat, code, message);
            if (View == null) return;
            if (code == DamaHost.CuePromote && (uint)seat < View.chairs.Length)
            {
                string who = seat == View.me ? "Sen" : View.chairs[seat].name;
                Toast($"♛ {who} Dama yaptı!");
            }
            else if (code == DamaHost.CueEnd)
            {
                if (seat < 0) Toast("Oyun berabere bitti!");
                else if ((uint)seat < View.chairs.Length)
                    Toast(seat == View.me ? "Tebrikler! Türk Damasını kazandın!" : $"{View.chairs[seat].name} kazandı!");
            }
        }

        public void ShowPisti(int seat, int points)
        {
            if (View == null || (uint)seat >= View.chairs.Length) return;
            ShowEmote(seat, 12);
            if (seat == View.me) Stats?.RecordPistiCapture(points);
            board?.CelebratePisti(seat, points);
            ui?.ShowPistiBanner(seat, points);
            string who = seat == View.me ? "Sen" : View.chairs[seat].name;
            Toast($"{(points >= 20 ? "VALE PİŞTİSİ" : "PİŞTİ")}!  {who}  +{points}");
        }

        public void ShowCemalRemark(int remarkIndex)
        {
            if (remarkIndex < 0 || remarkIndex >= Emotes.CemalLines.Length) return;
            ui?.ShowCemalBubble(Emotes.CemalLines[remarkIndex]);
            cemalReplyUntil = Time.time + 7.5f;
        }

        /// <summary>Koltukta oynayan biri var mı?</summary>
        internal bool SeatTaken(int s) => View?.chairs != null && (uint)s < View.chairs.Length && !string.IsNullOrEmpty(View.chairs[s].name) &&
            (View.pisti == null || !View.IsPisti || View.pisti.Plays(s)) && (View.dama == null || !View.IsDama || View.dama.Plays(s));

        internal void OrderTreat(int item, int seat, int cost)
        {
            if (Stats != null && Stats.CurrentBalance < cost) { Toast("Cüzdanın buna yetmiyor."); return; }
            if (link) link.Send(Intent.Treat, item, seat: seat);
            controls?.CloseEmote();
        }

        internal void TreatOrdered(int from, int item, string guests)
        {
            if (View?.chairs == null || (uint)from >= View.chairs.Length || (uint)item >= Treats.All.Length) return;
            var to = guests.Split(',');
            var t = Treats.All[item];
            string whom = to.Length > 1 ? "Bütün masaya" : int.TryParse(to[0], out int g) && (uint)g < View.chairs.Length ? (g == View.me ? "Sana" : View.chairs[g].name + " için") : "Masaya";
            ui?.ShowCemalBubble($"{whom} {t.InText}, {(from == View.me ? "senden" : View.chairs[from].name + " ısmarladı")}!");
            // Kumar ve kart masalarında cüzdanı sunucu tutar, hesabı da o düşer.
            if (from == View.me && Stats != null && !View.IsCasino && !View.IsParlor) Stats.SetBalance(Stats.CurrentBalance - t.Price * to.Length);
        }

        internal void TreatServed(int seat, int item, string from)
        {
            if (View == null || seat != View.me || (uint)item >= Treats.All.Length) return;
            var t = Treats.All[item];
            Toast(t.Use == "" ? $"{from} sana çay ısmarladı. Afiyet olsun!" : $"{from} sana {t.InText} ısmarladı. Solundaki sehpaya bak, E ile al.");
        }

        float cemalReplyUntil;
        public bool CemalReplyOpen => Time.time < cemalReplyUntil && View != null && View.playing;

        public void SendCemalReply(int reply)
        {
            if (!CemalReplyOpen || (uint)reply >= Emotes.CemalReplies.Length) return;
            cemalReplyUntil = 0f;
            if (link) link.Send(Intent.CemalReply, reply);
        }

        public void ShowCemalReply(int seat, int reply)
        {
            if ((uint)reply >= Emotes.CemalReplies.Length) return;
            ShowEmote(seat, Emotes.CemalReplies[reply]);
            StartCoroutine(CemalAnswer(seat, reply));
        }

        System.Collections.IEnumerator CemalAnswer(int seat, int reply)
        {
            yield return new WaitForSeconds(1.5f);
            ui?.ShowCemalBubble(Emotes.CemalAnswers[reply]);
            if (Host && reply == Emotes.CemalTeaReply) board?.RequestTea(seat);
        }

        public void SendEmote(int phraseIndex)
        {
            if (link) link.Send(Intent.Emote, phraseIndex);
            controls?.CloseEmote();
        }

        internal void Arrange(int layout) => controls?.Arrange(layout);
        internal void AutoOpen() => controls?.AutoOpen();
        internal void AutoLayoff() => controls?.AutoLayoff();
        internal bool OverHelpers(Vector2 cursor) => ui != null && ui.OverHelpers(cursor);

        public void SetRadioOpen(bool open) => controls?.SetRadioOpen(open);

        int smokeTurns = 4;
        string endShot = "";
        int recordedHandNo = -1;
        bool recordedMatchOver;

        public void Receive(Snapshot v)
        {
            waiting = false;
            if (Back.On) Back.Landed();
            var previous = View;
            View = v;
            if (previous == null) Debug.Log($"OKEY joined name={settings.name} seat={v.me}");
            if (CareerMode.AtTable) CareerMode.ShowPocket(v);
            if (!v.playing)
            {
                recordedHandNo = -1;
                recordedMatchOver = false;
                // Kariyerde bekleme odası yoktur: boş koltuklara botlar oturur, oyun hemen başlar.
                if (!CareerMode.AtTable) ui?.Lobby(v);
                else if (CareerMode.Waiting) CareerMode.Gathered(v);
                else if (previous == null && link) link.Send(Intent.Start);
                return;
            }
            if (previous == null || !previous.playing)
            {
                recordedHandNo = -1;
                recordedMatchOver = false;
                CareerMode.Opening();
                Debug.Log($"OKEY game started humans={v.chairs.Count(c => !c.bot)} bots={v.chairs.Count(c => c.bot)}");
                if (ui != null)
                {
                    board = new Board(this, ui.Camera, v);
                    controls = new Controls(this);
                    ui.Play();
                }
            }
            if (previous != null && previous.playing && !v.matchOver)
            {
                bool activeNow = v.IsDama ? (v.dama != null && v.dama.stage == 0)
                    : v.IsPisti ? (v.pisti != null && v.pisti.stage == 0) : v.phase != Phase.HandEnd;
                bool becameMyTurn = activeNow && v.turn == v.me && (previous.turn != v.me || previous.handNumber != v.handNumber);
                if (becameMyTurn) board?.PlayTurnCue();
            }
            TrackStats(v, previous);
            if (smoke && v.parlor != null && quitAt == 0 && (v.parlor.handNumber >= 3 || v.parlor.winners.Length > 0 || v.parlor.rollSeq >= 6 || v.parlor.plies >= 12 || v.parlor.throwSeq >= 9 || v.parlor.shotSeq >= 4 ||
                v.parlor.drawn.Length >= 10 || v.parlor.caller >= 0 || v.game == RoomRules.BilekGuresi && v.parlor.handNumber >= 2))
            {
                Debug.Log($"OKEY parlor game={v.game} hands={v.parlor.handNumber} rolls={v.parlor.rollSeq}");
                Debug.Log("OKEY smoke round complete");
                quitAt = Time.time + (Host ? 3 : 1);
            }
            if (smoke && v.casino != null && quitAt == 0 && (v.casino.round >= 2 || v.casino.handNumber >= 3))
            {
                Debug.Log($"OKEY casino rounds={v.casino.round} hands={v.casino.handNumber}");
                Debug.Log("OKEY smoke round complete");
                quitAt = Time.time + (Host ? 3 : 1);
            }
            if (previous?.playing != true || v.turns != previous.turns)
            {
                Debug.Log($"OKEY turns={v.turns} next={v.turn} phase={v.phase} stack={v.count}");
                if (smoke && v.turns >= smokeTurns && quitAt == 0)
                {
                    Debug.Log("OKEY smoke round complete");
                    quitAt = Time.time + (Host ? 3 : 1);
                }
            }
            board?.Refresh(v);
            ui?.Hud(v);
            // Geliştirici testi: -okeyEndShot <dosya> ilk el sonu tablosunu kaydeder.
            if (endShot.Length > 0 && v.IsPisti && v.pisti?.stage > 0 && ui != null)
            {
                string file = endShot;
                endShot = "";
                StartCoroutine(CaptureLater(file));
            }
        }

        void TrackStats(Snapshot v, Snapshot previous)
        {
            // Kariyer parası ayrıdır; masadaki kazanç oyuncunun genel kasasına yazılmaz.
            if (CareerMode.AtTable) { CareerMode.Watch(v); return; }
            if (Stats == null || v == null || !v.playing) return;
            if (v.IsParlor)
            {
                if (v.parlor != null && (uint)v.me < v.chairs.Length && (previous?.parlor == null || previous.chairs[v.me].wallet != v.chairs[v.me].wallet))
                    Stats.SetBalance(v.chairs[v.me].wallet);
                return;
            }
            if (v.IsCasino)
            {
                // Kumar masasında bakiye sunucudan gelir; her değişiklik cüzdana işlenir.
                if (v.casino != null && (uint)v.me < v.chairs.Length && (previous?.casino == null || previous.chairs[v.me].wallet != v.chairs[v.me].wallet))
                    Stats.SetBalance(v.chairs[v.me].wallet);
                return;
            }
            if (previous != null && previous.matchOver && !v.matchOver)
            {
                recordedMatchOver = false;
                recordedHandNo = -1;
            }
            if (v.IsDama)
            {
                if (v.dama != null && v.matchOver && !recordedMatchOver)
                {
                    recordedMatchOver = true;
                    var myChair = v.chairs[v.me];
                    bool draw = v.dama.winnerSide < 0;
                    bool won = !draw && v.dama.winnerSide == v.dama.Side(v.me);
                    Stats.RecordDamaMatch(won, draw, myChair.matchNet);
                }
                return;
            }
            if (!v.IsPisti)
            {
                if (v.phase == Phase.HandEnd && v.finalized && recordedHandNo != v.handNumber)
                {
                    recordedHandNo = v.handNumber;
                    int openedPts = 0;
                    if (v.table != null)
                    {
                        foreach (var g in v.table)
                            if (g.owner == v.me && g.ids != null)
                                openedPts += g.ids.Sum(id => new Tile(id).Printed?.Number ?? 0);
                    }
                    Stats.RecordOkeyHand(openedPts);
                }
                if (v.matchOver && !recordedMatchOver)
                {
                    recordedMatchOver = true;
                    var myChair = v.chairs[v.me];
                    Stats.RecordOkeyMatch(myChair.matchRank == 1, myChair.matchNet);
                }
            }
            else if (v.pisti != null && v.matchOver && !recordedMatchOver)
            {
                recordedMatchOver = true;
                var myChair = v.chairs[v.me];
                bool won = v.pisti.winner == v.pisti.Side(v.me);
                Stats.RecordPistiMatch(won, myChair.matchNet);
            }
        }

        // Geliştirici testi: -okeyMenuShot <klasör> ana menü defterini boşta ve satır seçiliyken kaydeder, çıkar.
        System.Collections.IEnumerator TakeMenuShots(string folder)
        {
            System.IO.Directory.CreateDirectory(folder);
            yield return new WaitForSecondsRealtime(4f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "menu.png"));
            yield return new WaitForSecondsRealtime(.6f);
            ui?.DebugMenuHover(2);
            yield return new WaitForSecondsRealtime(.9f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "menu_secili.png"));
            yield return new WaitForSecondsRealtime(.6f);
            int chosen = settings.rules.Game;
            ui?.OpenGameChoice();
            yield return new WaitForSecondsRealtime(1.2f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "oyun_sec.png"));
            yield return new WaitForSecondsRealtime(.3f);
            foreach (int game in new[] { RoomRules.Okey, RoomRules.PisYedili, RoomRules.KizmaBirader })
            {
                settings.rules.Game = game;
                ui?.OpenRoomSetup();
                yield return new WaitForSecondsRealtime(1.2f);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, $"masa_kur_{game}.png"));
                yield return new WaitForSecondsRealtime(.3f);
            }
            settings.rules.Game = chosen;
            Debug.Log("OKEY menu shots " + folder);
            Application.Quit();
        }

        System.Collections.IEnumerator CaptureLater(string file)
        {
            yield return new WaitForSeconds(1.2f);
            ScreenCapture.CaptureScreenshot(file);
            Debug.Log("OKEY end shot " + file);
        }

        internal void SmokeMove()
        {
            var v = View;
            if (v.IsParlor) return; // Kart/zar duman testinde hamleleri sunucu yapar (Match.AutoplayHumans).
            if (v.IsCasino)
            {
                if (v.casino == null || Time.time < nextMove || quitAt != 0 || !link) return;
                nextMove = Time.time + .6f;
                var c = v.casino;
                switch (v.game)
                {
                    case RoomRules.Blackjack:
                        if (c.stage == 0 && !c.ready[v.me]) { if (c.pending[v.me] == 0) link.Send(Intent.CasinoBet, c.limit); link.Send(Intent.CasinoReady); }
                        else if (c.stage == 1 && !c.insureDecided[v.me]) link.Send(Intent.CasinoInsure, 0);
                        else if (c.stage == 2 && c.turnSeat == v.me) link.Send(Intent.CasinoMove, (int)Okey.Core.Casino.BlackjackBot.Move.Stand);
                        break;
                    case RoomRules.Roulette:
                        if (c.stage == 0 && !c.ready[v.me])
                        {
                            if (c.pending[v.me] == 0) link.Send(Intent.RouletteBet, ids: new[] { (int)Okey.Core.Casino.RouletteBetKind.Red, 0, c.limit });
                            link.Send(Intent.CasinoReady);
                        }
                        break;
                    default:
                        if (c.turnSeat == v.me) link.Send(Intent.CasinoMove, (int)(c.toCall > 0 ? Okey.Core.Casino.PokerMove.Call : Okey.Core.Casino.PokerMove.Check));
                        break;
                }
                return;
            }
            if (v.turn != v.me || Time.time < nextMove || quitAt != 0 || !link) return;
            nextMove = Time.time + .5f;
            if (v.IsDama)
            {
                if (v.dama?.legalMoves?.Length > 0 && v.dama.stage == 0)
                {
                    int packed = v.dama.legalMoves[0];
                    link.Send(Intent.DamaMove, packed / 64, sub: packed % 64);
                }
                return;
            }
            if (v.IsPisti)
            {
                if (v.pisti?.hand?.Length > 0 && v.pisti.stage == 0) link.Send(Intent.PlayCard, v.pisti.hand[0]);
                return;
            }
            if (v.phase == Phase.MustDraw) link.Send(Intent.DrawStack);
            else if (v.held < 0 || smokeTurn != v.turns)
            {
                smokeTurn = v.turns;
                link.Send(Intent.Pick, v.rack.First(id => id >= 0 && !new Tile(id).IsJoker(v.Wild)));
            }
            else link.Send(Intent.Discard);
        }

        void Update()
        {
            if (leaving && !quitting && !manager.ShutdownInProgress && !manager.IsListening) leaving = false;
            if (waiting && Time.time > deadline) Leave("Bağlantı zaman aşımına uğradı.");
            if (quitAt != 0 && Time.time >= quitAt) { Application.Quit(); return; }
            if (View?.playing != true || !link) return;
            long t = FrameProbe.Start();
            if (smoke) { SmokeMove(); ui?.Tick(View); FrameProbe.Stop(3, t); }
            else
            {
                var over = ui.Tick(View);
                FrameProbe.Stop(3, t);
                t = FrameProbe.Start();
                if (shotAuto && View.IsCasino) SmokeMove();
                controls?.Tick(View, over);
                FrameProbe.Stop(4, t);
            }
            t = FrameProbe.Start();
            board?.Tick(View);
            FrameProbe.Stop(2, t);
        }

        void LateUpdate() => FrameProbe.EndFrame();

        // Oyunu kapatan önce masadakilere haber verir: vedası gitmezse bağlantısı kopmuş sanılır ve koltuğu boşuna bekletilir.
        bool BeforeQuit()
        {
            if (quitting || !manager || !manager.IsListening) return true;
            quitting = leaving = true;
            Back.Stop();
            if (manager.IsServer) manager.Shutdown();
            else if (link && manager.IsConnectedClient) link.ByeRpc();
            else return true;
            StartCoroutine(QuitSoon());
            return false;
        }

        System.Collections.IEnumerator QuitSoon()
        {
            yield return new WaitForSecondsRealtime(.35f);
            Application.Quit();
        }

        void OnDestroy() => Application.wantsToQuit -= BeforeQuit;

        System.Collections.IEnumerator DropLater(float after)
        {
            while (View?.playing != true) yield return null;
            yield return new WaitForSecondsRealtime(after);
            Debug.Log("OKEY drop test");
            GetComponent<UnityTransport>().DisconnectLocalClient();
        }

        void OnApplicationFocus(bool hasFocus) => HandleFocusOrPause(hasFocus);

        void OnApplicationPause(bool pauseStatus) => HandleFocusOrPause(!pauseStatus);

        void HandleFocusOrPause(bool active)
        {
            if (Application.isBatchMode) return;
            if (!active)
            {
                controls?.OnFocusChanged(false);
                ui?.OnFocusChanged(false);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }
            if (Keyboard.current != null && !Keyboard.current.enabled) InputSystem.EnableDevice(Keyboard.current);
            if (Mouse.current != null && !Mouse.current.enabled) InputSystem.EnableDevice(Mouse.current);
            InputSystem.Update();
            controls?.OnFocusChanged(true);
            ui?.OnFocusChanged(true);
            if (isActiveAndEnabled) StartCoroutine(RestoreCursorNextFrame());
        }

        System.Collections.IEnumerator RestoreCursorNextFrame()
        {
            yield return null;
            if (!Application.isFocused || Application.isBatchMode) yield break;
            if (Keyboard.current != null && !Keyboard.current.enabled) InputSystem.EnableDevice(Keyboard.current);
            if (Mouse.current != null && !Mouse.current.enabled) InputSystem.EnableDevice(Mouse.current);
            ui?.SyncCursorForCurrentState();
        }

        // Geliştirici testi: -okeyLookShots <klasör> Karakterim sayfasını açar, birkaç karakter/aksesuar
        // birleşimini PNG olarak kaydeder ve çıkar.
        System.Collections.IEnumerator TakeLookShots(string folder)
        {
            System.IO.Directory.CreateDirectory(folder);
            yield return new WaitForSeconds(2f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "menu.png"));
            ui.OpenLanMenu();
            yield return new WaitForSeconds(.8f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "lan.png"));
            yield return null;
            ui.OpenFriendsPage();
            yield return new WaitForSeconds(9f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "arkadaslar.png"));
            yield return null;
            for (int i = 0; i < 6; i++)
            {
                settings.avatar = i == 0 ? 0 : (i * 3) % Avatars.Count;
                settings.look = 0;
                for (int s = 0; s < Cosmetics.Count; s++)
                    settings.look = Cosmetics.Set(settings.look, (Cosmetics.Slot)s,
                        i == 0 ? 0 : 1 + (i + s) % (Cosmetics.Options[s].Length - 1));
                ui.OpenCharacterPage();
                yield return new WaitForSeconds(i == 0 ? 2.5f : 1.6f);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, $"karakter_{i}.png"));
                yield return null;
            }
            // Masa takımları: her çeşit en az bir kez görünür.
            for (int i = 0; i < 8; i++)
            {
                for (int p = 0; p < 4; p++) TableSet.Set((TableSet.Part)p, i % TableSet.Options[p].Length);
                ui.TableSetPage();
                yield return new WaitForSeconds(i == 0 ? 2f : 1f);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, $"takim_{i}.png"));
                yield return null;
            }
            yield return new WaitForSeconds(.5f);
            Application.Quit();
        }

        // Geliştirici testi: -okeyHost -okeyBookShots <klasör> masayı başlatır; oyun rehberi sayfalarını Interface kaydeder.
        System.Collections.IEnumerator StartForGuide()
        {
            float until = Time.time + 30f;
            while (!link && Time.time < until) yield return null;
            yield return new WaitForSeconds(1f);
            if (link) link.Send(Intent.Start);
        }

        // Geliştirici testi: -okeyHost -okeyShots <klasör> masayı kurar, birkaç sabit açıdan PNG kaydeder ve çıkar.
        System.Collections.IEnumerator TakeShots(string folder)
        {
            System.IO.Directory.CreateDirectory(folder);
            float until = Time.time + 30f;
            while (!link && Time.time < until) yield return null;
            yield return new WaitForSeconds(1f);
            if (link) link.Send(Intent.Start);
            while ((board == null || View?.playing != true) && Time.time < until) yield return null;
            if (RoomRules.IsSportGame(View?.game ?? 0)) { yield return SportShots.Run(this, folder); yield break; }
            if (RoomRules.IsPartyGame(View?.game ?? 0)) { yield return PartyShots.Run(this, folder); yield break; }
            yield return new WaitForSeconds(3.4f); // dağıtım gösterisi bitsin
            var poses = new (string name, Vector3 pos, Vector3 euler)[]
            {
                ("oturan", default, default),
                ("genel_kuzey", new(0, 3.2f, -5.2f), new(24, 0, 0)),
                ("genel_guney", new(0, 3.2f, 5.2f), new(24, 180, 0)),
                ("kose_gb", new(-1.2f, 2.2f, -1.6f), new(18, -135, 0)),
                ("kose_kb", new(-1.4f, 2.2f, 1.4f), new(18, -45, 0)),
                ("kose_gd", new(1.4f, 2.2f, -1.6f), new(18, 135, 0)),
                ("oyuncu_isigi", new(-1.6f, 1.9f, -2.9f), new(34, 30, 0)),
            };
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "arayuz.png"));
            yield return new WaitForSeconds(.5f);
            if (View?.IsCasino == true)
            {
                // Kumar masası: oyun ilerlerken masa üstü, krupiye ve (rulette) çark yakın planı.
                var casinoPoses = new (string name, Vector3 pos, Vector3 euler)[]
                {
                    ("masa_ust", new(0, 3.4f, -.4f), new(80, 0, 0)),
                    ("krupiye", new(0, 1.7f, -1.3f), new(18, 0, 0)),
                    ("cark", View.game == RoomRules.Roulette ? TableLayout.RouletteWheel + new Vector3(0, 1.72f, -.5f) : new Vector3(0, 1.55f, .2f),
                        View.game == RoomRules.Roulette ? new Vector3(58, 0, 0) : new Vector3(62, 0, 0)),
                    ("oturan", default, default),
                };
                for (int i = 0; i < 8; i++)
                {
                    foreach (var p in casinoPoses)
                    {
                        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = p.name == "oturan";
                        board.ShotPose = p.pos == default ? null : (p.pos, Quaternion.Euler(p.euler));
                        yield return new WaitForSeconds(.35f);
                        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, $"{p.name}_{i}.png"));
                        yield return new WaitForSeconds(.2f);
                    }
                    board.ShotPose = null;
                    yield return new WaitForSeconds(3.5f);
                }
            }
            if (View?.IsParlor == true)
            {
                // Kart masası: oyun kendi kendine ilerlerken üstten, oyuncu gözünden ve yandan kareler.
                var parlorPoses = new (string name, Vector3 pos, Vector3 euler)[]
                {
                    ("masa_ust", new(0, 2.5f, -.35f), new(84, 0, 0)),
                    ("yan", new(1.7f, 1.6f, -1.5f), new(30, -48, 0)),
                    ("oturan", default, default),
                };
                for (int i = 0; i < 8; i++)
                {
                    foreach (var p in parlorPoses)
                    {
                        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = p.name == "oturan";
                        board.ShotPose = p.pos == default ? null : (p.pos, Quaternion.Euler(p.euler));
                        yield return new WaitForSeconds(.35f);
                        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, $"{p.name}_{i}.png"));
                        yield return new WaitForSeconds(.2f);
                    }
                    board.ShotPose = null;
                    if (RoomRules.IsBoardGame(View.game)) { yield return new WaitForSeconds(.6f); if (i == 3) break; }
                    else yield return new WaitForSeconds(2.5f);
                }
            }
            if (View?.IsParlor == true && RoomRules.IsBoardGame(View.game))
            {
                // Rehber sayfalarının tahta görselleri (Resources/Rehber/g13_*).
                int seat = View.me;
                static int At(string s) => s.Length == 0 ? -1 : s[0] - 'a' + (s[1] - '1') * 8;
                var pages = new (string pos, string from)[]
                {
                        (Okey.Core.Board.ChessBoard.Start, ""), ("4k3/pp3ppp/2p5/4p3/3N4/8/PPP2PPP/4K3 w - - 0 1", "d4"),
                        ("4k3/pppppppp/8/8/8/8/PPPPPPPP/R3K2R w KQ - 0 1", "e1"), ("7k/8/6Q1/8/8/8/6PP/6K1 b - - 0 1", "h8"),
                        ("r1bqkbnr/pppp1ppp/2n5/4p3/2B1P3/5N2/PPPP1PPP/RNBQK2R w KQkq - 0 1", "c4")
                };
                foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
                Match.AutoplayHumans = false;
                for (int i = 0; i < pages.Length; i++)
                {
                    var (pos, from) = pages[i];
                    board.ShotPose = i == 0 ? (new Vector3(-.75f, 1.75f, -1.35f), Quaternion.Euler(37, 29, 0)) : (new Vector3(0, 2.02f, -1.02f), Quaternion.Euler(55, 0, 0));
                    yield return new WaitForSeconds(.3f);
                    board.Parlor.Pose(new Okey.Core.Board.ChessGame(pos.Contains(" b ") ? 1 - seat : seat, pos), At(from));
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, $"g{View.game}_{i + 1}.png"));
                    yield return null;
                    yield return null;
                }
            }
            if (View?.IsDama == true)
            {
                // Dama rehberinin görselleri (Resources/Rehber/g12_*). Satırlar üstten alta 8. sıradan 1. sıraya; b/s yoz, B/S dama.
                foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
                Match.AutoplayHumans = false;
                var pages = new (string pos, int from)[]
                {
                    (null, -1),
                    ("......../s.s...ss/.s...s../...s..../...b..../bb..b.bb/.bb..b../........", 27),
                    ("...B..../......s./s......./.....s../...B..../......bb/.b....../........", 27),
                    ("......../..B...../......../.....s../......../....b.../.b....../........", 20),
                    ("......../s.ssssss/ssss.sss/.....s../b......./.bbbbbbb/bbbbbbbb/........", 24)
                };
                for (int i = 0; i < pages.Length; i++)
                {
                    var (pos, from) = pages[i];
                    board.ShotPose = i == 0 ? (new Vector3(-.75f, 1.75f, -1.35f), Quaternion.Euler(37, 29, 0)) : (new Vector3(0, 2.02f, -1.02f), Quaternion.Euler(55, 0, 0));
                    yield return new WaitForSeconds(.3f);
                    if (pos != null)
                    {
                        var squares = new Okey.Core.Dama.DamaPiece[64];
                        var rows = pos.Split('/');
                        for (int sq = 0; sq < 64; sq++)
                            squares[sq] = rows[7 - sq / 8][sq % 8] switch
                            {
                                'b' => Okey.Core.Dama.DamaPiece.WhiteMan, 'B' => Okey.Core.Dama.DamaPiece.WhiteDama,
                                's' => Okey.Core.Dama.DamaPiece.BlackMan, 'S' => Okey.Core.Dama.DamaPiece.BlackDama, _ => Okey.Core.Dama.DamaPiece.Empty
                            };
                        var game = new Okey.Core.Dama.DamaGame();
                        game.LoadPosition(squares);
                        board.Dama.Refresh(Snapshot.FromDama(DamaHost.InfoOf(game), View.me, View.chairs, View.turns, View.handNumber, new RoomRules { Game = RoomRules.Dama }));
                        board.Dama.Select(from);
                        yield return new WaitForSeconds(.6f); // terfi ve kayma bitsin
                    }
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, $"g{View.game}_{i + 1}.png"));
                    yield return null;
                    yield return null;
                }
            }
            if (View?.IsPisti == true)
            {
                board.ShotPose = (new Vector3(0, 2.3f, -1.25f), Quaternion.Euler(58, 0, 0));
                yield return new WaitForSeconds(.6f);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "kartlar_ust.png"));
                yield return new WaitForSeconds(.4f);
                // Yığın yakından: oyun sürerken art arda birkaç kare.
                foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
                board.ShotPose = (new Vector3(0, 1.45f, -.62f), Quaternion.Euler(62, 0, 0));
                for (int i = 0; i < 10; i++)
                {
                    yield return new WaitForSeconds(1.3f);
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, $"yigin_{i}.png"));
                }
                board.ShotPose = null;
            }
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
            foreach (var p in poses)
            {
                if (board == null) break;
                board.ShotPose = p.pos == default ? null : (p.pos, Quaternion.Euler(p.euler));
                yield return new WaitForSeconds(.6f);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, p.name + ".png"));
                yield return new WaitForSeconds(.4f);
            }
            Debug.Log("OKEY shots saved " + folder);
            Application.Quit();
        }
    }
}
