using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Okey.Game
{
    // Loads real Okey tile placement sounds from StreamingAssets/TileSounds/ or Downloads/tas*.mp3|.wav|.ogg.
    // If a longer recording (e.g. a YouTube tile-sound video saved as tas.mp3) is provided, automatically
    // extracts clean isolated tile-clack transients from the middle of the recording!
    internal sealed class TileAudio
    {
        readonly MonoBehaviour host;
        readonly List<AudioClip> customClips = new();
        readonly AudioClip fallbackRack, fallbackFelt, fallbackFlip;
        Coroutine loadRoutine;

        public TileAudio(MonoBehaviour coroutineHost)
        {
            host = coroutineHost;
            fallbackRack = Ambience.MakeTileClip("TaşIstaka", false, false, 12);
            fallbackFelt = Ambience.MakeTileClip("TaşÇuha", true, true, 24);
            fallbackFlip = Ambience.MakeTileClip("TaşÇevir", false, true, 36);
            if (host) loadRoutine = host.StartCoroutine(LoadCustomSounds());
        }

        public static bool IsTileSoundFileName(string nameWithoutExt)
        {
            if (string.IsNullOrEmpty(nameWithoutExt)) return false;
            string n = nameWithoutExt.Trim().ToLowerInvariant();
            return n == "tas" || n == "taş" || n.StartsWith("tas_") || n.StartsWith("tas-") ||
                n.StartsWith("taş_") || n.StartsWith("taş-") || n.StartsWith("okey_tas") ||
                n.StartsWith("okey-tas") || n.StartsWith("okeytas") || n.Contains("RS5VAbJ084E".ToLowerInvariant());
        }

        public AudioClip PickClip(Okey.Core.EventKind kind)
        {
            if (customClips.Count > 0)
                return customClips[UnityEngine.Random.Range(0, customClips.Count)];
            return kind switch
            {
                Okey.Core.EventKind.Discard or Okey.Core.EventKind.Open or Okey.Core.EventKind.AddToMeld
                    or Okey.Core.EventKind.Swap or Okey.Core.EventKind.MoveMeld => fallbackFelt,
                Okey.Core.EventKind.MoveRack => fallbackFlip,
                _ => fallbackRack
            };
        }

        IEnumerator LoadCustomSounds()
        {
            var files = new List<(string path, AudioType type)>();
            string localDir = Path.Combine(Application.streamingAssetsPath, "TileSounds");
            CollectDir(localDir, files, matchAll: true);
            string exeDir = Path.GetDirectoryName(Application.dataPath);
            if (!string.IsNullOrEmpty(exeDir))
                CollectDir(Path.Combine(exeDir, "TileSounds"), files, matchAll: true);
            string downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            CollectDir(downloads, files, matchAll: false);

            foreach (var (path, type) in files)
            {
                string uri = new Uri(path).AbsoluteUri;
                using var req = UnityWebRequestMultimedia.GetAudioClip(uri, type);
                if (req.downloadHandler is DownloadHandlerAudioClip dh)
                {
                    dh.streamAudio = false;
                    dh.compressed = false;
                }
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success) continue;
                var clip = DownloadHandlerAudioClip.GetContent(req);
                if (!clip || clip.samples < 512) continue;

                if (clip.length <= 1.2f)
                {
                    customClips.Add(clip);
                }
                else
                {
                    ExtractMidHits(clip);
                    UnityEngine.Object.Destroy(clip);
                }
                if (customClips.Count >= 10) break;
            }
            if (customClips.Count > 0)
                Debug.Log($"OKEY custom tile sounds ready count={customClips.Count}");
            loadRoutine = null;
        }

        static void CollectDir(string dir, List<(string path, AudioType type)> dest, bool matchAll)
        {
            if (!Directory.Exists(dir)) return;
            string[] list;
            try { list = Directory.GetFiles(dir); }
            catch { return; }
            foreach (string file in list)
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                AudioType type = ext switch
                {
                    ".wav" => AudioType.WAV,
                    ".mp3" => AudioType.MPEG,
                    ".ogg" => AudioType.OGGVORBIS,
                    _ => AudioType.UNKNOWN
                };
                if (type == AudioType.UNKNOWN) continue;
                string name = Path.GetFileNameWithoutExtension(file);
                if (!matchAll && !IsTileSoundFileName(name)) continue;
                dest.Add((file, type));
            }
        }

        void ExtractMidHits(AudioClip src)
        {
            int sr = src.frequency;
            int ch = src.channels;
            int totalFrames = src.samples;
            // Sample up to 35 seconds from the middle of the recording (starting around 25% in).
            int startFrame = Mathf.Clamp(totalFrames / 4, 0, Mathf.Max(0, totalFrames - sr * 4));
            int readFrames = Mathf.Min(totalFrames - startFrame, sr * 35);
            if (readFrames < sr / 2) return;

            float[] raw = new float[readFrames * ch];
            try { if (!src.GetData(raw, startFrame)) return; }
            catch { return; }

            // Collapse to mono & compute short 4ms RMS envelope.
            float[] mono = new float[readFrames];
            for (int i = 0; i < readFrames; i++)
            {
                float sum = 0f;
                for (int c = 0; c < ch; c++) sum += raw[i * ch + c];
                mono[i] = sum / ch;
            }

            int win = Mathf.Max(1, sr / 250); // 4ms
            int bins = readFrames / win;
            float[] env = new float[bins];
            float maxEnv = 0f, avgEnv = 0f;
            for (int b = 0; b < bins; b++)
            {
                float peak = 0f;
                int o = b * win;
                for (int j = 0; j < win; j++)
                {
                    float a = Mathf.Abs(mono[o + j]);
                    if (a > peak) peak = a;
                }
                env[b] = peak;
                if (peak > maxEnv) maxEnv = peak;
                avgEnv += peak;
            }
            if (maxEnv < .02f) return;
            avgEnv /= Mathf.Max(1, bins);

            // Pick up to 8 sharpest isolated transient peaks (real tile clicks) separated by >= 0.4s.
            float thresh = Mathf.Max(avgEnv * 2.6f, maxEnv * .34f);
            int minGapBins = Mathf.Max(1, (int)(.42f * sr / win));
            var candidates = new List<(int bin, float score)>();
            for (int b = 4; b < bins - 45; b++)
            {
                if (env[b] < thresh) continue;
                if (env[b] >= env[b - 1] && env[b] >= env[b + 1])
                {
                    // Favor sharp impulsive attacks (loud peak right after a quieter pre-window).
                    float pre = (env[b - 4] + env[b - 3] + env[b - 2]) / 3f;
                    float sharpness = env[b] / Mathf.Max(.005f, pre + .015f);
                    candidates.Add((b, env[b] * Mathf.Min(sharpness, 6f)));
                }
            }
            candidates.Sort((x, y) => y.score.CompareTo(x.score));

            var pickedBins = new List<int>();
            foreach (var cand in candidates)
            {
                if (pickedBins.Count >= 8) break;
                bool far = true;
                for (int i = 0; i < pickedBins.Count; i++)
                    if (Mathf.Abs(pickedBins[i] - cand.bin) < minGapBins) { far = false; break; }
                if (far) pickedBins.Add(cand.bin);
            }

            int preFrames = sr / 80;     // 12.5ms lead-in
            int postFrames = sr * 18 / 100; // 180ms tail
            int sliceLen = preFrames + postFrames;
            int fadeIn = sr / 250;       // 4ms
            int fadeOut = sr / 40;       // 25ms

            for (int k = 0; k < pickedBins.Count; k++)
            {
                int center = pickedBins[k] * win;
                int s0 = Mathf.Clamp(center - preFrames, 0, readFrames - sliceLen);
                float[] slice = new float[sliceLen];
                float localMax = .001f;
                for (int i = 0; i < sliceLen; i++)
                {
                    float v = mono[s0 + i];
                    if (Mathf.Abs(v) > localMax) localMax = Mathf.Abs(v);
                    slice[i] = v;
                }
                float gain = .85f / localMax;
                for (int i = 0; i < sliceLen; i++)
                {
                    float f = 1f;
                    if (i < fadeIn) f = (float)i / fadeIn;
                    else if (i > sliceLen - fadeOut) f = (float)(sliceLen - i) / fadeOut;
                    slice[i] = Mathf.Clamp(slice[i] * gain * f, -.95f, .95f);
                }
                var c = AudioClip.Create($"OkeyTas_{k + 1}", sliceLen, 1, sr, false);
                c.SetData(slice, 0);
                customClips.Add(c);
            }
        }

        public void Dispose()
        {
            if (loadRoutine != null && host) host.StopCoroutine(loadRoutine);
            foreach (var c in customClips) if (c) UnityEngine.Object.Destroy(c);
            customClips.Clear();
            if (fallbackRack) UnityEngine.Object.Destroy(fallbackRack);
            if (fallbackFelt) UnityEngine.Object.Destroy(fallbackFelt);
            if (fallbackFlip) UnityEngine.Object.Destroy(fallbackFlip);
        }
    }
}
