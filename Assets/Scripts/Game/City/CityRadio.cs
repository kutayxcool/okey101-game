using System;
using System.Collections;
using System.Collections.Generic;
using Okey.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using Random = UnityEngine.Random;

namespace Okey.Game
{
    /// <summary>
    /// Araç radyosu: Q ile gezilen beş istasyon ve oyuncunun kendi müzik klasörü. İstasyonlar araçtayken de değilken de sürer;
    /// yeniden açılınca şarkının başından değil, o anki yerinden duyulur. Bisiklette radyo yoktur.
    /// </summary>
    internal sealed class CityRadio : MonoBehaviour
    {
        internal static CityRadio Current { get; private set; }

        // ShopRadio.Clip'in parçaları, istasyon adıyla.
        internal static readonly (string name, int clip)[] Stations =
            { ("Plak Radyo", 1), ("Boğaz FM", 2), ("Caz Durağı", 3), ("Düğün FM", 4), ("Gece Yayını", 5) };

        AudioSource music, hiss;
        List<(string name, string path, AudioType type)> songs;
        int track;
        bool loading;
        float quiet;

        /// <summary>0 kapalı, 1–5 istasyon, 6 kendi klasörü.</summary>
        internal static int Station
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("rideRadio", 2), 0, Stations.Length + 1);
            private set => PlayerPrefs.SetInt("rideRadio", value);
        }
        internal bool Playing => music.isPlaying && music.volume > .01f;
        internal string Song => music.clip ? music.clip.name : null;

        internal static void Begin(Transform root)
        {
            Current = Shapes.Root(root, "Araç radyosu").gameObject.AddComponent<CityRadio>();
            AudioSource Make()
            {
                var s = Current.gameObject.AddComponent<AudioSource>();
                (s.playOnAwake, s.loop, s.spatialBlend, s.volume) = (false, true, 0, 0);
                return s;
            }
            (Current.music, Current.hiss) = (Make(), Make());
            Current.hiss.clip = CitySounds.Static;
        }

        void OnDestroy() { if (Current == this) Current = null; }

        static bool Has(Vehicle v) => v != null && v.Spec.Kind != Okey.Core.Career.RideKind.Bicycle;
        // Kendi aracımızda ya da arkadaşın aracında yolcuyken.
        static Vehicle Seat => CityRides.Riding != null ? CityRides.Current.Machine : TownLift.On ? TownLift.Current.Machine : null;

        void Update()
        {
            var seat = Seat;
            bool on = Has(seat) && Station > 0;
            if (Has(seat) && !HouseHud.Paused && Keyboard.current?.qKey.wasPressedThisFrame == true) Turn(1);
            hiss.volume = Mathf.MoveTowards(hiss.volume, 0, Time.unscaledDeltaTime * .5f);
            if (hiss.volume <= 0 && hiss.isPlaying) hiss.Stop();
            float level = !on || CareerMode.AtTable || HouseHud.Frozen || Time.unscaledTime < quiet ? 0 : .5f * Bootstrap.Current.settings.musicVolume;
            music.volume = Mathf.MoveTowards(music.volume, level, Time.unscaledDeltaTime * (level > 0 ? .9f : 2.4f));
            if (level > 0 && !music.isPlaying && !loading) Tune(false);
            else if (level <= 0 && music.volume <= 0 && music.isPlaying) music.Stop();
            // Klasördeki şarkı bitince sıradaki başlar.
            if (level > 0 && Station > Stations.Length && !loading && songs is { Count: > 1 } && music.clip && music.isPlaying && music.time > music.clip.length - .6f) { track = (track + 1) % songs.Count; Tune(false); }
        }

        /// <summary>Sıradaki istasyon; klasör boşsa atlanır.</summary>
        internal void Turn(int step)
        {
            int n = Stations.Length + 2;
            Station = (Station + step + n) % n;
            if (Station == Stations.Length + 1)
            {
                songs = Radio.Songs();
                if (songs.Count == 0) { Station = 0; Say("Radyo kapalı. Kendi şarkıların için RadioMusic klasörüne dosya koy."); music.Stop(); return; }
                track = Random.Range(0, songs.Count);
            }
            Say(Station == 0 ? "Radyo kapalı" : Station <= Stations.Length ? $"Radyo: {Lang.T(Stations[Station - 1].name)}" : $"Kendi şarkıların: {songs[track].name}");
            if (Station == 0) return;
            hiss.volume = .16f * Bootstrap.Current.settings.musicVolume;
            hiss.time = Random.Range(0, hiss.clip.length * .5f);
            hiss.Play();
            quiet = Time.unscaledTime + .28f;
            Tune(true);
        }

        static void Say(string what) => Bootstrap.Current.ui.Toast(what);

        void Tune(bool fresh)
        {
            if (fresh) { StopAllCoroutines(); loading = false; music.volume = 0; }
            music.Stop();
            if (Station <= Stations.Length)
            {
                var clip = ShopRadio.Clip(Stations[Station - 1].clip);
                if (!clip) return;
                music.loop = true;
                music.clip = clip;
                // Yayın biz dinlemezken de sürdü.
                music.time = (Time.unscaledTime + Station * 37) % (clip.length - .1f);
                music.Play();
                return;
            }
            songs ??= Radio.Songs();
            if (songs.Count == 0) { Station = 0; return; }
            loading = true;
            StartCoroutine(Load(songs[track %= songs.Count]));
        }

        IEnumerator Load((string name, string path, AudioType type) song)
        {
            using var req = UnityWebRequestMultimedia.GetAudioClip(new Uri(song.path).AbsoluteUri, song.type);
            if (req.downloadHandler is DownloadHandlerAudioClip dh) dh.streamAudio = true;
            yield return req.SendWebRequest();
            var clip = req.result == UnityWebRequest.Result.Success ? DownloadHandlerAudioClip.GetContent(req) : null;
            if (!clip)
            {
                Debug.LogWarning($"OKEY araç radyosu açamadı ({song.name}): {req.error}");
                // Bozuk dosya listeden düşer, sıradaki denenir.
                songs.RemoveAll(s => s.path == song.path);
                loading = false;
                if (songs.Count == 0) Station = 0;
                yield break;
            }
            clip.name = song.name;
            music.loop = songs.Count == 1;
            music.clip = clip;
            music.time = 0;
            music.Play();
            loading = false;
        }
    }
}
