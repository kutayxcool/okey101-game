using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Okey.Core;
using Okey.Core.Bot;
using Random = UnityEngine.Random;

namespace Okey.Game
{
    public class Settings
    {
        public string name = PlayerPrefs.GetString("player", "Misafir" + Random.Range(100, 999));
        public int avatar = PlayerPrefs.GetInt("avatar");
        public int finishMove = Mathf.Clamp(PlayerPrefs.GetInt("finishMove"), 0, 2);
        public int look = Cosmetics.Sanitize(PlayerPrefs.GetInt("cosmetics"));
        public static readonly string[] FinishMoves = { "Sağa vur", "Sola vur", "İkisi birden" };
        public static readonly int[] FpsCaps = { 0, 60, 120, 144 };
        public float sensitivity = PlayerPrefs.GetFloat("look", .15f);
        public float volume = PlayerPrefs.GetFloat("volume", .7f);
        public float musicVolume = PlayerPrefs.GetFloat("musicVolume", .75f);
        public float sfxVolume = PlayerPrefs.GetFloat("sfxVolume", 1f);
        public bool menuMusic = PlayerPrefs.GetInt("menuMusic", 1) != 0;
        public int menuMusicTrack = Mathf.Clamp(PlayerPrefs.GetInt("menuMusicTrack", 0), 0, 2);
        public bool ambientAudio = PlayerPrefs.GetInt("ambientAudio", 1) != 0;
        public bool randomAmbientSfx = PlayerPrefs.GetInt("randomAmbientSfx", 1) != 0;
        // Rulette gelen sayıyı ve yirmibirde elleri ekranda gösteren masa göstergeleri.
        public bool tableOverlays = PlayerPrefs.GetInt("masaGostergeleri", 1) != 0;
        public int quality = Mathf.Clamp(PlayerPrefs.GetInt("quality", 2), 0, 2);
        public bool fxaa = PlayerPrefs.GetInt("fxaa") != 0;
        public bool fullscreen = PlayerPrefs.GetInt("fullscreen", 1) != 0;
        public int resWidth = PlayerPrefs.GetInt("resWidth", 0);
        public int resHeight = PlayerPrefs.GetInt("resHeight", 0);
        public bool vsync = PlayerPrefs.GetInt("vsync", 1) != 0;
        public int fpsCap = PlayerPrefs.GetInt("fpsCap", 0);
        public Difficulty difficulty = (Difficulty)PlayerPrefs.GetInt("bot", 1);
        public RuleMode mode = (RuleMode)PlayerPrefs.GetInt("rules");
        public readonly RoomRules rules = new()
        {
            Rounds = PlayerPrefs.GetInt("rounds", 5),
            Stake = PlayerPrefs.GetInt("stake", 1000),
            Teams = PlayerPrefs.GetInt("teams") != 0,
            Assisted = PlayerPrefs.GetInt("assisted") != 0,
            Doubling = PlayerPrefs.GetInt("doubling") != 0,
            PartnerDoubling = PlayerPrefs.GetInt("partnerDoubling") != 0,
            Penalties = PlayerPrefs.GetInt("penalties", 1) != 0,
            HouseRules = PlayerPrefs.GetInt("houseRules") != 0,
            Map = PlayerPrefs.GetInt("map"),
            TableSpot = PlayerPrefs.GetInt("tableSpot"),
            TurnSeconds = PlayerPrefs.GetInt("turnSeconds", 0),
            Game = PlayerPrefs.GetInt("game"),
            PistiTarget = PlayerPrefs.GetInt("pistiTarget", 151),
            PistiFour = PlayerPrefs.GetInt("pistiFour", 1) != 0,
            CasinoLimit = PlayerPrefs.GetInt("casinoLimit", 100),
            PokerTournament = PlayerPrefs.GetInt("pokerTournament", 0) != 0,
            BatakVariant = PlayerPrefs.GetInt("batakVariant", 0),
            BatakHands = PlayerPrefs.GetInt("batakHands", 11),
            DamaMaxCapture = PlayerPrefs.GetInt("damaMaxCapture", 1) != 0,
            DamaOneVsOneDraw = PlayerPrefs.GetInt("damaOneVsOneDraw", 1) != 0,
            DartPlayers = PlayerPrefs.GetInt("dartPlayers", 2),
            DartStart = PlayerPrefs.GetInt("dartStart", 501),
            DartLegs = PlayerPrefs.GetInt("dartLegs", 1),
            PoolVariant = PlayerPrefs.GetInt("poolVariant", 0),
            KizmaPawns = PlayerPrefs.GetInt("kizmaPawns", 2)
        };
        // Bu bilgisayarın masadaki kimliği: rastgele bir sayıdır, yalnız kopan oyuncunun kendi koltuğuna dönmesine yarar.
        internal static string SeatKey
        {
            get
            {
                // Deneme: aynı bilgisayardaki iki oyun ayrı kişi sayılsın.
                var args = Environment.GetCommandLineArgs();
                int at = Array.IndexOf(args, "-okeyKey");
                if (at >= 0 && at + 1 < args.Length) return args[at + 1];
                string key = PlayerPrefs.GetString("koltukAnahtari", "");
                if (key.Length == 32) return key;
                PlayerPrefs.SetString("koltukAnahtari", key = Guid.NewGuid().ToString("N"));
                PlayerPrefs.Save();
                return key;
            }
        }
        // Sesli konuşma: 0 kapalı, 1 bas konuş, 2 hep açık.
        public int voiceMode = Mathf.Clamp(PlayerPrefs.GetInt("sesModu", 1), 0, 2);
        public float voiceVolume = Mathf.Clamp(PlayerPrefs.GetFloat("konusmaSeviyesi", 1f), 0, 1.5f);
        public string micDevice = PlayerPrefs.GetString("mikrofon", "");
        // Dil: 0 Türkçe, 1 İngilizce. Kod Türkçe yazar, Lang gösterilirken çevirir.
        public static readonly string[] Languages = { "Türkçe", "English" };
        public int language = LangArgument >= 0 ? LangArgument : Mathf.Clamp(PlayerPrefs.GetInt("dil", 0), 0, 1);
        // Deneme: “-okeyDil 1” dili kaydetmeden seçer.
        static int LangArgument
        {
            get
            {
                var args = Environment.GetCommandLineArgs();
                int at = Array.IndexOf(args, "-okeyDil");
                return at >= 0 && at + 1 < args.Length && args[at + 1] == "1" ? 1 : -1;
            }
        }
        public ushort port = 7777;
        public string address = "127.0.0.1";

        public static Vector2Int[] AvailableResolutions()
        {
            var seen = new HashSet<long>();
            var list = new List<Vector2Int>();
            foreach (var r in Screen.resolutions)
            {
                if (r.width < 1024 || r.height < 576) continue;
                long key = ((long)r.width << 32) | (uint)r.height;
                if (seen.Add(key)) list.Add(new Vector2Int(r.width, r.height));
            }
            if (list.Count == 0)
            {
                list.Add(new Vector2Int(1280, 720));
                list.Add(new Vector2Int(1600, 900));
                list.Add(new Vector2Int(1920, 1080));
            }
            list.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            return list.ToArray();
        }

        public void ApplyGraphics(Camera camera)
        {
            if (!camera) return;
            GraphicsLook.Apply();
            var data = camera.GetUniversalAdditionalCameraData();
            // Renderer 1 shares the post resources but does not schedule SSAO.
            data.SetRenderer(quality > 0 && GraphicsLook.Is(GraphicsLook.Item.Corners) || !Bootstrap.Current?.art ? 0 : 1);
            data.renderShadows = quality > 0;
            data.renderPostProcessing = quality > 0;
            camera.allowMSAA = quality > 0 && !fxaa;
            data.antialiasing = quality > 0 && fxaa
                ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None;
        }

        public void ApplyDisplay(bool applyResolution = false)
        {
            if (Application.isBatchMode) return;
            QualitySettings.vSyncCount = vsync ? 1 : 0;
            Application.targetFrameRate = fpsCap > 0 ? fpsCap : -1;
            if (applyResolution)
            {
                var mode = fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
                int w = resWidth >= 1024 ? resWidth : Screen.width;
                int h = resHeight >= 576 ? resHeight : Screen.height;
                Screen.SetResolution(w, h, mode);
            }
        }

        // Deneme turları (-okey…) hoparlörden ses çıkarmaz; ses dinlenecekse -okeySesli verilir.
        static readonly bool Quiet = Array.Exists(Environment.GetCommandLineArgs(), a => a.StartsWith("-okey"))
            && !Array.Exists(Environment.GetCommandLineArgs(), a => a is "-okeySesli" or "-okeyVoiceTest");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hush() { if (Quiet) AudioListener.volume = 0; }

        public void ApplyAudio()
        {
            AudioListener.volume = Quiet ? 0 : Mathf.Clamp01(volume);
            if (Bootstrap.Current?.MenuMusic != null)
            {
                Bootstrap.Current.MenuMusic.SetVolumeScale(Mathf.Clamp01(musicVolume));
                Bootstrap.Current.MenuMusic.SetEnabled(menuMusic);
            }
            Bootstrap.Current?.board?.ApplyAudioSettings();
        }

        public void Apply(bool save = false)
        {
            ApplyAudio();
            ApplyDisplay(false);
            LangKit.Use(language == 1);
            if (!save) return;
            if (LangArgument < 0) PlayerPrefs.SetInt("dil", language);
            PlayerPrefs.SetString("player", name);
            PlayerPrefs.SetInt("avatar", avatar);
            PlayerPrefs.SetInt("finishMove", finishMove);
            PlayerPrefs.SetInt("cosmetics", look);
            PlayerPrefs.SetFloat("look", sensitivity);
            PlayerPrefs.SetFloat("volume", volume);
            PlayerPrefs.SetFloat("musicVolume", musicVolume);
            PlayerPrefs.SetFloat("sfxVolume", sfxVolume);
            PlayerPrefs.SetInt("sesModu", voiceMode);
            PlayerPrefs.SetFloat("konusmaSeviyesi", voiceVolume);
            PlayerPrefs.SetString("mikrofon", micDevice);
            PlayerPrefs.SetInt("menuMusic", menuMusic ? 1 : 0);
            PlayerPrefs.SetInt("menuMusicTrack", menuMusicTrack);
            PlayerPrefs.SetInt("ambientAudio", ambientAudio ? 1 : 0);
            PlayerPrefs.SetInt("randomAmbientSfx", randomAmbientSfx ? 1 : 0);
            PlayerPrefs.SetInt("masaGostergeleri", tableOverlays ? 1 : 0);
            PlayerPrefs.SetInt("quality", quality);
            PlayerPrefs.SetInt("fxaa", fxaa ? 1 : 0);
            PlayerPrefs.SetInt("fullscreen", fullscreen ? 1 : 0);
            PlayerPrefs.SetInt("resWidth", resWidth);
            PlayerPrefs.SetInt("resHeight", resHeight);
            PlayerPrefs.SetInt("vsync", vsync ? 1 : 0);
            PlayerPrefs.SetInt("fpsCap", fpsCap);
            PlayerPrefs.SetInt("bot", (int)difficulty);
            PlayerPrefs.SetInt("rules", (int)mode);
            PlayerPrefs.SetInt("rounds", rules.Rounds);
            PlayerPrefs.SetInt("stake", rules.Stake);
            PlayerPrefs.SetInt("teams", rules.Teams ? 1 : 0);
            PlayerPrefs.SetInt("assisted", rules.Assisted ? 1 : 0);
            PlayerPrefs.SetInt("doubling", rules.Doubling ? 1 : 0);
            PlayerPrefs.SetInt("partnerDoubling", rules.PartnerDoubling ? 1 : 0);
            PlayerPrefs.SetInt("penalties", rules.Penalties ? 1 : 0);
            PlayerPrefs.SetInt("houseRules", rules.HouseRules ? 1 : 0);
            PlayerPrefs.SetInt("map", rules.Map);
            PlayerPrefs.SetInt("tableSpot", rules.TableSpot);
            PlayerPrefs.SetInt("turnSeconds", rules.TurnSeconds);
            PlayerPrefs.SetInt("game", rules.Game);
            PlayerPrefs.SetInt("pistiTarget", rules.PistiTarget);
            PlayerPrefs.SetInt("pistiFour", rules.PistiFour ? 1 : 0);
            PlayerPrefs.SetInt("casinoLimit", rules.CasinoLimit);
            PlayerPrefs.SetInt("pokerTournament", rules.PokerTournament ? 1 : 0);
            PlayerPrefs.SetInt("batakVariant", rules.BatakVariant);
            PlayerPrefs.SetInt("batakHands", rules.BatakHands);
            PlayerPrefs.SetInt("damaMaxCapture", rules.DamaMaxCapture ? 1 : 0);
            PlayerPrefs.SetInt("damaOneVsOneDraw", rules.DamaOneVsOneDraw ? 1 : 0);
            PlayerPrefs.SetInt("dartPlayers", rules.DartPlayers);
            PlayerPrefs.SetInt("dartStart", rules.DartStart);
            PlayerPrefs.SetInt("dartLegs", rules.DartLegs);
            PlayerPrefs.SetInt("poolVariant", rules.PoolVariant);
            PlayerPrefs.SetInt("kizmaPawns", rules.KizmaPawns);
            PlayerPrefs.Save();
        }
    }
}
