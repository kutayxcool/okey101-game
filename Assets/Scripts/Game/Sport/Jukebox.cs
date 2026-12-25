using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    /// <summary>
    /// Bilardo salonunun müzik dolabı: altı caz parçası sırayla çalar. Parçayı oyuncu seçer; seçim salonda ve
    /// maçta aynıdır, masaya oturunca parça kaldığı yerden sürer.
    /// </summary>
    internal sealed class Jukebox : MonoBehaviour
    {
        internal static readonly (string name, string note)[] Songs =
        {
            ("Mavi Duman", "Ağır blues, saksafon"),
            ("Gece Vapuru", "Bossa nova, vibrafon ve gitar"),
            ("Son Istaka", "Hızlı swing, trompet"),
            ("Kadife Koltuk", "Balad, saksafon ve piyano"),
            ("Üç Bant", "Bebop, iki nefesli"),
            ("Çınaraltı Valsi", "Caz valsi, vibrafon"),
        };
        const string Key = "cazDolabi";
        static int song = -2;           // -1 kapalı, -2 daha okunmadı
        static float at;                // parçanın kaldığı yer (sn)
        internal static int Song
        {
            get => song == -2 ? song = Mathf.Clamp(PlayerPrefs.GetInt(Key, 0), -1, Songs.Length - 1) : song;
            private set { song = value; PlayerPrefs.SetInt(Key, value); }
        }

        AudioSource source;
        int loaded = -2;
        bool held;

        internal static Jukebox Create(Transform p, Vector3 pos)
        {
            var g = Root(p, "Caz", pos);
            var j = g.gameObject.AddComponent<Jukebox>();
            j.source = g.gameObject.AddComponent<AudioSource>();
            j.source.playOnAwake = false;
            j.source.spatialBlend = .82f;
            j.source.rolloffMode = AudioRolloffMode.Linear;
            j.source.minDistance = 2.2f;
            j.source.maxDistance = 17;
            j.source.dopplerLevel = 0;
            return j;
        }

        internal static void Pick(int i)
        {
            Song = i;
            at = 0;
        }

        void Load()
        {
            loaded = Song;
            source.Stop();
            source.clip = null;
            if (loaded < 0) return;
            source.clip = Resources.Load<AudioClip>("Sounds/Caz/caz" + loaded);
            if (!source.clip) return;
            source.time = Mathf.Clamp(at, 0, Mathf.Max(0, source.clip.length - 1));
            source.Play();
        }

        void Update()
        {
            source.volume = .30f * Bootstrap.Current.settings.sfxVolume;
            var eye = HouseMode.View;
            // Salondan uzakta dosya boşuna akmaz.
            bool near = eye && (eye.transform.position - transform.position).sqrMagnitude < 24 * 24;
            bool quiet = !near || HouseMode.Active && HouseHud.Frozen && !CareerMode.AtTable;
            if (quiet != held)
            {
                held = quiet;
                if (held) source.Pause(); else source.UnPause();
            }
            if (held) return;
            if (loaded != Song) { Load(); return; }
            if (loaded < 0 || !source.clip) return;
            if (source.isPlaying) at = source.time;
            else if (at > source.clip.length - 1.5f) { Pick((Song + 1) % Songs.Length); Load(); } // parça bitti, sıradaki
            else source.Play();
        }

        // Masadan kalkınca salon yeniden açılır: parça kaldığı yerden sürer.
        void OnEnable() => loaded = -2;
    }
}
