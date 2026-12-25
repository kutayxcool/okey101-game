using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Okey.Game.Audio;
using UnityEngine;
using Okey.Core;
using UnityEngine.Networking;
using static Okey.Game.Shapes;
using Debug = UnityEngine.Debug;

namespace Okey.Game
{
    // Vintage Turkish kahvehane tabletop radio placed slightly behind-right of Seat 0.
    // The player sitting next to it physically holds Left Click on the brass Volume / Channel knobs and drags to turn them!
    internal sealed class Radio
    {
        public sealed class Channel
        {
            public string Name;
            public string Path;
            public AudioType Type;
            public AudioClip BuiltInClip;
            public float Freq;
            public float SavedTime;
        }

        public static string MusicFolderPath
        {
            get
            {
                string gameRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                return Path.Combine(gameRoot, "RadioMusic");
            }
        }

        public static string EnsureMusicFolder()
        {
            string folder = MusicFolderPath;
            try
            {
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
                string readme = Path.Combine(folder, "BENI_OKU.txt");
                if (!File.Exists(readme))
                {
                    File.WriteAllText(readme,
                        "Okey 101 Kahvehane — Radyo Müzik Klasörü\r\n" +
                        "-----------------------------------------\r\n" +
                        "Bu klasöre .mp3, .wav veya .ogg uzantılı müzik dosyalarınızı kopyalayabilirsiniz.\r\n" +
                        "Oyun içinde Y tuşuna basarak (veya 3B radyonun KANAL düğmesini çevirerek) şarkılarınızı dinleyebilirsiniz.\r\n");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"OKEY RadioMusic klasörü oluşturulamadı: {ex.Message}");
            }
            return folder;
        }

        public static bool OpenMusicFolder()
        {
            string folder = EnsureMusicFolder();
            if (Application.isBatchMode) return Directory.Exists(folder);
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"\"{folder}\"",
                    UseShellExecute = true
                });
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"OKEY RadioMusic klasörü açılamadı: {ex.Message}");
                return false;
            }
        }

        // Placed right beside Seat 0's right side (mirroring the left side table at x=-0.77, z=-1.66),
        // angled dead-on toward Seat 0's eye (0, 1.50, -1.63) so the glowing dial and knobs are clearly visible!
        public static readonly Vector3 TablePos = new(.82f, 0f, -1.58f);
        public static readonly Quaternion TableRot = Quaternion.Euler(0, -94f, 0);

        readonly MonoBehaviour host;
        readonly Transform root, needle, volKnob, tuneKnob, skipBtn;
        readonly TextMesh dialText;
        readonly AudioSource music, sfx;
        readonly List<Channel> channels = new();
        readonly Dictionary<string, AudioClip> loaded = new();
        static AudioClip staticClip, knobClip;

        Coroutine loadRoutine;
        int channelIndex = -1; // -1 = Kapalı
        int lastSeekSeq;
        float volume;
        float tuneDialValue; // Smooth continuous 0..1 dial value while dragging the tuning knob.
        float lastVolClick;
        float skipPress;

        public int ChannelIndex => channelIndex;
        public int ChannelCount => channels.Count;
        public float Volume => volume;
        public float PlaybackTime => channelIndex >= 0 && channelIndex < channels.Count
            ? (music && music.clip && music.isPlaying ? music.time : channels[channelIndex].SavedTime)
            : 0f;
        public float TrackLength => music && music.clip ? music.clip.length : 0f;
        public string CurrentTimeText => channelIndex < 0
            ? "--:--"
            : (TrackLength > 1f ? $"{FormatTime(PlaybackTime)} / {FormatTime(TrackLength)}" : FormatTime(PlaybackTime));
        public string CurrentName => channelIndex >= 0 && channelIndex < channels.Count ? channels[channelIndex].Name : "Kapalı";
        public string CurrentFreq => channelIndex >= 0 && channelIndex < channels.Count ? $"{channels[channelIndex].Freq:F1} FM" : "---";
        public IReadOnlyList<Channel> Channels => channels;
        public Vector3 WorldPos => root.position + Vector3.up * .90f;
        public Vector3 VolKnobWorld => volKnob.position;
        public Vector3 TuneKnobWorld => tuneKnob.position;
        public Vector3 SkipBtnWorld => skipBtn.position;

        public Radio(Transform roomRoot, MonoBehaviour coroutineHost)
        {
            host = coroutineHost;
            volume = Mathf.Clamp01(PlayerPrefs.GetFloat("radioVol", .45f));
            lastVolClick = volume;

            DiscoverChannels();

            // Wooden corner stand + nostalgic 1970s Turkish kahvehane wood & brass tabletop radio.
            root = Root(roomRoot, "RadyoMasası", TablePos);
            root.localRotation = TableRot;

            // Sturdy wooden radio stand right beside/behind Seat 0's right shoulder.
            Box(root, new(0, .74f, 0), new(.56f, .04f, .38f), 0x5d321c);
            foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                Box(root, new(sx * .23f, .36f, sz * .14f), new(.045f, .72f, .045f), 0x4b2816);
            Box(root, new(0, .24f, 0), new(.46f, .025f, .28f), 0x5d321c);

            // Vintage radio wooden cabinet sitting on the stand (y = 0.76), tilted slightly up toward seated eye.
            var body = Root(root, "Radyo", new(0, .76f, 0));
            body.localRotation = Quaternion.Euler(-10f, 0, 0);
            Box(body, new(0, .155f, 0), new(.48f, .29f, .24f), 0x6b381b);
            // Dark recessed front bezel + brass frame strips.
            Box(body, new(0, .155f, .121f), new(.455f, .265f, .012f), 0x261912);
            Box(body, new(0, .286f, .124f), new(.468f, .014f, .016f), 0xcf9c4b);
            Box(body, new(0, .024f, .124f), new(.468f, .014f, .016f), 0xcf9c4b);

            // Woven cream speaker grille on the left side + brass horizontal slats.
            Box(body, new(-.095f, .155f, .126f), new(.225f, .195f, .008f), 0xd8c398);
            for (int i = -2; i <= 2; i++)
                Box(body, new(-.095f, .155f + i * .036f, .131f), new(.228f, .005f, .005f), 0xb8863c);

            // Warm backlit amber tuning dial at top-right + sliding red needle + live 3D station text!
            Box(body, new(.115f, .212f, .126f), new(.175f, .072f, .008f), 0xffcb6b, true);
            needle = Box(body, new(.115f, .212f, .133f), new(.004f, .062f, .005f), 0xc92218, true);

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            dialText = MakeLabel(body, "DialYazi", new(.115f, .214f, .135f), "KAPALI", 26, .0016f, new Color(.18f, .09f, .04f), font);
            MakeLabel(body, "SesEtiket", new(.068f, .052f, .132f), "SES", 20, .0014f, new Color(.95f, .80f, .48f), font);
            MakeLabel(body, "KanalEtiket", new(.162f, .052f, .132f), "KANAL", 20, .0014f, new Color(.95f, .80f, .48f), font);

            // Physical brass +1 DK fast-forward push-button centered neatly between the dial and knobs (Spot.RadioSkip).
            skipBtn = Root(body, "IleriSarDugmesi", new(.115f, .154f, .133f));
            Box(skipBtn, Vector3.zero, new(.096f, .026f, .018f), 0xd9a84e);
            MakeLabel(skipBtn, "IleriSarYazi", new(0f, 0f, .0105f), "+1 DK >>", 19, .0011f, new Color(.14f, .08f, .04f), font);
            Target(body, new(.115f, .154f, .142f), new(.102f, .032f, .055f), Spot.RadioSkip, 2);

            // Left brass rotary knob = VOLUME (Spot.RadioVolume). Pivot rotates cleanly around front-panel +Z!
            volKnob = Root(body, "SesDugmesi", new(.068f, .100f, .136f));
            Disc(volKnob, Vector3.zero, .046f, .028f, 0xd9a84e).localRotation = Quaternion.Euler(90, 0, 0);
            Box(volKnob, new(0, .013f, .015f), new(.005f, .018f, .005f), 0x281910);
            Target(body, new(.068f, .100f, .142f), new(.076f, .058f, .060f), Spot.RadioVolume, 0);

            // Right brass rotary knob = CHANNEL TUNING (Spot.RadioTune). Pivot rotates cleanly around front-panel +Z!
            tuneKnob = Root(body, "KanalDugmesi", new(.162f, .100f, .136f));
            Disc(tuneKnob, Vector3.zero, .046f, .028f, 0xd9a84e).localRotation = Quaternion.Euler(90, 0, 0);
            Box(tuneKnob, new(0, .013f, .015f), new(.005f, .018f, .005f), 0x281910);
            Target(body, new(.162f, .100f, .142f), new(.076f, .058f, .060f), Spot.RadioTune, 1);

            // Chrome telescopic antenna on top.
            var ant = Root(body, "Anten", new(-.18f, .30f, -.04f));
            ant.localRotation = Quaternion.Euler(-14, 0, 18);
            Disc(ant, new(0, .24f, 0), .007f, .48f, 0xc8ccce);
            Ball(ant, new(0, .485f, 0), Vector3.one * .016f, 0xd8dcde);

            music = body.gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.spatialBlend = .30f; // Warm kahvehane room sound radiating from the radio.
            music.minDistance = 2.0f;
            music.maxDistance = 14f;
            music.volume = volume;

            sfx = body.gameObject.AddComponent<AudioSource>();
            sfx.spatialBlend = .35f;

            EnsureClips();
            UpdateKnobs();
        }

        static TextMesh MakeLabel(Transform parent, string name, Vector3 pos, string text, int size, float scale, Color col, Font font)
        {
            var t = Root(parent, name, pos);
            t.localRotation = Quaternion.Euler(0, 180f, 0); // Face +Z outward from radio front panel.
            t.localScale = Vector3.one * scale;
            var tm = t.gameObject.AddComponent<TextMesh>();
            tm.font = font;
            if (font && font.material) t.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            tm.text = text;
            tm.fontSize = size;
            tm.fontStyle = FontStyle.Bold;
            tm.alignment = TextAlignment.Center;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = col;
            return tm;
        }

        static void EnsureClips()
        {
            if (!staticClip)
            {
                const int n = 18500;
                float[] s = new float[n];
                var r = new System.Random(777);
                float lp = 0f, hp = 0f;
                for (int i = 0; i < n; i++)
                {
                    float t = i / 44100f;
                    float u = (float)i / n;
                    float env = Mathf.Sin(Mathf.PI * u);
                    float raw = (float)(r.NextDouble() * 2 - 1);
                    lp = lp * .55f + raw * .45f;
                    hp = lp - (hp * .88f + lp * .12f);
                    float sweep = Mathf.Sin(2f * Mathf.PI * (1400f + 900f * u) * t) * .05f;
                    s[i] = (hp * .42f + sweep) * env * .32f;
                }
                staticClip = AudioClip.Create("RadyoCızırtı", n, 1, 44100, false);
                staticClip.SetData(s, 0);
            }
            if (!knobClip)
            {
                const int n = 1400;
                float[] s = new float[n];
                var r = new System.Random(778);
                for (int i = 0; i < n; i++)
                {
                    float t = i / 44100f;
                    s[i] = ((float)(r.NextDouble() * 2 - 1) * .5f + Mathf.Sin(2f * Mathf.PI * 950f * t) * .25f)
                        * Mathf.Exp(-260f * t) * .45f;
                }
                knobClip = AudioClip.Create("RadyoDüğme", n, 1, 44100, false);
                knobClip.SetData(s, 0);
            }
        }

        public void RefreshChannels() => DiscoverChannels();

        void DiscoverChannels()
        {
            string activePath = channelIndex >= 0 && channelIndex < channels.Count ? channels[channelIndex].Path : null;
            bool wasBuiltIn = channelIndex >= 0 && channelIndex < channels.Count && channels[channelIndex].BuiltInClip != null;
            var savedTimes = channels.ToDictionary(c => c.Path ?? "__builtin__", c => c.SavedTime, StringComparer.OrdinalIgnoreCase);

            channels.Clear();

            // Always include a built-in instrumental Kahvehane FM station so the radio works immediately out of the box.
            var builtInClip = Application.isBatchMode ? null : new KahvehaneMenuMusicGenerator().GetOrCreateClip();
            channels.Add(new Channel
            {
                Name = "Kahvehane FM",
                Path = null,
                BuiltInClip = builtInClip,
                Freq = 88.6f,
                SavedTime = savedTimes.TryGetValue("__builtin__", out float bt) ? bt : 0f
            });

            var found = Songs();
            for (int i = 0; i < found.Count; i++)
            {
                channels.Add(new Channel
                {
                    Name = found[i].name,
                    Path = found[i].path,
                    Type = found[i].type,
                    Freq = 91.8f + i * 2.8f,
                    SavedTime = savedTimes.TryGetValue(found[i].path, out float st) ? st : 0f
                });
            }

            if (wasBuiltIn) channelIndex = 0;
            else if (!string.IsNullOrEmpty(activePath))
                channelIndex = channels.FindIndex(c => string.Equals(c.Path, activePath, StringComparison.OrdinalIgnoreCase));
            else if (channelIndex >= channels.Count)
                channelIndex = -1;

            Debug.Log($"OKEY radio channels={channels.Count} ({string.Join(", ", channels.Select(c => c.Name))})");
        }

        /// <summary>Oyuncunun klasöründeki şarkılar, ada göre sıralı.</summary>
        internal static List<(string name, string path, AudioType type)> Songs()
        {
            var dirs = new List<string> { EnsureMusicFolder() };
            string streamingRadio = Path.Combine(Application.streamingAssetsPath, "Radio");
            if (Directory.Exists(streamingRadio)) dirs.Add(streamingRadio);

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var found = new List<(string name, string path, AudioType type)>();
            foreach (string dir in dirs)
            {
                string[] files;
                try { files = Directory.GetFiles(dir); }
                catch { continue; }
                foreach (string file in files)
                {
                    string ext = Path.GetExtension(file).ToLowerInvariant();
                    AudioType type = ext switch
                    {
                        ".mp3" => AudioType.MPEG,
                        ".wav" => AudioType.WAV,
                        ".ogg" => AudioType.OGGVORBIS,
                        _ => AudioType.UNKNOWN
                    };
                    if (type == AudioType.UNKNOWN) continue;
                    string rawName = Path.GetFileNameWithoutExtension(file).Trim();
                    if (string.IsNullOrEmpty(rawName) || !seen.Add(rawName)) continue;
                    found.Add((FormatChannelName(rawName), file, type));
                }
            }

            found.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.CurrentCultureIgnoreCase));
            return found;
        }

        static string FormatChannelName(string raw)
        {
            string s = raw.Replace('_', ' ').Replace('-', ' ').Trim();
            if (s.Length == 0) return raw;
            return char.ToUpper(s[0]) + s.Substring(1);
        }

        // Smooth physical knob drag for Volume (mouseDx in pixels). Returns true if changed.
        public bool DragVolume(float mouseDx)
        {
            if (Mathf.Abs(mouseDx) < .05f) return false;
            float next = Mathf.Clamp01(volume + mouseDx * .0028f);
            if (Mathf.Abs(next - volume) < .001f) return false;
            volume = next;
            if (music) music.volume = volume;
            PlayerPrefs.SetFloat("radioVol", volume);
            if (Mathf.Abs(volume - lastVolClick) >= .09f)
            {
                lastVolClick = volume;
                if (sfx && knobClip) { sfx.pitch = .92f + volume * .24f; sfx.PlayOneShot(knobClip, .35f); }
            }
            UpdateKnobs();
            return true;
        }

        // Smooth physical knob drag for Channel Tuning (mouseDx in pixels). Returns true if channel changed.
        public bool DragTune(float mouseDx)
        {
            if (channels.Count == 0 || Mathf.Abs(mouseDx) < .05f) return false;
            tuneDialValue = Mathf.Clamp01(tuneDialValue + mouseDx * .0022f);
            int targetIdx = Mathf.RoundToInt(tuneDialValue * channels.Count) - 1; // -1 = Kapalı, 0..N-1 = channels
            targetIdx = Mathf.Clamp(targetIdx, -1, channels.Count - 1);
            UpdateKnobs(useContinuousDial: true);
            if (targetIdx != channelIndex)
            {
                SelectChannel(targetIdx, syncDial: false);
                return true;
            }
            return false;
        }

        public void SyncState(int remoteChannel, float remoteVolume, float remoteTime = -1f, int remoteSeekSeq = 0)
        {
            if (Mathf.Abs(remoteVolume - volume) > .01f)
            {
                volume = Mathf.Clamp01(remoteVolume);
                if (music) music.volume = volume;
            }
            int clamped = channels.Count == 0 ? -1 : Mathf.Clamp(remoteChannel, -1, channels.Count - 1);
            if (clamped != channelIndex) SelectChannel(clamped, syncDial: true);
            else UpdateKnobs();
            if (remoteSeekSeq != lastSeekSeq)
            {
                lastSeekSeq = remoteSeekSeq;
                if (remoteTime >= 0f && channelIndex >= 0) SeekTo(remoteTime);
            }
        }

        public bool SeekForward(float seconds = 60f)
        {
            if (channelIndex < 0 || channelIndex >= channels.Count) return false;
            float baseTime = music && music.clip && music.isPlaying ? music.time : channels[channelIndex].SavedTime;
            return SeekTo(baseTime + seconds);
        }

        public bool SeekTo(float targetSeconds)
        {
            if (channelIndex < 0 || channelIndex >= channels.Count) return false;
            var ch = channels[channelIndex];
            skipPress = 1f;
            if (sfx && knobClip) { sfx.pitch = 1.24f; sfx.PlayOneShot(knobClip, .5f); }
            if (music && music.clip && music.clip.length > 1f)
            {
                float len = music.clip.length;
                float wrapped = targetSeconds % len;
                if (wrapped < 0f) wrapped += len;
                if (wrapped >= len - .15f) wrapped = 0f;
                ch.SavedTime = wrapped;
                music.time = wrapped;
                if (!music.isPlaying) music.Play();
                return true;
            }
            ch.SavedTime = Mathf.Max(0f, targetSeconds);
            return true;
        }

        public void Tick()
        {
            if (!skipBtn || skipPress <= 0f) return;
            skipPress = Mathf.Max(0f, skipPress - Time.unscaledDeltaTime * 5.5f);
            skipBtn.localPosition = new Vector3(.115f, .154f, .133f - skipPress * .007f);
        }

        static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{total / 60:00}:{total % 60:00}";
        }

        public void SetVolume(float v, bool playClick = true)
        {
            volume = Mathf.Clamp01(v);
            if (music) music.volume = volume;
            PlayerPrefs.SetFloat("radioVol", volume);
            if (playClick && sfx && knobClip) { sfx.pitch = .95f + volume * .2f; sfx.PlayOneShot(knobClip, .40f); }
            else if (!playClick && Mathf.Abs(volume - lastVolClick) >= .09f)
            {
                lastVolClick = volume;
                if (sfx && knobClip) { sfx.pitch = .92f + volume * .24f; sfx.PlayOneShot(knobClip, .28f); }
            }
            UpdateKnobs();
        }

        public void ChangeVolume(float delta) => SetVolume(volume + delta);

        public void NextChannel()
        {
            if (channels.Count == 0) return;
            int next = channelIndex + 1;
            if (next >= channels.Count) next = -1;
            SelectChannel(next);
        }

        public void PrevChannel()
        {
            if (channels.Count == 0) return;
            int prev = channelIndex - 1;
            if (prev < -1) prev = channels.Count - 1;
            SelectChannel(prev);
        }

        public void SelectChannel(int index, bool syncDial = true)
        {
            if (index < -1 || index >= channels.Count) index = -1;
            if (channelIndex >= 0 && channelIndex < channels.Count && music && music.isPlaying)
                channels[channelIndex].SavedTime = music.time;

            channelIndex = index;
            if (syncDial)
                tuneDialValue = channels.Count == 0 ? 0f : (float)(channelIndex + 1) / channels.Count;
            if (loadRoutine != null && host) { host.StopCoroutine(loadRoutine); loadRoutine = null; }
            if (music) music.Stop();
            UpdateKnobs(!syncDial);

            if (sfx && knobClip) sfx.PlayOneShot(knobClip, .55f);
            if (channelIndex < 0) return;
            if (sfx && staticClip) sfx.PlayOneShot(staticClip, Mathf.Max(.2f, volume * .7f));

            var ch = channels[channelIndex];
            if (ch.BuiltInClip)
            {
                PlayClip(ch.BuiltInClip, ch);
                return;
            }
            if (!string.IsNullOrEmpty(ch.Path) && loaded.TryGetValue(ch.Path, out var cached) && cached)
            {
                PlayClip(cached, ch);
                return;
            }
            if (host && !string.IsNullOrEmpty(ch.Path)) loadRoutine = host.StartCoroutine(LoadAndPlay(ch));
        }

        IEnumerator LoadAndPlay(Channel ch)
        {
            string uri = new Uri(ch.Path).AbsoluteUri;
            using var req = UnityWebRequestMultimedia.GetAudioClip(uri, ch.Type);
            if (req.downloadHandler is DownloadHandlerAudioClip dh) dh.streamAudio = true;
            yield return req.SendWebRequest();
            loadRoutine = null;
            if (req.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"OKEY radio load failed ({ch.Name}): {req.error}");
                yield break;
            }
            var clip = DownloadHandlerAudioClip.GetContent(req);
            if (!clip) yield break;
            clip.name = ch.Name;
            loaded[ch.Path] = clip;
            if (channelIndex >= 0 && channels[channelIndex] == ch)
                PlayClip(clip, ch);
        }

        void PlayClip(AudioClip clip, Channel ch)
        {
            if (!music) return;
            music.clip = clip;
            music.volume = volume;
            if (ch.SavedTime > 0f && clip.length > 1f)
                music.time = ch.SavedTime % clip.length;
            else
                music.time = 0f;
            music.Play();
        }

        void UpdateKnobs(bool useContinuousDial = false)
        {
            // Spin cleanly clockwise around the front-panel +Z axis (7 o'clock -> 12 o'clock -> 5 o'clock).
            if (volKnob) volKnob.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-135f, 135f, volume));
            float dial = useContinuousDial
                ? tuneDialValue
                : (channels.Count == 0 ? 0f : (float)(channelIndex + 1) / channels.Count);
            if (tuneKnob) tuneKnob.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-135f, 135f, dial));
            // Viewer looking at +Z sees +X on left and -X on right, so +0.075 -> -0.075 slides left-to-right!
            if (needle) needle.localPosition = new Vector3(.115f + Mathf.Lerp(.075f, -.075f, dial), .212f, .133f);
            if (dialText)
                dialText.text = channelIndex < 0 ? Lang.T("KAPALI") : $"{CurrentName}\n{CurrentFreq}";
        }

        // Kumar masalarında koltuklar farklı yerlerde durur: radyo sehpası koltuk 0'ın yanındaki boş yere taşınır.
        public void Place(Vector3 pos, Quaternion rot)
        {
            if (!root) return;
            root.localPosition = pos;
            root.localRotation = rot;
        }

        public void Dispose()
        {
            if (loadRoutine != null && host) host.StopCoroutine(loadRoutine);
            foreach (var clip in loaded.Values) if (clip) UnityEngine.Object.Destroy(clip);
            loaded.Clear();
        }
    }
}
