using System.Collections.Generic;
using UnityEngine;

namespace Okey.Game
{
    // Söz sesleri Assets/Resources/Voices/v{ses}/emote_{sıra:00}.wav dosyalarından yüklenir.
    // Dosya yoksa sessiz kalınır. Sözlerin sırası Assets/Resources/Voices/lines.txt ile aynıdır.
    public static class Voices
    {
        public const int Count = 4;
        public const int GencAvatar = 2;
        public const int GencVoice = 4;
        static readonly Dictionary<string, AudioClip> cache = new();

        // Karakter → ses. Yeni karakterler eklendikçe burada eşlenir.
        public static int VoiceFor(int avatar) => ((avatar % Count) + Count) % Count;

        // Sözler (T paneli / Cemal Dayı cevapları): Genç karakteri kendi özel kayıtlarını (v4) kullanır.
        public static int EmoteVoiceFor(int avatar) => avatar == GencAvatar ? GencVoice : VoiceFor(avatar);

        // Kumar masası sözleri: Voices/v{n}/kumar_{anahtar}. Anahtarlar Tools/Voices/make_voices_voxcpm.py CASINO listesinde.
        public static AudioClip Casino(int voice, string key) =>
            string.IsNullOrEmpty(key) ? null : Resources.Load<AudioClip>($"Voices/v{VoiceFor(voice)}/kumar_{key}");

        // Kart ve zar masası sözleri: Voices/v{n}/masa_{anahtar} (Tools/Voices/make_parlor_voices.py).
        public static AudioClip Parlor(int voice, string key) =>
            string.IsNullOrEmpty(key) ? null : Resources.Load<AudioClip>($"Voices/v{VoiceFor(voice)}/masa_{key}");

        // Krupiye sözleri: Voices/krupiye/{anahtar} (Tools/Voices/make_casino_voices.py).
        public static AudioClip Dealer(string key) =>
            string.IsNullOrEmpty(key) ? null : Resources.Load<AudioClip>($"Voices/krupiye/{key}");

        // Sohbet ve gülme tek tek yüklenir: klasörün hepsini (60 dosya, ~8 MB) birden yüklemek oyunu takılatıyordu.
        const int ChatterCount = 6;
        static readonly int[] lastChatter = { -1, -1, -1, -1 };

        public static AudioClip Chatter(int voice)
        {
            int v = VoiceFor(voice);
            int i = Random.Range(0, lastChatter[v] < 0 ? ChatterCount : ChatterCount - 1);
            if (lastChatter[v] >= 0 && i >= lastChatter[v]) i++;
            lastChatter[v] = i;
            return Cached($"Voices/v{v}/sohbet_{i:00}");
        }

        public static AudioClip Laugh(int voice) => Cached($"Voices/v{VoiceFor(voice)}/gulme_00");

        static AudioClip Cached(string path)
        {
            if (!cache.TryGetValue(path, out var clip))
                cache[path] = clip = Resources.Load<AudioClip>(path);
            return clip;
        }

        public static AudioClip Emote(int voice, int index)
        {
            if ((uint)index >= Emotes.Lines.Length) return null;
            int slot = voice == GencVoice ? GencVoice : VoiceFor(voice);
            string path = $"Voices/v{slot}/emote_{index:00}";
            if (!cache.TryGetValue(path, out var clip))
                cache[path] = clip = Resources.Load<AudioClip>(path);
            if (!clip && slot == GencVoice)
                return Emote(VoiceFor(GencAvatar), index);
            return clip;
        }
    }
}
