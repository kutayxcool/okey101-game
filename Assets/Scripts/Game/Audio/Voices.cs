using System.Collections.Generic;
using UnityEngine;

namespace Okey.Game
{
    // Söz sesleri Assets/Resources/Voices/v{ses}/emote_{sıra:00}.wav dosyalarından yüklenir.
    // Dosya yoksa sessiz kalınır. Sözlerin sırası Assets/Resources/Voices/lines.txt ile aynıdır.
    public static class Voices
    {
        public const int Count = 4;
        static readonly Dictionary<string, AudioClip> cache = new();

        // Karakter → ses. Yeni karakterler eklendikçe burada eşlenir.
        public static int VoiceFor(int avatar) => ((avatar % Count) + Count) % Count;

        public static AudioClip Chatter(int voice) => SoundBank.Pick($"Voices/v{VoiceFor(voice)}", "sohbet_");
        public static AudioClip Laugh(int voice) => SoundBank.Pick($"Voices/v{VoiceFor(voice)}", "gulme_00");

        public static AudioClip Emote(int voice, int index)
        {
            if ((uint)index >= Emotes.Lines.Length) return null;
            string path = $"Voices/v{VoiceFor(voice)}/emote_{index:00}";
            if (!cache.TryGetValue(path, out var clip))
                cache[path] = clip = Resources.Load<AudioClip>(path);
            return clip;
        }
    }
}
