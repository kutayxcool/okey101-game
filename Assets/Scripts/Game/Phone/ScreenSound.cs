using System.Collections.Generic;
using UnityEngine;

namespace Okey.Game
{
    /// <summary>Telefonun ve mobil oyunların sesleri (Mobil/Ses): kısa efektler ve oyunun arkasında dönen müzik.</summary>
    internal static class ScreenSound
    {
        sealed class Player : MonoBehaviour
        {
            internal AudioSource[] shots;
            internal AudioSource tune, hum;
            internal int next;
            internal float tuneTo, humTo;
            void Update()
            {
                float step = Time.unscaledDeltaTime * 1.6f;
                tune.volume = Mathf.MoveTowards(tune.volume, tuneTo, step);
                hum.volume = Mathf.MoveTowards(hum.volume, humTo, step * 3);
                if (tuneTo == 0 && tune.volume == 0 && tune.isPlaying) tune.Stop();
                if (humTo == 0 && hum.volume == 0 && hum.isPlaying) hum.Stop();
            }
        }

        static Player player;
        static readonly Dictionary<string, AudioClip> clips = new();
        static float Sfx => Bootstrap.Current ? Mathf.Clamp01(Bootstrap.Current.settings.sfxVolume) : 1;
        static float Music => Bootstrap.Current ? Mathf.Clamp01(Bootstrap.Current.settings.musicVolume) : 1;

        /// <summary>Mobil oyunların müziği (uygulamadaki hoparlör düğmesi).</summary>
        internal static bool MusicOn
        {
            get => PlayerPrefs.GetInt("okey_mobil_muzik", 1) == 1;
            set { PlayerPrefs.SetInt("okey_mobil_muzik", value ? 1 : 0); if (player) player.tuneTo = value && player.tune.clip ? Level : 0; if (value) Resume(); }
        }
        static float Level => .34f * Music;

        static Player Get()
        {
            if (player) return player;
            var o = new GameObject("Telefon sesi");
            Object.DontDestroyOnLoad(o);
            player = o.AddComponent<Player>();
            AudioSource New(bool loop)
            {
                var a = o.AddComponent<AudioSource>();
                a.playOnAwake = false;
                a.spatialBlend = 0;
                a.loop = loop;
                a.ignoreListenerPause = true;
                return a;
            }
            player.shots = new AudioSource[10];
            for (int i = 0; i < player.shots.Length; i++) player.shots[i] = New(false);
            player.tune = New(true);
            player.hum = New(true);
            player.tune.volume = player.hum.volume = 0;
            return player;
        }

        internal static AudioClip Clip(string name)
        {
            if (!clips.TryGetValue(name, out var c) || !c) clips[name] = c = Resources.Load<AudioClip>("Mobil/Ses/" + name);
            return c;
        }

        internal static void Play(string name, float volume = 1, float pitch = 1)
        {
            var c = string.IsNullOrEmpty(name) ? null : Clip(name);
            if (!c) return;
            var p = Get();
            var a = p.shots[p.next = (p.next + 1) % p.shots.Length];
            a.Stop();
            a.clip = c;
            a.pitch = pitch;
            a.volume = volume * Sfx;
            a.Play();
        }

        /// <summary>Oyunun seslendirme klasöründen bir söz (krupiye gibi).</summary>
        internal static void Voice(string path)
        {
            var c = Resources.Load<AudioClip>("Voices/" + path);
            if (c) { clips["#" + path] = c; Play("#" + path, .9f); }
        }

        /// <summary>Oyun müziği; null susturur.</summary>
        internal static void Tune(string name)
        {
            if (name == null && !player) return;
            var p = Get();
            var c = name == null ? null : Clip(name);
            if (!c) { p.tuneTo = 0; p.tune.clip = p.tune.volume > 0 ? p.tune.clip : null; return; }
            if (p.tune.clip != c) { p.tune.Stop(); p.tune.clip = c; p.tune.volume = 0; }
            p.tuneTo = MusicOn ? Level : 0;
            if (MusicOn) Resume();
        }

        static void Resume() { if (player && player.tune.clip && !player.tune.isPlaying) player.tune.Play(); }

        /// <summary>Süren ses (uçak motoru, dönen top); null ya da 0 keser.</summary>
        internal static void Hum(string name, float volume = .5f, float pitch = 1)
        {
            if (name == null) { if (player) player.humTo = 0; return; }
            var p = Get();
            var c = Clip(name);
            if (p.hum.clip != c) { p.hum.Stop(); p.hum.clip = c; }
            p.hum.pitch = pitch;
            p.humTo = volume * Sfx;
            if (!p.hum.isPlaying) p.hum.Play();
        }

        internal static void Quiet() { Tune(null); Hum(null); }
    }
}
