using System;
using System.Collections;
using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Okey.Game
{
    // Büyük final: üç mekân da oyuncunun olunca gece şehrin üstünden süzülünür, deniz sarayının üstünde fişekler patlar, puan kartı gelir.
    internal sealed class GrandFinale : MonoBehaviour
    {
        const float Night = 22.5f * 60;
        static Vector3 P(float x, float y, float z) => new(x, y, z);

        internal static GrandFinale Current { get; private set; }
        /// <summary>0–2 mekânlar, 3 kutlama, 4 puan kartı.</summary>
        internal int Chapter { get; private set; } = -1;
        internal Fireworks Sky { get; private set; }
        internal bool Scripted;

        CareerRunner runner;
        RectTransform canvas, card;
        Image black;
        Text big, small, note, skipHint;
        CanvasGroup words, shadow;
        AudioSource music;
        bool skip, leave;
        Color beam;
        CareerState S => CareerMode.State;

        internal static void Begin(CareerRunner runner)
        {
            if (Current || !CareerMode.State.FinaleReady) return;
            var root = BigScreen.Canvas("Büyük final", 246);
            var f = root.gameObject.AddComponent<GrandFinale>();
            Current = f;
            f.runner = runner;
            f.canvas = root;
            // Fenerin ışığı kameranın önünden geçerken sahneyi boğmasın.
            f.beam = Fener.Beam.color;
            Fener.Beam.color = new Color(f.beam.r, f.beam.g, f.beam.b, f.beam.a * .38f);
            f.Build();
            f.StartCoroutine(f.Play());
        }

        void Build()
        {
            black = ScreenKit.Plate(canvas, 0, 0, 4000, 3000, new Color(0, 0, 0, 0), 0);
            // Sinema perdesi: altta ve üstte siyah kuşak.
            foreach (int s in new[] { -1, 1 })
            {
                var bar = ScreenKit.Plate(canvas, 0, 0, 4000, 220, Color.black, 0).rectTransform;
                bar.anchorMin = bar.anchorMax = new Vector2(.5f, s < 0 ? 0 : 1);
                bar.anchoredPosition = new Vector2(0, s * 20);
            }
            // Yazının ardı alttan yukarı doğru kararır: ışıklı sarayın önünde de okunsun.
            var dusk = ScreenKit.Node(canvas, 0, 0, 4000, 430, "Yazı gölgesi");
            dusk.anchorMin = dusk.anchorMax = new Vector2(.5f, 0);
            dusk.pivot = new Vector2(.5f, 0);
            dusk.anchoredPosition = new Vector2(0, 100);
            var veil = dusk.gameObject.AddComponent<RawImage>();
            veil.texture = Dusk();
            veil.raycastTarget = false;
            shadow = dusk.gameObject.AddComponent<CanvasGroup>();
            shadow.alpha = 0;
            dusk.SetSiblingIndex(0);
            var w = ScreenKit.Node(canvas, 0, 0, 1500, 260, "Yazılar");
            w.anchorMin = w.anchorMax = new Vector2(.5f, 0);
            w.anchoredPosition = new Vector2(0, 250);
            words = w.gameObject.AddComponent<CanvasGroup>();
            words.alpha = 0;
            big = ScreenKit.Shade(ScreenKit.Txt(w, "", 0, 40, 1480, 92, 66, ScreenKit.Hex("FFE2A8"), heavy: true), -3, .8f);
            small = ScreenKit.Shade(ScreenKit.Txt(w, "", 0, -28, 1480, 46, 31, Color.white), -2, .8f);
            note = ScreenKit.Shade(ScreenKit.Txt(w, "", 0, -72, 1480, 40, 25, ScreenKit.Hex("D8C8B0")), -2, .8f);
            skipHint = ScreenKit.Txt(canvas, "Esc ile geç", 0, 0, 240, 32, 20, new Color(1, 1, 1, .45f), TextAnchor.MiddleRight);
            skipHint.rectTransform.anchorMin = skipHint.rectTransform.anchorMax = new Vector2(1, 0);
            skipHint.rectTransform.anchoredPosition = new Vector2(-150, 44);
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.playOnAwake = false;
            music.spatialBlend = 0;
            music.volume = 0;
            PalaceTunes.Compose(PalaceTunes.Anthem);
        }

        void Update()
        {
            if (!music.isPlaying && PalaceTunes.Clip(PalaceTunes.Anthem) is { } tune) { music.clip = tune; music.Play(); }
            float want = leave ? 0 : .62f * Mathf.Clamp01(Bootstrap.Current.settings.musicVolume);
            music.volume = Mathf.MoveTowards(music.volume, want, Time.unscaledDeltaTime * (leave ? .7f : .35f));
            Cursor.visible = card;
            shadow.alpha = Chapter == 4 ? 0 : words.alpha;
        }

        static Texture2D dusky;
        static Texture2D Dusk()
        {
            if (dusky) return dusky;
            dusky = new Texture2D(1, 64, TextureFormat.RGBA32, false) { name = "Yazı gölgesi", wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < 64; i++) dusky.SetPixel(0, i, new Color(.01f, .01f, .03f, .80f * Mathf.Pow(1 - i / 63f, 1.15f)));
            dusky.Apply(false, true);
            return dusky;
        }

        void Skip() { if (Chapter is >= 0 and < 4) skip = true; }

        // ---------- Akış ----------

        IEnumerator Play()
        {
            runner.Hold(true);
            var back = runner.Places.Current;
            HouseHud.SetPrompt("");
            HouseInteraction.Instance?.Stand();
            HouseHud.OpenModal(Skip, true);
            runner.Ui.FinaleHud(false);
            yield return Dark(1, 1.0f);
            HouseMode.Walker.enabled = false;
            Chapter = 0;
            var frame = (RectTransform)words.transform;
            var low = frame.anchoredPosition;
            frame.anchoredPosition = new Vector2(0, 540);
            Words("Bin lirayla başlamıştın", "Kırık bir ev, dört haftalık borç ve boş bir cep.", "");
            yield return Fade(1, .8f);
            yield return Hold(2.4f);
            yield return Fade(0, .5f);
            frame.anchoredPosition = low;

            // Üç mekân, üç kısa uçuş.
            yield return Visit(0, CareerPlace.Home, VenueKind.Kiraathane, "Önce sokağında bir kıraathane",
                7.5f, new[] { P(-10.5f, 5.4f, 7.6f), P(-6.5f, 3.6f, 8.2f), P(-2.4f, 3.0f, 8.0f), P(-.2f, 2.3f, 4.9f) }, new[] { P(0, 2.0f, 0), P(0, 2.2f, 0), P(-.4f, 2.3f, 0) });
            yield return Visit(1, CareerPlace.Meydan, VenueKind.Kahvehane, "Sonra çınarın altında bir kahvehane",
                7.5f, new[] { P(13, 6.4f, 15), P(8.0f, 4.6f, 14.5f), P(2.6f, 3.0f, 13.6f), P(-2.0f, 2.2f, 11.6f) }, new[] { P(0, 2.4f, 0), P(0, 2.6f, 0), P(-.3f, 2.8f, 0) });
            if (!skip) yield return Palace();
            yield return Party();
            yield return Score();
            while (!leave) yield return null;

            // Kapanış: herkes yerine döner, oyun serbestçe sürer.
            yield return Dark(1, 1.0f);
            if (Sky) Destroy(Sky.gameObject);
            if (card) Destroy(card.gameObject);
            Enter(back, S.Data.minute);
            HouseMode.Walker.enabled = true;
            for (int i = 0; i < 4; i++) yield return null;
            HouseHud.CloseModal();
            runner.Ui.FinaleHud(true);
            runner.MoneyChanged();
            yield return Dark(0, .9f);
            Current = null;
            runner.Hold(false);
            runner.Ui.Toast("Borç yok, patron sensin. Üç mekânın da seni bekliyor.");
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            Fener.Beam.color = beam;
            if (Current == this) Current = null;
        }

        void Enter(CareerPlace place, float minute)
        {
            if (runner.Places.Current != place || minute != Night) runner.Places.Enter(place);
            runner.Sky.Snap(minute);
        }

        IEnumerator Visit(int chapter, CareerPlace place, VenueKind kind, string line, float seconds, Vector3[] path, Vector3[] looks)
        {
            if (skip) yield break;
            Chapter = chapter;
            Enter(place, Night);
            var at = runner.Venues.Stand(kind);
            var v = S.VenueOf(kind);
            Vector3 L(Vector3 p) => at.TransformPoint(p);
            Pose(L(path[0]), L(looks[0]));
            for (int i = 0; i < 5; i++) yield return null;
            Words(v.Name, line, Story(v));
            StartCoroutine(Fade(1, 1.0f));
            StartCoroutine(Dark(0, .9f));
            yield return Fly(System.Array.ConvertAll(path, L), System.Array.ConvertAll(looks, L), seconds);
            StartCoroutine(Fade(0, .5f));
            yield return Dark(1, .6f);
        }

        string Story(Venue v) => $"{v.D.boughtDay + 1}. günde aldın   ·   bugüne kadar {ScreenKit.Cash(Math.Max(0, v.D.earned))} kazandırdı";

        IEnumerator Palace()
        {
            Chapter = 2;
            Enter(CareerPlace.Fener, Night);
            Ready();
            var v = S.VenueOf(VenueKind.Kumarhane);
            var root = Fener.Root;
            Vector3 L(float x, float y, float z) => root.TransformPoint(P(x, y, z));
            var path = new[] { L(-52, 21, 74), L(-26, 17, 60), L(-6, 10, 42), L(9, 5.2f, 27), L(13, 7, 21), L(6, 15, 30) };
            var looks = new[] { L(-35, 12, 57), L(-10, 8, 20), L(0, 6, 0), L(0, 6, 0), L(0, 9, -6), L(0, 11, -10) };
            Pose(path[0], looks[0]);
            for (int i = 0; i < 6; i++) yield return null;
            Words(v.Name, "Ve denizin üstünde kendi sarayın", Story(v));
            StartCoroutine(Later(4.5f, () => Sky.Rate = .7f));
            StartCoroutine(Fade(1, 1.0f));
            StartCoroutine(Dark(0, .9f));
            yield return Fly(path, looks, 13);
            yield return Fade(0, .5f);
        }

        void Ready()
        {
            if (!Sky) Sky = Fireworks.Begin(Fener.Root, P(-34, 0, -52), P(-12, 0, -58), P(12, 0, -58), P(34, 0, -52), P(-52, 0, -26), P(52, 0, -26));
        }

        IEnumerator Party()
        {
            bool cut = skip;
            skip = false;
            if (cut) { yield return Dark(1, .3f); Enter(CareerPlace.Fener, Night); }
            Ready();
            Chapter = 3;
            S.TakeFinale();
            CareerMode.Save();
            Vector3 L(float x, float y, float z) => Fener.Root.TransformPoint(P(x, y, z));
            var path = new[] { cut ? L(4, 13, 40) : L(6, 15, 30), L(3, 14, 48), L(0, 9.5f, 66), L(0, 8.2f, 76) };
            var looks = new[] { L(0, 11, -10), L(0, 13, -10), L(0, 15.5f, -12) };
            if (cut) { Pose(path[0], looks[0]); for (int i = 0; i < 5; i++) yield return null; StartCoroutine(Dark(0, .7f)); }
            Sky.Rate = 2.1f;
            for (int i = 0; i < 4; i++) StartCoroutine(Later(.3f + i * .22f, () => Sky.Launch()));
            Words("Üçü de senin", "Kıraathane, kahvehane ve kumarhane: şehrin geceleri artık sende.", "Ününe 100 puan eklendi");
            StartCoroutine(Fade(1, 1.2f));
            yield return Fly(path, looks, 9.5f);
            yield return Fade(0, .6f);
            skip = false;
        }

        IEnumerator Later(float seconds, Action act)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime) yield return null;
            if (Sky) act();
        }

        // ---------- Kamera, yazı, karartma ----------

        static void Pose(Vector3 at, Vector3 to) => HouseMode.Eye.transform.SetPositionAndRotation(at, Quaternion.LookRotation(to - at));

        IEnumerator Fly(Vector3[] path, Vector3[] looks, float seconds)
        {
            for (float t = 0; t < seconds && !skip; t += Mathf.Min(Time.deltaTime, .05f))
            {
                float u = t / seconds;
                u = Mathf.Lerp(u, ScreenKit.InOut(u), .75f);
                Pose(Along(path, u), Along(looks, u));
                yield return null;
            }
        }

        // Noktaların hepsinden geçen yumuşak eğri.
        static Vector3 Along(IReadOnlyList<Vector3> p, float u)
        {
            float x = Mathf.Clamp01(u) * (p.Count - 1);
            int i = Mathf.Min((int)x, p.Count - 2);
            float t = x - i;
            Vector3 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(p.Count - 1, i + 2)];
            return .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
        }

        void Words(string a, string b, string c) { big.text = a; small.text = b; note.text = c; }

        IEnumerator Fade(float to, float seconds)
        {
            float from = words.alpha;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / seconds) { words.alpha = Mathf.Lerp(from, to, ScreenKit.InOut(t)); yield return null; }
            words.alpha = to;
        }

        IEnumerator Dark(float to, float seconds)
        {
            float from = black.color.a;
            for (float t = 0; t < 1; t += Mathf.Min(Time.unscaledDeltaTime, .05f) / seconds) { black.color = new Color(0, 0, 0, Mathf.Lerp(from, to, ScreenKit.InOut(t))); yield return null; }
            black.color = new Color(0, 0, 0, to);
        }

        IEnumerator Hold(float seconds) { for (float t = 0; t < seconds && !skip; t += Time.unscaledDeltaTime) yield return null; }

        // ---------- Puan kartı ----------

        // Kart açılırken kamera öne eğilir: saray ve fişekler kartın üstünde kalır.
        IEnumerator Bow()
        {
            Vector3 L(float x, float y, float z) => Fener.Root.TransformPoint(P(x, y, z));
            var eye = HouseMode.Eye.transform;
            Vector3 at = eye.position, to = L(0, 8.2f, 72);
            Quaternion from = eye.rotation, down = Quaternion.LookRotation(L(0, -9.5f, -12) - to);
            for (float t = 0; t < 1; t += Mathf.Min(Time.unscaledDeltaTime, .05f) / 2.2f)
            {
                eye.SetPositionAndRotation(Vector3.Lerp(at, to, ScreenKit.InOut(t)), Quaternion.Slerp(from, down, ScreenKit.InOut(t)));
                yield return null;
            }
        }

        IEnumerator Score()
        {
            StartCoroutine(Bow());
            Chapter = 4;
            skipHint.enabled = false;
            Sky.Rate = 1.1f;
            var face = ScreenKit.Plate(canvas, 0, -175, 1320, 580, ScreenKit.Hex("0E0B14FA"), 30, .10f);
            face.raycastTarget = true;
            card = face.rectTransform;
            ScreenKit.Rim(card, ScreenKit.Hex("E8BE6A"), 30, 2.5f);
            var see = card.gameObject.AddComponent<CanvasGroup>();
            see.alpha = 0;
            Color gold = ScreenKit.Hex("FFD98A"), soft = ScreenKit.Hex("C9BBA6");

            // Solda üç mekân.
            ScreenKit.Txt(card, "Şehrin yeni patronu", -330, 240, 580, 50, 36, gold, TextAnchor.MiddleLeft, true);
            float y = 154;
            foreach (VenueKind kind in Enum.GetValues(typeof(VenueKind)))
            {
                var v = S.VenueOf(kind);
                var row = ScreenKit.Plate(card, -330, y, 580, 84, new Color(1, 1, 1, .07f), 18).transform;
                ScreenKit.Plate(row, -282, 0, 5, 54, new[] { ScreenKit.Hex("E08A4A"), ScreenKit.Hex("6FC08A"), ScreenKit.Hex("7FA8FF") }[(int)kind], 2);
                ScreenKit.Txt(row, v.Name, -40, 17, 440, 36, 25, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, $"{v.D.boughtDay + 1}. günden beri senin", -40, -17, 440, 30, 19, soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(row, ScreenKit.Cash(v.Worth), 180, 0, 190, 40, 25, gold, TextAnchor.MiddleRight, true);
                y -= 94;
            }
            void Line(int i, string a, string b)
            {
                float at = -138 - i * 38;
                ScreenKit.Txt(card, a, -330, at, 580, 34, 22, soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(card, b, -330, at, 580, 34, 23, Color.white, TextAnchor.MiddleRight, true);
            }
            Line(0, "Cebindeki para", ScreenKit.Cash(S.Money));
            Line(1, "Evin ve eşyaların", ScreenKit.Cash(CareerGoods.Worth(S.Data.goods) + S.HomeDecorWorth));
            Line(2, "Ün", $"{S.TitleName}, {S.Fame}");

            // Sağda puan.
            ScreenKit.Plate(card, 0, 0, 2, 470, new Color(1, 1, 1, .12f), 0);
            ScreenKit.Txt(card, S.Hard ? "Puanın   (zor oynayış)" : "Puanın", 330, 226, 560, 44, 28, soft);
            var score = ScreenKit.Shade(ScreenKit.Txt(card, "0", 330, 138, 580, 130, 104, gold, heavy: true), -4, .7f);
            var best = ScreenKit.Txt(card, "", 330, 60, 560, 36, 23, ScreenKit.Hex("8FE0A8"), heavy: true);
            void Cell(float x, float y, string a, string b)
            {
                var c = ScreenKit.Plate(card, x, y, 270, 82, new Color(1, 1, 1, .07f), 18).transform;
                ScreenKit.Txt(c, b, 0, 15, 250, 40, 29, Color.white, heavy: true);
                ScreenKit.Txt(c, a, 0, -21, 250, 28, 18, soft);
            }
            Cell(190, -12, "geçen gün", (S.Data.day + 1).ToString());
            Cell(474, -12, "yenilen müdavim", $"{S.RegularsBeaten} / {CareerRegulars.Count}");
            Cell(190, -104, "oynanan maç", S.Data.games.ToString("N0", ScreenKit.Turkish));
            Cell(474, -104, "kazanma oranı", $"%{S.WinRate}");
            ScreenKit.Btn(card, 332, -214, 420, 74, "Serbest Devam Et", ScreenKit.Hex("2F7A4A"), Close, 29, 22);

            int total = S.Score, last = 0;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .6f)
            {
                see.alpha = t;
                card.anchoredPosition = new Vector2(0, Mathf.Lerp(-285, -175, ScreenKit.Out(t)));
                yield return null;
            }
            see.alpha = 1;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 2.2f)
            {
                score.text = ((int)(total * ScreenKit.Out(t))).ToString("N0", ScreenKit.Turkish);
                if ((int)(t * 26) != last) { last = (int)(t * 26); ScreenSound.Play("tik", .25f, 1 + t * .5f); }
                yield return null;
            }
            score.text = total.ToString("N0", ScreenKit.Turkish);
            best.text = S.Data.cheated ? "Hile kullanıldı, en iyi puana yazılmadı" : total >= CareerMode.Best ? "Bugüne kadarki en iyi puanın" : $"En iyi puanın {CareerMode.Best.ToString("N0", ScreenKit.Turkish)}";
            ScreenSound.Play("kazan2", .8f);
            for (int i = 0; i < 6; i++) { Sky.Launch(); yield return new WaitForSecondsRealtime(.16f); }
        }

        /// <summary>Puan kartındaki düğme: oyuna geri döner.</summary>
        internal void Close() { if (Chapter == 4) leave = true; }
    }
}
