using UnityEngine;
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
        public int quality = PlayerPrefs.GetInt("quality", QualitySettings.GetQualityLevel());
        public Difficulty difficulty = (Difficulty)PlayerPrefs.GetInt("bot", 1);
        public RuleMode mode = (RuleMode)PlayerPrefs.GetInt("rules");
        public ushort port = 7777;
        public string address = "127.0.0.1";

        public void Apply(bool save = false)
        {
            AudioListener.volume = volume;
            QualitySettings.SetQualityLevel(quality);
            if (!save) return;
            PlayerPrefs.SetString("player", name);
            PlayerPrefs.SetInt("avatar", avatar);
            PlayerPrefs.SetFloat("look", sensitivity);
            PlayerPrefs.SetFloat("volume", volume);
            PlayerPrefs.SetInt("quality", quality);
            PlayerPrefs.SetInt("bot", (int)difficulty);
            PlayerPrefs.SetInt("rules", (int)mode);
            PlayerPrefs.Save();
        }
    }
}
