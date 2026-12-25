using System;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Rakip patron Parlak Kâzım'ın dükkânı: sokağın boş duran öbür dükkânında ışıklı cephe, kaldırımda tavla masası ve
    // kapıda Kâzım. Kurallar CareerState.Rival'dadır; burası kaydı izler, konuşturur ve düelloya oturtur.
    internal sealed class Parlak : MonoBehaviour
    {
        internal const int Style = 7, Outfit = 4;
        const float X0 = -4.2f, X1 = 4.2f, Door = 1.15f; // cephe ve kapının ortası, dükkânın yerelinde
        const float Lead = .80f; // tabela üst katın balkonlarının önüne asılıdır
        static readonly Vector3 Board = new(-2.1f, 0, 1.62f), Post = new(2.35f, 0, 1.05f);

        static Vector3 P(float x, float y, float z) => new(x, y, z);
        static CareerState S => CareerMode.State;

        CareerRunner runner;
        Transform set, props, sale, band;
        readonly List<Renderer> bulbs = new();
        Material on, off;
        Folk kazim;
        readonly List<Folk> players = new();
        float checkAt, speakUntil;
        string shown = "";
        bool dueling;
        int beat = -1, line;

        internal static void Begin(CareerRunner runner)
        {
            var p = new GameObject("Parlak").AddComponent<Parlak>();
            p.transform.SetParent(HouseMode.Root.Find("Mahalle"), false);
            p.runner = runner;
        }

        static bool Stands => S.RivalHere || S.Rival.partner;
        static bool Hours => S.Data.minute is > 9 * 60 and < 25 * 60;

        void Update()
        {
            if (Time.unscaledTime >= checkAt)
            {
                checkAt = Time.unscaledTime + .5f;
                Refresh();
            }
            if (!set || !set.gameObject.activeInHierarchy) return;
            var eye = CareerMode.AtTable ? (Vector3?)null : HouseMode.Eye.transform.position;
            float away = eye is { } e ? (e - set.position).magnitude : 0;
            if (away > 40) return;
            Blink();
            if (HouseHud.Frozen && !CareerMode.AtTable) return;
            float dt = Time.deltaTime;
            if (kazim != null && kazim.Frame.gameObject.activeSelf)
            {
                bool near = eye is { } p && (p - kazim.Frame.position).sqrMagnitude < 30;
                kazim.Look = near ? eye : set.TransformPoint(P(-1, 1.4f, 9));
                kazim.Talking = Time.time < speakUntil;
                kazim.Mood = S.Rival.ready ? -.7f : S.Rival.partner ? .6f : .35f;
                kazim.Tick(dt, 0);
            }
            foreach (var f in players) if (band.gameObject.activeSelf) f.Tick(dt, 0);
        }

        // Tabelanın çevresinde koşan ampuller.
        void Blink()
        {
            int now = (int)(Time.time * 5) % 3;
            if (now == beat) return;
            beat = now;
            bool open = Hours;
            for (int i = 0; i < bulbs.Count; i++) bulbs[i].sharedMaterial = open && i % 3 != now ? on : off;
        }

        void Refresh()
        {
            if (Stands && !set) Raise();
            if (!set) return;
            bool open = Hours, waits = S.Rival.stake > 0;
            string now = $"{Stands}|{open}|{waits}|{S.Rival.partner}|{S.Rival.saleDay >= S.Data.day}|{S.RivalPending}";
            if (now == shown) return;
            shown = now;
            set.gameObject.SetActive(Stands);
            sale.gameObject.SetActive(S.RivalHere && S.Rival.saleDay >= S.Data.day);
            band.gameObject.SetActive(open && S.RivalPending == RivalMove.Music);
            if (kazim == null) return;
            kazim.Frame.gameObject.SetActive(open && !dueling); // düelloda masadaki Kâzım oynar, sokaktaki gizlenir
            // Meydan okuduysa masada, yoksa kapısında bekler.
            kazim.Sitting = waits;
            kazim.Hands = waits ? FolkHands.Table : FolkHands.Fold;
            kazim.Frame.localPosition = waits ? Board + P(.78f, 0, 0) : Post;
            kazim.Frame.localRotation = Quaternion.Euler(0, waits ? -90 : 20, 0);
        }

        // ---------- Dükkân ----------

        void Raise()
        {
            StreetKit.Materials();
            set = Group(transform, "Parlak Kıraathanesi", new(-6.1f, .12f, StreetBuilder.Lots[S.Rival.lot].z), -90);
            var g = Root(set, "Cephe");
            Front(g);
            Pavement(g);
            on = Paint(0xfff0b8, true);
            off = Paint(0x6a4a20);
            Bulbs();
            Sale();
            Band();
            StreetBuilder.SetLayer(set, StreetBuilder.Outside);
            Weld(g, 0);
            Lamp(set, P(-1.6f, 2.15f, 1.5f), 2.6f, new Color(1, .80f, .50f), 6.5f);
            Lamp(set, P(2.4f, 2.4f, 1.6f), 1.9f, new Color(1, .52f, .46f), 5.5f);
            Seat();
            Person();
        }

        static readonly int Red = 0xb3141f, Cream = 0xf3e8cf;

        void Front(Transform g)
        {
            var red = Finish(Red, .72f, .1f);
            var chrome = Finish(0xc4ccd4, .85f, .6f);
            void B(float a, float b, float lo, float hi, float z0, float z1, Material m) => StreetKit.Piece(g, P(a, lo, z0), P(b, hi, z1), m, 2, false, "Cephe");
            // Damalı karo etek, krom çerçeveli camlar, arkada aydınlık salon.
            const float Z = .44f;
            float d0 = Door - .62f, d1 = Door + .62f;
            foreach (var (a, b) in new[] { (X0, d0), (d1, X1) })
            {
                B(a, b, 0, .62f, .09f, Z, red);
                int n = Mathf.RoundToInt((b - a) / .20f);
                float w = (b - a) / n;
                for (int i = 0; i < n; i++) for (int k = 0; k < 2; k++)
                    Box(g, P(a + w * (i + .5f), .16f + k * .20f, Z + .006f), P(w - .012f, .188f, .012f), (i + k) % 2 == 0 ? Cream : 0x1c1a1c);
                B(a, b, .60f, .66f, .09f, Z + .05f, chrome);
                B(a, b, 2.40f, 2.48f, .09f, Z + .02f, chrome);
                Inside(g, a, b);
                for (float x = a; x <= b + .01f; x += (b - a) / (b - a > 3 ? 3 : 2)) B(x - .03f, x + .03f, .62f, 2.44f, Z - .05f, Z + .01f, chrome);
                if (Bootstrap.Current.glass) Block(g, P((a + b) / 2, 1.53f, Z - .03f), P(b - a, 1.80f, .008f), Bootstrap.Current.glass, 0);
            }
            // Kapı: kırmızı kanat, yuvarlak cam, pirinç kol.
            B(d0, d1, 0, 2.44f, .09f, .13f, Finish(0x2a1a14, .3f));
            Soft(g, P(Door, 1.12f, .20f), P(.98f, 2.16f, .06f), .02f, red, "Kapı");
            Disc(g, P(Door, 1.52f, .234f), .62f, .012f, 0xc4ccd4).localEulerAngles = P(90, 0, 0);
            Disc(g, P(Door, 1.52f, .240f), .54f, .012f, 0xffd998, true).localEulerAngles = P(90, 0, 0);
            Put(g, "Kol", Tube(new[] { P(Door - .38f, .86f, .28f), P(Door - .38f, 1.28f, .28f) }, .014f, 8), Gold);
            StreetKit.Sign(g, "AÇIK", P(Door, .74f, .236f), .11f, new Color(1, .90f, .62f), 180);
            Soft(g, P(Door, .015f, .92f), P(1.25f, .03f, 1.3f), .01f, Velvet, "Paspas");
            // Tabela.
            Soft(g, P(0, 2.98f, .34f + Lead), P(X1 - X0 + .3f, .94f, .36f), .05f, red, "Tabela");
            for (float x = X0 + .4f; x < X1; x += 1.48f) Put(g, "Tabela kolu", Tube(new[] { P(x, 3.30f, .09f), P(x, 3.30f, Lead + .2f) }, .022f, 6), chrome);
            Soft(g, P(0, 2.98f, .525f + Lead), P(X1 - X0 + .02f, .70f, .03f), .02f, Finish(0x4a0a10, .5f));
            StreetKit.Sign(g, "PARLAK KIRAATHANESİ", P(0, 3.03f, .548f + Lead), .40f, new Color(1, .86f, .44f), 180);
            StreetKit.Sign(g, "çayın hası  ·  sohbetin âlâsı", P(0, 2.74f, .548f + Lead), .12f, new Color(1, .95f, .84f), 180);
            // Çizgili tente.
            int m = 20;
            float wide = (X1 - X0) / m;
            var cream = Finish(Cream, .08f);
            for (int i = 0; i < m; i++)
            {
                float a = X0 + i * wide;
                StreetKit.Slant(g, a, a + wide, Z + .04f, 2.50f, 1.30f, 2.16f, .02f, i % 2 == 0 ? red : cream);
                StreetKit.Piece(g, P(a, 2.02f, 1.285f), P(a + wide, 2.18f, 1.30f), i % 2 == 0 ? red : cream, 2, false, "Etek");
            }
            foreach (float x in new[] { X0 + .05f, X1 - .05f }) Put(g, "Tente kolu", Tube(new[] { P(x, 1.86f, Z), P(x, 2.18f, 1.26f) }, .014f, 5), chrome);
            StreetKit.Blocker(g, P(0, 1.4f, Z / 2), P(X1 - X0 + .2f, 2.8f, Z + .06f));
        }

        // Camın ardındaki salon: duvarda sıcak ışık, masalar, oturanların gölgesi.
        static void Inside(Transform g, float a, float b)
        {
            Box(g, P((a + b) / 2, 1.53f, .098f), P(b - a - .02f, 1.76f, .006f), 0xf2b964, true);
            int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / 1.7f));
            for (int i = 0; i < n; i++)
            {
                float x = Mathf.Lerp(a, b, (i + .5f) / n);
                Box(g, P(x, 1.12f, .16f), P(.62f, .035f, .06f), 0x4a2412);
                Box(g, P(x, .88f, .16f), P(.05f, .46f, .05f), 0x4a2412);
                foreach (int s in new[] { -1, 1 })
                {
                    Ball(g, P(x + s * .46f, 1.56f, .14f), P(.17f, .21f, .05f), 0x6a3a1c);
                    Soft(g, P(x + s * .47f, 1.20f, .14f), P(.34f, .50f, .05f), .02f, Finish(s < 0 ? 0x5a2e18 : 0x4c2a1c, .1f));
                }
                foreach (int s in new[] { -1, 1 }) Ball(g, P(x + s * .12f, 1.17f, .19f), P(.035f, .06f, .035f), 0xa8330f);
                Ball(g, P(x, 2.18f, .20f), Vector3.one * .15f, 0xfff0c4, true);
                Box(g, P(x, 2.34f, .20f), P(.008f, .20f, .008f), 0x2a1a10);
            }
        }

        // Kaldırım: saksılar, ışıklı çay bardağı.
        static void Pavement(Transform g)
        {
            foreach (float x in new[] { Door - .98f, Door + .98f })
            {
                Put(g, "Saksı", Turned(new Vector2(0, 340), new Vector2(170, 360), new Vector2(190, 350), new Vector2(190, 310), new Vector2(135, 0)), Finish(0x1c1a1c, .5f), P(x, 0, .78f));
                Put(g, "Gövde", Tube(new[] { P(x, .3f, .78f), P(x, .70f, .78f) }, .022f, 6), Finish(0x5a3a20, .2f));
                foreach (var (y, d) in new[] { (.80f, .46f), (1.18f, .32f) })
                {
                    Ball(g, P(x, y, .78f), Vector3.one * d, 0x2f6a34);
                    for (int i = 0; i < 9; i++) { float a = i * 2.4f; Ball(g, P(x + Mathf.Cos(a) * d * .36f, y + (i % 3 - 1) * d * .26f, .78f + Mathf.Sin(a) * d * .36f), Vector3.one * d * .42f, i % 2 == 0 ? 0x397a3c : 0x2a5e30); }
                }
                StreetKit.Blocker(g, P(x, .5f, .78f), P(.4f, 1, .4f));
            }
            // Tabelanın ucunda ince belli neon bardak.
            var glow = new[] { P(-.10f, .30f, 0), P(-.075f, .16f, 0), P(-.055f, .04f, 0), P(-.085f, -.10f, 0), P(-.06f, -.22f, 0), P(.06f, -.22f, 0), P(.085f, -.10f, 0), P(.055f, .04f, 0), P(.075f, .16f, 0), P(.10f, .30f, 0) };
            var at = P(X0 - .34f, 2.98f, .60f + Lead);
            var path = Array.ConvertAll(glow, q => at + q * 1.25f);
            Put(g, "Neon bardak", Tube(Smooth(4, path), .016f, 6), Paint(0x5ff0ff, true));
            Put(g, "Neon çay", Tube(new[] { at + P(-.075f, .10f, 0), at + P(.075f, .10f, 0) }, .014f, 6), Paint(0xff5a3a, true));
            Put(g, "Neon tabak", Tube(new[] { at + P(-.19f, -.33f, 0), at + P(.19f, -.33f, 0) }, .016f, 6), Paint(0x5ff0ff, true));
            Soft(g, at + P(0, 0, -.09f), P(.56f, .94f, .06f), .02f, Finish(0x1c1a1c, .4f));
            Box(g, at + P(0, 0, -.22f), P(.06f, .06f, .24f), 0x1c1a1c);
            Box(g, at + P(0, .30f, -.74f), P(.05f, .05f, 1.2f), 0x1c1a1c);
        }

        void Bulbs()
        {
            var b = Root(set, "Ampuller");
            float x0 = X0 - .06f, x1 = X1 + .06f, y0 = 2.58f, y1 = 3.38f, step = .235f;
            void Bulb(float x, float y) => bulbs.Add(Ball(b, P(x, y, .54f + Lead), Vector3.one * .062f, 0xfff0b8, true).GetComponent<Renderer>());
            for (float x = x0; x <= x1 + .01f; x += step) Bulb(x, y1);
            for (float y = y1 - .2f; y > y0 + .1f; y -= .2f) Bulb(x1, y);
            for (float x = x1; x >= x0 - .01f; x -= step) Bulb(x, y0);
            for (float y = y0 + .2f; y < y1 - .1f; y += .2f) Bulb(x0, y);
        }

        // İndirim günlerinin afişi ve ayaklı tahtası.
        void Sale()
        {
            sale = Root(set, "İndirim");
            Soft(sale, P(-2.0f, 1.62f, .475f), P(2.0f, .62f, .012f), .004f, Finish(0xffd23a, .2f)).localEulerAngles = P(0, 0, 3);
            StreetKit.Sign(sale, "ÇAYLAR YARI FİYAT", P(-2.0f, 1.70f, .486f), .20f, new Color(.70f, .06f, .08f), 180).transform.localEulerAngles = P(0, 180, -3);
            StreetKit.Sign(sale, "üç gün, yalnız Parlak'ta", P(-2.0f, 1.45f, .486f), .11f, new Color(.12f, .10f, .10f), 180).transform.localEulerAngles = P(0, 180, -3);
            var a = Group(sale, "Ayaklı tahta", P(3.45f, 0, 1.55f), 12);
            foreach (int s in new[] { -1, 1 })
            {
                var leaf = Group(a, "Kanat", P(0, 0, s * .17f));
                leaf.localRotation = Quaternion.Euler(-s * 12, 0, 0);
                Soft(leaf, P(0, .50f, 0), P(.62f, .98f, .03f), .01f, Finish(0x4a2c18, .4f));
                Block(leaf, P(0, .54f, s * .017f), P(.54f, .78f, .004f), Finish(0x1a2a24, .1f), 0x1a2a24);
            }
            StreetKit.Sign(a, "ÇAY\n½", P(0, .56f, .29f), .22f, new Color(1, .95f, .82f), 180).transform.localEulerAngles = P(12, 180, 0);
            StreetKit.Blocker(a, P(0, .5f, 0), P(.6f, 1, .5f));
        }

        // Canlı fasıl gecesi: kapının solunda iki çalgıcı.
        void Band()
        {
            band = Root(set, "Fasıl");
            foreach (var (x, style, outfit, hands, seed) in new[] { (-3.95f, 1, 0, FolkHands.Sax, 21), (3.4f, 6, 3, FolkHands.Drum, 34) })
            {
                var f = Folk.Create(band, style, Cosmetics.Set(0, Cosmetics.Slot.Outfit, outfit), seed);
                if (f == null) continue;
                f.Frame.localPosition = P(x, 0, .95f);
                f.Frame.localRotation = Quaternion.Euler(0, x < 0 ? 12 : -12, 0);
                f.Hands = hands;
                f.Mood = .8f;
                players.Add(f);
                if (hands == FolkHands.Sax && f.Bone("RightHand") is { } hand)
                    Put(band, "Klarnet", Tube(new[] { P(x + .02f, 1.40f, 1.13f), P(x + .10f, 1.05f, 1.36f), P(x + .13f, .90f, 1.46f) }, .017f, 8), Finish(0x141416, .7f)).name = "Klarnet";
                else if (hands == FolkHands.Drum)
                {
                    Put(band, "Darbuka", Turned(new Vector2(0, 420), new Vector2(150, 420), new Vector2(150, 390), new Vector2(75, 220), new Vector2(110, 0)), Finish(0xc8a050, .7f, .4f), P(x - .06f, .60f, 1.26f));
                    Disc(band, P(x - .06f, 1.022f, 1.26f), .28f, .006f, 0xf0ead8);
                }
            }
        }

        // ---------- Tavla masası ----------

        void Seat()
        {
            var t = Group(set, "Düello masası", Board, 90); // kaldırım boyunca durur: oyuncunun arkası duvar değil, açık kaldırımdır
            var wood = Finish(0x5a2e18, .5f);
            Disc(t, P(0, .745f, 0), .98f, .04f, 0x5a2e18).GetComponent<Renderer>().sharedMaterial = wood;
            Put(t, "Ayak", Turned(new Vector2(0, 730), new Vector2(60, 730), new Vector2(34, 600), new Vector2(34, 160), new Vector2(80, 80), new Vector2(230, 30), new Vector2(240, 0)), Finish(0x1c1a1c, .5f, .3f));
            foreach (var (z, yaw) in new[] { (-.80f, 0f), (.80f, 180f) }) Thonet(t, P(0, 0, z), yaw);
            Weld(t, 0);
            Kiraathane.Props(t, RoomRules.GameNames[RoomRules.Tavla], .92f, 2, .768f, new System.Random(4));
            StreetBuilder.SetLayer(t, StreetBuilder.Outside);
            var hit = t.gameObject.AddComponent<BoxCollider>();
            hit.size = P(1.0f, .9f, 1.7f);
            hit.center = P(0, .45f, 0);
            var root = HouseMode.Root;
            runner.Add(new CareerTable
            {
                Bout = Bout.Duel, Spot = t, At = root.InverseTransformPoint(t.position), Yaw = (Quaternion.Inverse(root.rotation) * t.rotation).eulerAngles.y,
                Prompt = () => !S.RivalHere ? "Kâzım'ın tavla masası" : S.Rival.stake > 0 ? $"Kâzım'la tavlaya otur, ortada {Interface.Cash(S.Rival.stake)}" : "Kâzım'a tavlada meydan oku",
                Clear = seated =>
                {
                    t.gameObject.SetActive(!seated);
                    dueling = seated;
                    shown = "";
                    if (seated) kazim?.Frame.gameObject.SetActive(false);
                }
            });
        }

        // ---------- Kâzım ----------

        void Person()
        {
            kazim = Folk.Create(set, Style, Cosmetics.Set(Cosmetics.Set(Cosmetics.Set(0, Cosmetics.Slot.Outfit, Outfit), Cosmetics.Slot.Necklace, 1), Cosmetics.Slot.Watch, 1), 13);
            if (kazim == null) return;
            StreetBuilder.SetLayer(kazim.Frame, StreetBuilder.Outside);
            var hit = kazim.Frame.gameObject.AddComponent<CapsuleCollider>();
            hit.center = P(0, .9f, 0);
            hit.height = 1.8f;
            hit.radius = .30f;
            var act = kazim.Frame.gameObject.AddComponent<HouseInteractable>();
            act.DynamicPrompt = () => S.Rival.ready && S.RivalHere ? $"{CareerState.RivalName} ile konuş: pes etti" : S.RivalPending != RivalMove.None ? $"{CareerState.RivalName} ile konuş: cevap bekliyor" : $"{CareerState.RivalName} ile konuş";
            act.Use = Speak;
        }

        static readonly string[] Taunts =
        {
            "Senin çayın iyi diyorlar. Benimki parlak diyorlar. Sence hangisi kulağa hoş geliyor?",
            "Şu tabelada kaç ampul var biliyor musun? Ben de bilmiyorum, saymayı bıraktım.",
            "Rekabet güzel şey komşu. Yorulursan söyle, sana bir masa ayırırım.",
            "Cemal Dayı bana selam vermiyor. Çayımdan içse verir ama içmiyor.",
        };

        void Speak()
        {
            if (runner.Busy) return;
            speakUntil = Time.time + 6;
            var r = S.Rival;
            var bye = new TalkOption("Kolay gelsin", null, "5A4430");
            void Say(string text, params TalkOption[] options) =>
                runner.Ui.Talk(CareerState.RivalName, S.Rival.partner ? "Ortağın" : "Parlak Kıraathanesi'nin sahibi", new[] { text }, () => kazim.Frame.position + Vector3.up * 1.6f, options);
            if (r.partner) { Say($"Ortağım gelmiş! Bu sabahki {Interface.Cash(CareerState.RivalIncome)} hesabında olmalı. İki dükkân, tek mahalle.", bye); return; }
            if (r.ready)
            {
                Say("Tamam, pes. Mahalle senin çayını seçti. Ya devir parasını al, ben gideyim ya da el sıkışalım, ortak olalım.",
                    new TalkOption("Devret ve git", () => Settle(false), "7A2A1E", "+" + Interface.Cash(CareerState.RivalPayoff)),
                    new TalkOption("Ortak olalım", () => Settle(true), null, $"her sabah {Interface.Cash(CareerState.RivalIncome)}"), new TalkOption("Düşüneyim", null, "5A4430"));
                return;
            }
            if (S.RivalPending != RivalMove.None) { Say(Ask(S), Answers(runner)); return; }
            Say(Taunts[line++ % Taunts.Length], new TalkOption(r.stake > 0 ? "Tavlaya oturalım" : "Tavlada meydan oku", () => runner.Ui.BoutPanel(Bout.Duel)), bye);
        }

        void Settle(bool partner)
        {
            if (!S.SettleRival(partner)) return;
            runner.MoneyChanged();
            shown = "";
            ScreenSound.Play("kazan1", .7f);
            runner.Ui.Toast(partner ? $"El sıkıştınız. Kâzım her sabah {Interface.Cash(CareerState.RivalIncome)} yollayacak." : $"Kâzım dükkânı kapattı, {Interface.Cash(CareerState.RivalPayoff)} hesabında. Mahalle senin.");
        }

        /// <summary>Bekleyen hamlenin sözü; telefonda da bu yazar.</summary>
        internal static string Ask(CareerState s) => s.RivalPending switch
        {
            RivalMove.Discount => "Üç gün çaylar yarı fiyatına. Afişleri ben astım, müşteriyi sen say.",
            RivalMove.Poach => $"{s.Rival.who} bizde daha mutlu olurmuş, öyle duydum. Yevmiyeyi de konuştuk sayılır.",
            RivalMove.FakeReviews => "Telefonda senin dükkâna kötü yazmışlar. Vah vah. Kim yazar böyle şeyi?",
            RivalMove.Music => "Bu akşam bizde canlı fasıl var. Sen radyonun sesini biraz aç istersen.",
            RivalMove.Challenge => $"Tavla hazır, ortada {s.Rival.stake:N0}. Var mısın, yok musun?",
            _ => ""
        };

        internal static TalkOption[] Answers(CareerRunner runner)
        {
            var all = S.RivalAnswers();
            var list = new TalkOption[all.Length];
            for (int i = 0; i < all.Length; i++)
            {
                int pick = i;
                list[i] = new TalkOption(all[i].Label, () => Answer(runner, pick), i == all.Length - 1 ? "5A4430" : null, all[i].Cost > 0 ? Interface.Cash(all[i].Cost) : null, S.Money < all[i].Cost);
            }
            return list;
        }

        /// <summary>Hamleye cevap: karşısındayken de telefondan da aynı yoldan verilir.</summary>
        internal static bool Answer(CareerRunner runner, int pick)
        {
            bool challenge = S.RivalPending == RivalMove.Challenge, done = S.AnswerRival(pick, out var reply);
            if (done) runner.MoneyChanged();
            if (reply != "") runner.Ui.Toast(reply);
            Debug.Log($"OKEY kariyer rakip cevap={pick} oldu={done} pay={S.RivalShare}");
            if (done && challenge && pick == 0 && !Phone.Current.IsOpen) runner.Ui.BoutPanel(Bout.Duel);
            return done;
        }
    }
}
