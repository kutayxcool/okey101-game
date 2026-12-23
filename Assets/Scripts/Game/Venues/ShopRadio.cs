using UnityEngine;

namespace Okey.Game
{
    // Dükkânın müziği: açıkken tezgâhtaki hoparlörden çalar, kapıdan da hafifçe duyulur. Parçalar Tools/Mekan/muzik.py
    // ile bestelenmiştir; sırası DecorShop.MusicNames ile aynıdır (0: kapalı).
    internal sealed class ShopRadio : MonoBehaviour
    {
        static readonly string[] files = { null, "plak", "bogaz", "caz", "kina", "gece" };
        OwnShop shop;
        AudioSource source;
        int playing;
        float preview;      // düzenlerken seçilen parça dükkân kapalıyken de duyulur

        internal static ShopRadio Of(OwnShop shop)
        {
            var r = shop.GetComponent<ShopRadio>();
            if (r) return r;
            r = shop.gameObject.AddComponent<ShopRadio>();
            r.shop = shop;
            var at = Shapes.Root(shop.transform, "Hoparlör", new Vector3(shop.S + 2.6f, 2.5f, -7.6f));
            r.source = KiraathanePeople.Source(at.gameObject, 17);
            r.source.minDistance = 2.4f;
            r.source.loop = true;
            r.source.volume = 0;
            return r;
        }

        internal static AudioClip Clip(int music) => music > 0 && music < files.Length ? Resources.Load<AudioClip>("Mekan/Muzik/" + files[music]) : null;

        internal static void Preview(OwnShop shop, int music)
        {
            shop.D.decor.music = music;
            Of(shop).preview = Time.unscaledTime + 25;
        }

        internal bool Playing => source && source.isPlaying && source.volume > .02f;
        internal string Song => source.clip ? source.clip.name : null;

        void Update()
        {
            var v = shop.V;
            int want = v.D.decor.music;
            var app = Bootstrap.Current;
            bool quiet = CareerMode.AtTable || shop.Dark || HouseHud.Frozen || !v.D.open && Time.unscaledTime > preview && !DecorEditor.Current;
            if (want != playing && source.volume < .02f)
            {
                source.Stop();
                source.clip = Clip(want);
                playing = want;
            }
            // İçerisi doluyken uğultunun altında kalmasın diye biraz açılır.
            float level = want != playing || want == 0 || quiet || !app ? 0 : .42f * app.settings.musicVolume;
            source.volume = Mathf.MoveTowards(source.volume, level, Time.unscaledDeltaTime * (want != playing ? 1.6f : .5f));
            if (level > 0 && source.clip && !source.isPlaying) source.Play();
            else if (level <= 0 && source.volume <= 0 && source.isPlaying) source.Pause();
        }
    }
}
