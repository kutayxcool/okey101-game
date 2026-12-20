using UnityEngine;
using UnityEngine.Rendering.Universal;
using Okey.Core;
using Okey.Core.Bot;

namespace Okey.Game
{
    public class Settings
    {
        public string name = PlayerPrefs.GetString("player", "Misafir" + Random.Range(100, 999));
        public int avatar = PlayerPrefs.GetInt("avatar");
        public int finishMove = Mathf.Clamp(PlayerPrefs.GetInt("finishMove"), 0, 2);
        public int look = Cosmetics.Sanitize(PlayerPrefs.GetInt("cosmetics"));
        public static readonly string[] FinishMoves = { "Sağa vur", "Sola vur", "İkisi birden" };
        public float sensitivity = PlayerPrefs.GetFloat("look", .15f);
        public float volume = PlayerPrefs.GetFloat("volume", .7f);
        public bool menuMusic = PlayerPrefs.GetInt("menuMusic", 1) != 0;
        public int quality = Mathf.Clamp(PlayerPrefs.GetInt("quality", 2), 0, 2);
        public bool fxaa = PlayerPrefs.GetInt("fxaa") != 0;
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
            Map = PlayerPrefs.GetInt("map"),
            TurnSeconds = PlayerPrefs.GetInt("turnSeconds", 0),
            Game = PlayerPrefs.GetInt("game"),
            PistiTarget = PlayerPrefs.GetInt("pistiTarget", 151),
            PistiFour = PlayerPrefs.GetInt("pistiFour", 1) != 0
        };
        public ushort port = 7777;
        public string address = "127.0.0.1";

        public void ApplyGraphics(Camera camera)
        {
            var data = camera.GetUniversalAdditionalCameraData();
            // Renderer 1 shares the post resources but does not schedule SSAO.
            data.SetRenderer(quality == 2 || !Bootstrap.Current.art ? 0 : 1);
            data.renderShadows = quality > 0;
            data.renderPostProcessing = quality > 0;
            camera.allowMSAA = quality > 0 && !fxaa;
            data.antialiasing = quality > 0 && fxaa
                ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None;
        }

        public void Apply(bool save = false)
        {
            AudioListener.volume = volume;
            if (!save) return;
            PlayerPrefs.SetString("player", name);
            PlayerPrefs.SetInt("avatar", avatar);
            PlayerPrefs.SetInt("finishMove", finishMove);
            PlayerPrefs.SetInt("cosmetics", look);
            PlayerPrefs.SetFloat("look", sensitivity);
            PlayerPrefs.SetFloat("volume", volume);
            PlayerPrefs.SetInt("menuMusic", menuMusic ? 1 : 0);
            PlayerPrefs.SetInt("quality", quality);
            PlayerPrefs.SetInt("fxaa", fxaa ? 1 : 0);
            PlayerPrefs.SetInt("bot", (int)difficulty);
            PlayerPrefs.SetInt("rules", (int)mode);
            PlayerPrefs.SetInt("rounds", rules.Rounds);
            PlayerPrefs.SetInt("stake", rules.Stake);
            PlayerPrefs.SetInt("teams", rules.Teams ? 1 : 0);
            PlayerPrefs.SetInt("assisted", rules.Assisted ? 1 : 0);
            PlayerPrefs.SetInt("doubling", rules.Doubling ? 1 : 0);
            PlayerPrefs.SetInt("partnerDoubling", rules.PartnerDoubling ? 1 : 0);
            PlayerPrefs.SetInt("penalties", rules.Penalties ? 1 : 0);
            PlayerPrefs.SetInt("map", rules.Map);
            PlayerPrefs.SetInt("turnSeconds", rules.TurnSeconds);
            PlayerPrefs.SetInt("game", rules.Game);
            PlayerPrefs.SetInt("pistiTarget", rules.PistiTarget);
            PlayerPrefs.SetInt("pistiFour", rules.PistiFour ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
