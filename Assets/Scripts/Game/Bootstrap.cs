using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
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
        public IMenuMusicController MenuMusic { get; private set; }
        public Snapshot View { get; private set; }
        public string TableCode { get; private set; }
        public bool Online { get; private set; }
        int connectAttempt;
        public bool Host => manager.IsHost;
        public bool TopDown => controls != null && controls.TopDown;
        public bool EmoteOpen => controls != null && controls.EmoteOpen;
        public bool RadioOpen => controls != null && controls.RadioOpen;
        public bool MovingMeld => controls != null && controls.MovingMeld;
        public bool CursorFree => TopDown || EmoteOpen || RadioOpen;
        public float FlipProgress => controls != null ? controls.FlipProgress : 0f;
        public string HoverPrompt => controls?.HoverPrompt;
        public Spot? ActiveRadioKnob => controls?.ActiveRadioKnob;
        public Spot? HoveredRadioKnob => controls?.HoveredRadioKnob;
        NetworkManager manager;
        Interface ui;
        Controls controls;
        bool smoke, waiting, leaving;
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

        static Material Transparent(Shader shader, Color tint)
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
            Updater = GameUpdateService.CreateDefault(this);
            var musicObj = new GameObject("MenuMuzigi");
            musicObj.transform.SetParent(transform, false);
            var musicPlayer = musicObj.AddComponent<MenuMusicPlayer>();
            musicPlayer.Initialize(new KahvehaneMenuMusicGenerator(), settings.menuMusic);
            MenuMusic = musicPlayer;
            manager = GetComponent<NetworkManager>();
        }

        void Start()
        {
            if (!manager.NetworkConfig.Prefabs.Contains(sessionPrefab)) manager.AddNetworkPrefab(sessionPrefab);
            manager.OnClientDisconnectCallback += Disconnected;
            manager.OnTransportFailure += Failed;
            settings.name = Arg("-name", settings.name);
            settings.address = Arg("-okeyJoin", settings.address);
            autoStart = args.Contains("-okeyAutoStart");
            smoke = args.Contains("-okeySmoke");
            if (Application.isBatchMode) Application.targetFrameRate = 35;
            if (!Application.isBatchMode || args.Contains("-okeySceneTest")) ui = new Interface(this);
            if (!Application.isBatchMode)
            {
                Ambience.PrewarmClips();
                StartCoroutine(Tiles.PrewarmAllFaces(2));
            }
            if (args.Contains("-okeyHost") || args.Contains("-okeyJoin"))
                Connect(args.Contains("-okeyHost"), settings.address, Arg("-okeyPort", "7777"));
        }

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

        void Failed() => Leave(Online ? "Masa dolu veya bağlantı kurulamadı." : "Bağlantı kurulamadı.");
        void Disconnected(ulong id)
        {
            if (leaving || (manager.IsServer && id != manager.LocalClientId)) return;
            string reason = manager.DisconnectReason;
            if (string.IsNullOrEmpty(reason))
                reason = !manager.IsServer && View != null ? "Kurucu (Host) masadan ayrıldı" : "Bağlantı koptu";
            Leave(reason);
        }

        public void Leave(string reason = "")
        {
            if (leaving) return;
            leaving = true;
            waiting = false;
            connectAttempt++;
            bool wasOnline = Online;
            Online = false;
            TableCode = null;
            if (!manager.ShutdownInProgress && manager.IsListening) manager.Shutdown();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            board?.Dispose();
            board = null;
            controls = null;
            View = null;
            if (wasOnline) ui?.OnlineMenu(); else ui?.Menu();
            if (!string.IsNullOrEmpty(reason)) Toast(reason);
        }

        public void Toast(string msg)
        {
            Debug.Log("OKEY " + msg);
            ui?.Toast(msg);
        }

        public void ShowEmote(int seat, int phraseIndex)
        {
            board?.PlayChatPop();
            ui?.ShowBubble(seat, phraseIndex);
        }

        public void ShowCemalRemark(int remarkIndex)
        {
            if (remarkIndex < 0 || remarkIndex >= Emotes.CemalLines.Length) return;
            ui?.ShowCemalBubble(Emotes.CemalLines[remarkIndex]);
        }

        public void SendEmote(int phraseIndex)
        {
            if (link) link.Send(Intent.Emote, phraseIndex);
            controls?.CloseEmote();
        }

        internal void Arrange(int layout) => controls?.Arrange(layout);
        internal void AutoOpen() => controls?.AutoOpen();
        internal bool OverHelpers(Vector2 cursor) => ui != null && ui.OverHelpers(cursor);

        public void SetRadioOpen(bool open) => controls?.SetRadioOpen(open);

        public void Receive(Snapshot v)
        {
            waiting = false;
            var previous = View;
            View = v;
            if (previous == null) Debug.Log($"OKEY joined name={settings.name} seat={v.me}");
            if (!v.playing) { ui?.Lobby(v); return; }
            if (previous == null || !previous.playing)
            {
                Debug.Log($"OKEY game started humans={v.chairs.Count(c => !c.bot)} bots={v.chairs.Count(c => c.bot)}");
                if (ui != null)
                {
                    board = new Board(this, ui.Camera, v);
                    controls = new Controls(this);
                    ui.Play();
                }
            }
            if (previous?.playing != true || v.turns != previous.turns)
            {
                Debug.Log($"OKEY turns={v.turns} next={v.turn} phase={v.phase} stack={v.count}");
                if (smoke && v.turns >= 4 && quitAt == 0)
                {
                    Debug.Log("OKEY smoke round complete");
                    quitAt = Time.time + (Host ? 3 : 1);
                }
            }
            board?.Refresh(v);
            ui?.Hud(v);
        }

        void SmokeMove()
        {
            var v = View;
            if (v.turn != v.me || Time.time < nextMove || quitAt != 0 || !link) return;
            nextMove = Time.time + .5f;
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
            if (leaving && !manager.ShutdownInProgress && !manager.IsListening) leaving = false;
            if (waiting && Time.time > deadline) Leave("Bağlantı zaman aşımına uğradı.");
            if (quitAt != 0 && Time.time >= quitAt) { Application.Quit(); return; }
            if (View?.playing != true || !link) return;
            if (smoke) SmokeMove();
            else controls?.Tick(View, ui.Tick(View));
            board?.Tick(View);
        }

        void OnApplicationQuit() => leaving = true;
    }
}
