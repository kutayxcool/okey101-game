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
        public float sensitivity = PlayerPrefs.GetFloat("look", .15f);
        public float volume = PlayerPrefs.GetFloat("volume", .7f);
        public bool menuMusic = PlayerPrefs.GetInt("menuMusic", 1) != 0;
        public int quality = Mathf.Clamp(PlayerPrefs.GetInt("quality", 2), 0, 2);
        public bool fxaa = PlayerPrefs.GetInt("fxaa") != 0;
        public Difficulty difficulty = (Difficulty)PlayerPrefs.GetInt("bot", 1);
        public RuleMode mode = (RuleMode)PlayerPrefs.GetInt("rules");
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
            PlayerPrefs.SetFloat("look", sensitivity);
            PlayerPrefs.SetFloat("volume", volume);
            PlayerPrefs.SetInt("menuMusic", menuMusic ? 1 : 0);
            PlayerPrefs.SetInt("quality", quality);
            PlayerPrefs.SetInt("fxaa", fxaa ? 1 : 0);
            PlayerPrefs.SetInt("bot", (int)difficulty);
            PlayerPrefs.SetInt("rules", (int)mode);
            PlayerPrefs.Save();
        }
    }
}
