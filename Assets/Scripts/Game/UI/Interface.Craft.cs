using System;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Okey.Game
{
    // Üretim sayfaları: ocak (malzeme seçimi), mini oyun, sonuç ve raf. Kurallar CareerState.Craft.cs'tedir.
    public sealed partial class Interface
    {
        Brew craftBrew;
        bool craftHot;
        bool craftGarden;
        internal bool Smuggling { set => craftHot = value; }
        CraftPlace craftPlace;
        readonly List<int> craftPot = new();
        static readonly string[] BrewHues = { "2F7A46", "6B4226", "C04A78", "C8782A", "8A6A2E" };
        static readonly string[] GradeHues = { "6A6258", "2F6FA8", "8A3FB0", "C8861E" };

        // Malzemenin kavanozu: kapağı, camı ve içindeki renk.
        static void Jar(Transform p, float x, float y, int rgb, float k = 1)
        {
            var g = Surface(p, x, y, 34 * k, 38 * k, "F4EEDDFF", radius: 7, rimHex: "8A7A60AA", gradient: .06f);
            Surface(g, 0, -3 * k, 26 * k, 26 * k, Hex(rgb), radius: 5, rimHex: "00000022", gradient: .22f);
            Surface(g, -8 * k, -2 * k, 4 * k, 20 * k, "FFFFFF66", radius: 2, rimHex: "00000000", gradient: 0);
            Surface(g, 0, 18 * k, 30 * k, 8 * k, "8A5A32FF", radius: 3, rimHex: "00000033", gradient: .2f);
        }

        void TripChips(Transform p, int mask, float x, float y, float width, int unknown = 0, int loved = 0, bool small = false)
        {
            float at = x - width / 2;
            for (int i = 0; i < CareerState.Trips.Length; i++)
            {
                if ((mask >> i & 1) == 0) continue;
                var t = CareerState.Trips[i];
                bool fresh = (unknown >> i & 1) == 1, heart = (loved >> i & 1) == 1;
                string name = Lang.T(t.Name);
                float w = small ? 16 + name.Length * 7.2f + (heart ? 12 : 0) : 34 + name.Length * 10.5f + (heart ? 12 : 0);
                if (at + w > x + width / 2) { at = x - width / 2; y -= small ? 24 : 36; }
                var chip = Surface(p, at + w / 2, y, w, small ? 21 : 30, Hex(t.Color), radius: small ? 10 : 15, rimHex: "00000040", gradient: .14f);
                Label(chip, name + (fresh ? " ★" : heart ? " ♥" : ""), 0, 0, small ? 12 : 16, w - (small ? 4 : 10), "1A1410", small ? 20 : 26, FontStyle.Bold);
                at += w + (small ? 5 : 8);
            }
        }

        /// <summary>Ocak: ana malzeme, raftaki katkılar ve kap. Aynı karışım daha önce yapıldıysa ne çıkacağı yazar.</summary>
        internal void CraftPage(CraftPlace place) { craftPlace = place; CraftPage(); }
        internal void CraftPage()
        {
            var s = CareerMode.State;
            var site = CareerState.CraftSites[(int)craftPlace];
            craftPot.RemoveAll(m => !s.ExtraOpen(m));
            const float High = 690;
            var p = CareerPaper(1180, High, craftPlace == CraftPlace.Kitchen ? "Ocağın Başı" : site.Name, CloseCareerPage);
            const float top = High / 2 - 126;
            // Mal aileleri.
            for (int b = 0; b < CareerState.BrewNames.Length; b++)
            {
                var brew = (Brew)b;
                bool open = s.BrewOpen(brew), on = craftBrew == brew;
                Action(p, open ? CareerState.BrewNames[b] : $"{Lang.T(CareerState.BrewNames[b])}  ·  {Lang.T("Ün")} {CareerState.BrewFame[b]}", top, () => { craftBrew = brew; craftPot.Clear(); CraftPage(); },
                    x: -432 + b * 216, w: 206, bg: on ? BrewHues[b] : "4A4038", h: 40, fontSize: 15).interactable = open && !on;
            }
            // Raf: aktarın on sekiz katkısı ya da saksıda yetişenler, üç sütun.
            NoteLabel(p, "Katkılar", -290, top - 42, 21, 160, NotebookRed, 30, FontStyle.Bold);
            Action(p, "Aktardan", top - 42, () => { craftGarden = false; CraftPage(); }, x: -476, w: 130, bg: craftGarden ? "4A4038" : Pine, h: 32, fontSize: 15).interactable = craftGarden;
            Action(p, "Saksıdan", top - 42, () => { craftGarden = true; CraftPage(); }, x: -104, w: 130, bg: craftGarden ? Pine : "4A4038", h: 32, fontSize: 15).interactable = !craftGarden;
            for (int i = craftGarden ? CareerState.FirstGrown : 0; i < (craftGarden ? CareerState.Extras.Length : CareerState.FirstGrown); i++)
            {
                int n = i, cell = craftGarden ? i - CareerState.FirstGrown : i;
                var e = CareerState.Extras[i];
                float x = -470 + cell % 3 * 190, y = top - 84 - cell / 3 * 61;
                bool open = s.ExtraOpen(i);
                int used = craftPot.FindAll(m => m == n).Count, left = s.Shelf(i) - used;
                var row = Surface(p, x, y, 182, 56, open ? "FFFDF2C8" : "D8D0C088", radius: 9, rimHex: "8A6A4055", gradient: .03f);
                Jar(row, -68, 0, open ? e.Color : 0x9a9488);
                Fit(NoteLabel(row, open ? e.Name : $"{Lang.T("Ün")} {e.Fame}", 20, 13, 16, 128, open ? NotebookDeep : NotebookMuted, 24, FontStyle.Bold, TextAnchor.MiddleLeft));
                if (!open) continue;
                NoteLabel(row, $"×{left}", -20, -13, 18, 40, left > 0 ? NotebookGreen : NotebookMuted, 24, FontStyle.Bold, TextAnchor.MiddleLeft);
                if (left > 0)
                    Action(row, "Kat", -14, () => { if (craftPot.Count < CareerState.MostMix) craftPot.Add(n); CraftPage(); }, x: 48, w: 72, bg: Pine, h: 26, fontSize: 14).interactable = craftPot.Count < CareerState.MostMix;
                else if (craftGarden) NoteLabel(row, "saksıda yetişir", 40, -13, 12, 100, NotebookMuted, 22, FontStyle.Italic);
                else
                    Action(row, $"Al {Cash(s.ExtraPrice(i, true))}", -14, () => { if (s.BuyExtra(n, 1, true)) { ScreenSound.Play("para", .5f); careerRunner.MoneyChanged(); } CraftPage(); }, x: 44, w: 84, bg: Walnut, h: 26, fontSize: 13).interactable = s.Money >= s.ExtraPrice(i, true);
            }
            NoteLabel(p, craftGarden ? "Bunlar satılmaz: tohumunu ek, büyüt, topla. Çay, kahve ve tütün yaprağı da saksıdan gelir." : "Buradan alınan katkı kuryeyle gelir, dörtte bir pahalıdır; Kapalı Çarşı'daki Aktar Safiye ucuza verir.", -290, -High / 2 + 104, 15, 540, NotebookMuted, 60, FontStyle.Italic);

            // Kap.
            const float Right = 300;
            NoteLabel(p, "Kap", Right, top - 42, 21, 100, NotebookRed, 30, FontStyle.Bold);
            // Bandrollü ya da kaçak: ana malzemenin yarısı eder, malı bir buçuk katına gider, parası kayıt dışıdır.
            bool grown = CareerState.GrownOnly(craftBrew);
            if (!s.HotOpen || grown) craftHot = false;
            Action(p, "Bandrollü", top - 42, () => { craftHot = false; CraftPage(); }, x: Right - 180, w: 126, bg: craftHot ? "4A4038" : Pine, h: 32, fontSize: 15).interactable = craftHot;
            Action(p, s.HotOpen ? "Kaçak" : $"{Lang.T("Kaçak")}  ·  {Lang.T("Ün")} {CareerState.HotFame}", top - 42, () => { craftHot = true; CraftPage(); }, x: Right + 180, w: 126, bg: craftHot ? Crimson : "4A4038", h: 32, fontSize: 15).interactable = !grown && s.HotOpen && !craftHot;
            int leaf = craftHot ? s.HotLeaves(craftBrew) : s.Leaves(craftBrew), leafCost = craftHot ? CareerState.HotCost(craftBrew) : CareerState.BrewCost[(int)craftBrew];
            // Saksıda özenle yetişen yaprak malı iyileştirir.
            int fine = craftHot ? 0 : s.LeafGood(craftBrew);
            var pot = Surface(p, Right, top - 120, 500, 112, craftHot ? "3A1C1CFF" : "3A2A20FF", radius: 26, rimHex: craftHot ? "E0604A99" : "C8985588", gradient: .2f);
            NoteLabel(pot, $"{Lang.T(CareerState.BrewLeaves[(int)craftBrew])}  ×{leaf}" + (fine > 0 && !grown ? $"  ·  {Lang.T(Growing.Grades[fine])}" : ""), -80, 34, 17, 310, "F4E6C8", 26, FontStyle.Bold, TextAnchor.MiddleLeft);
            if (grown) NoteLabel(pot, fine > 0 ? $"{Lang.T("kalitesi")} {Lang.T(Growing.Grades[fine])}" : "saksıda yetişir", 160, 34, 14, 170, "C8E0A8", 24, FontStyle.Italic);
            else Action(pot, $"Al {Cash(leafCost)}", 34, () => { if (craftHot ? s.BuyHotLeaves(craftBrew) : s.BuyLeaves(craftBrew)) { ScreenSound.Play("para", .5f); careerRunner.MoneyChanged(); } CraftPage(); }, x: 182, w: 100, bg: Pine, h: 28, fontSize: 14)
                .interactable = s.Money + (craftHot ? s.Dirty : 0) >= leafCost;
            for (int i = 0; i < CareerState.MostMix; i++)
            {
                int n = i;
                var slot = Surface(pot, -188 + i * 94, -20, 84, 56, "00000055", radius: 10, rimHex: "FFE2B033", gradient: 0);
                if (i >= craftPot.Count) { NoteLabel(slot, (i + 1).ToString(), 0, 0, 20, 60, "8A7458", 30, FontStyle.Bold); continue; }
                slot.GetComponent<Image>().raycastTarget = true;
                Jar(slot, 0, 2, CareerState.Extras[craftPot[i]].Color, 1.1f);
                slot.gameObject.AddComponent<Button>().onClick.AddListener(() => { craftPot.RemoveAt(n); CraftPage(); });
            }
            // Ne çıkacak: bilinen tarifte yazar, yenisinde merak bırakır.
            Recipe known = null;
            foreach (var r in s.RecipeBook) if (r.brew == (int)craftBrew && r.hot == craftHot && r.wrap == 0 && Same(r.mix, craftPot)) known = r;
            float y2 = top - 206;
            if (known != null)
            {
                NoteLabel(p, known.name, Right, y2, 25, 480, NotebookGreen, 34, FontStyle.Bold);
                TripChips(p, known.trips, Right, y2 - 40, 480);
            }
            else NoteLabel(p, craftPot.Count == 0 ? "Sade: hiçbir hâl bırakmaz, ucuza gider." : "Bu karışım hiç denenmedi. Ne çıkacağını pişince görürsün.", Right, y2 - 14, 18, 470, NotebookInk, 60, FontStyle.Italic);
            NoteLabel(p, craftHot ? "Kaçak mal bir buçuk katına gider ama parası kasadan geçmeden harcanmaz. Üstünde taşırken polise dikkat et." : "Her katkı kendi hâlini ekler, kaptaki bazı hâlleri de başka bir hâle çevirir. Sıra önemlidir.", Right, y2 - 116, 15, 470, NotebookMuted, 60, FontStyle.Italic);

            bool can = s.CanCook(craftBrew, craftPot, out string reason, craftPlace, craftHot);
            if (!can && reason != null) NoteLabel(p, reason, Right, -High / 2 + 168, 17, 480, NotebookRed, 28, FontStyle.Bold);
            Action(p, $"Pişir  ·  {site.Packs} {Lang.T("paket")}", -High / 2 + 124, CraftGamePage, x: Right, w: 300, bg: Pine, h: 50, fontSize: 21).interactable = can;
            Action(p, "Kabı boşalt", -High / 2 + 66, () => { craftPot.Clear(); CraftPage(); }, x: Right - 160, w: 150, bg: Walnut, h: 40, fontSize: 16).interactable = craftPot.Count > 0;
            Action(p, $"Zula  ·  {s.StockCount} / {s.StashRoom}", -High / 2 + 66, () => StashPage(CraftPage), x: Right, w: 150, bg: Teal, h: 40, fontSize: 15);
            Action(p, "Kapat", -High / 2 + 66, CloseCareerPage, x: Right + 160, w: 150, bg: Crimson, h: 40, fontSize: 16);
        }

        // Uzun ad (Hindistan cevizi gibi) kesilmez, küçülür.
        static Text Fit(Text t, int least = 11)
        {
            t.resizeTextForBestFit = true;
            (t.resizeTextMinSize, t.resizeTextMaxSize) = (least, t.fontSize);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            return t;
        }

        static bool Same(int[] a, List<int> b)
        {
            if (a.Length != b.Count) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        // ---------- Mini oyun ----------

        /// <summary>Tur ve denemeler: kabı hazır karışımla doldurur.</summary>
        internal void CraftSet(Brew brew, params int[] mix)
        {
            craftBrew = brew;
            craftPot.Clear();
            craftPot.AddRange(mix);
            CraftPage();
        }

        internal void CraftGamePage()
        {
            // Tütün harmanı kâsede elle karıştırılır.
            if (craftBrew == Brew.Tobacco) { HandWork.Stir(BrewTone((int)craftBrew), Cooked, CraftPage); return; }
            string[] titles = { "Demini Tuttur", "Kavurmayı Yakala", "Lokumu Karıştır", "Akideyi Kes" };
            string[] rules =
            {
                "Boşluk'a basılı tut: ateş harlanır, bırak: söner. İbreyi yeşil aralıkta tut.", "Çekirdek tam kahverengiyken Boşluk'a bas. Üç tava var, her biri daha hızlı.",
                "Kepçe işaretin üstünden geçerken Boşluk'a bas. Sekiz vuruş.", "Çizgi bıçağın altına gelince Boşluk'a bas. Yedi kesik."
            };
            var p = CareerPaper(900, 600, titles[(int)craftBrew], () => CraftPage());
            CareerLine(p, rules[(int)craftBrew], 186, 19, 780, NotebookInk, FontStyle.Italic, x: 0);
            var area = Surface(p, 0, -18, 780, 320, "2A1E18FF", radius: 18, rimHex: "C8985566", gradient: .12f);
            var game = area.gameObject.AddComponent<CraftGame>();
            game.Begin(this, craftBrew, Cooked);
            Action(p, "Geç  ·  sıradan çıkar", -230, () => { game.enabled = false; Cooked(.1f); }, x: 0, w: 260, bg: Walnut, h: 44, fontSize: 17);
        }

        void Cooked(float score)
        {
            var s = CareerMode.State;
            int grade = s.GradeOf(craftBrew, score);
            int id = s.Cook(craftBrew, craftPot, score, out bool fresh, craftPlace, craftHot);
            if (id < 0) { CraftPage(); return; }
            s.Pass(CareerState.CookMinutes);
            careerRunner.MoneyChanged();
            CareerMode.Save();
            ScreenSound.Play(fresh ? "kasa" : "klik", .7f);
            CookedPage(id, grade, fresh);
        }

        void CookedPage(int id, int grade, bool fresh)
        {
            var s = CareerMode.State;
            var r = s.RecipeBook[id];
            var p = CareerPaper(760, 560, fresh ? "Yeni Tarif!" : "Parti Hazır", CraftPage);
            Surface(p, 0, 150, 250, 44, GradeHues[grade] + "FF", radius: 22, rimHex: "00000044", gradient: .2f);
            NoteLabel(p, CareerState.GradeNames[grade], 0, 150, 24, 240, "FFF6E0", 36, FontStyle.Bold);
            card = p;
            var name = NoteField(r.name, 92, 420, 0, 24, 46);
            name.onEndEdit.AddListener(v => { if (s.NameRecipe(id, v)) CareerMode.Save(); });
            NoteLabel(p, "Adını yazıp değiştirebilirsin", 0, 58, 15, 420, NotebookMuted, 24, FontStyle.Italic);
            if (r.trips == 0) NoteLabel(p, "Sade: hiçbir hâl bırakmaz.", 0, 10, 18, 600, NotebookInk, 30, FontStyle.Italic);
            else
            {
                TripChips(p, r.trips, 0, 18, 640, r.trips & ~s.Tasted);
                NoteLabel(p, "★: daha önce hiç denemediğin hâl", 0, -62, 15, 600, NotebookMuted, 24, FontStyle.Italic);
            }
            NoteLabel(p, $"{CareerState.CraftSites[(int)craftPlace].Packs} paket zulaya girdi  ·  tanesi {Cash(CareerState.PackPrice((Brew)r.brew, r.trips, grade))}", 0, -106, 21, 640, NotebookGreen, 34, FontStyle.Bold);
            Action(p, "Bir tane dene", -176, () => TastePack(id, grade), x: -170, w: 210, bg: Pine, h: 48, fontSize: 19);
            Action(p, "Çantaya al", -176, () => StashPage(CraftPage), x: 45, w: 170, bg: Teal, h: 48, fontSize: 18);
            Action(p, "Ocağa dön", -176, CraftPage, x: 235, w: 170, bg: Walnut, h: 48, fontSize: 18);
        }

        void TastePack(int id, int grade)
        {
            var s = CareerMode.State;
            var r = s.RecipeBook[id];
            int fresh = s.Taste(id, grade);
            if (fresh < 0) return;
            CloseCareerPage();
            if ((Brew)r.brew is Brew.Lokum or Brew.Candy) ScreenSound.Play("isir", .7f);
            else HouseVices.Current?.Gulp();
            careerRunner.MoneyChanged();
            CareerMode.Save();
            var names = new List<string>();
            for (int i = 0; i < CareerState.Trips.Length; i++) if ((r.trips >> i & 1) == 1) names.Add(Lang.T(CareerState.Trips[i].Name));
            Toast(names.Count == 0 ? "Tadı yerinde, bir hâl bırakmadı." : $"{r.name}: {string.Join(", ", names)}");
        }

        // ---------- Köşedeki kart: üstümüzdeki hâller ----------

        RectTransform tripCard;
        string tripShown;

        /// <summary>Sol üstteki kartın altında, süren hâllerin adı ve kalan oyun dakikası.</summary>
        internal void TripBadge()
        {
            var s = CareerMode.State;
            if (!careerCard) return;
            int mask = s.TripsNow;
            string key = mask == 0 ? "" : mask + "/" + Mathf.CeilToInt(s.TripLeft);
            if (tripCard && key == tripShown) return;
            tripShown = key;
            if (tripCard) UnityEngine.Object.Destroy(tripCard.gameObject);
            tripCard = null;
            if (mask == 0) return;
            int n = CareerState.CountTrips(mask);
            tripCard = HudCard("Hâller", 24 + n * 18);
            HudLine(tripCard, 13, 11, HudAccent, HudW - 24, false, FontStyle.Bold).text = $"{Lang.T("Etkisi altındasın")}  ·  {Mathf.CeilToInt(s.TripLeft)} {Lang.T("dk")}";
            float y = 14;
            for (int i = 0; i < CareerState.Trips.Length; i++)
            {
                if ((mask >> i & 1) == 0) continue;
                y += 18;
                var dot = Surface(tripCard, 0, 0, 8, 8, Hex(CareerState.Trips[i].Color), radius: 4, rimHex: null, gradient: .1f);
                dot.anchorMin = dot.anchorMax = new Vector2(.5f, 1);
                dot.anchoredPosition = new Vector2(-HudW / 2 + 16, -y);
                var t = HudLine(tripCard, y, 11, Cream, HudW - 40, false, FontStyle.Bold);
                t.rectTransform.anchoredPosition += new Vector2(14, 0);
                t.text = CareerState.Trips[i].Name;
            }
        }

        // ---------- Hâllerin ekrandaki şakası ----------

        /// <summary>Çizgi roman sözü: "Hık!", "Miyav!", "Ha ha!". Fırlar, yaylanır, yükselip söner.</summary>
        internal void Comic(string text, string hue, float wait = 0, bool high = false)
        {
            if (!careerRoot || careerPage) return;
            // Art arda gelen sözler ekranın iki yanına dağılır, üst üste binmez.
            comicSide = -comicSide;
            var t = Label(careerRoot, text, comicSide * UnityEngine.Random.Range(90f, 330f), high ? UnityEngine.Random.Range(60f, 170f) : UnityEngine.Random.Range(-200f, -60f), high ? 64 : 46, 420, hue + "FF", 80, FontStyle.Bold);
            t.gameObject.name = "Söz";
            var edge = t.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(.10f, .05f, .03f, .95f);
            edge.effectDistance = new Vector2(3, -3);
            t.rectTransform.localEulerAngles = new Vector3(0, 0, UnityEngine.Random.Range(-14f, 14f));
            t.gameObject.AddComponent<ComicWord>().Begin(wait);
        }

        int comicSide = 1;
        RectTransform catFace;
        static Sprite catPaw;

        /// <summary>Miyav hâli: ekranın altında yürüdükçe kıpırdayan iki pati, yanlarda bıyıklar.</summary>
        internal void CatFace(float level, float pace)
        {
            bool on = level > .01f && careerRoot && !careerPage;
            if (catFace && catFace.gameObject.activeSelf != on) catFace.gameObject.SetActive(on);
            if (!on) return;
            if (!catFace)
            {
                catFace = Box(careerRoot, 0, 0, 0, 0, "00000000");
                catFace.name = "Kedi yüzü";
                catFace.GetComponent<Image>().raycastTarget = false;
                Stretch(catFace);
                catFace.SetAsFirstSibling();
                foreach (int side in new[] { -1, 1 })
                {
                    var paw = Rect(catFace, 0, 0, 190, 190);
                    paw.name = "Pati";
                    paw.anchorMin = paw.anchorMax = new Vector2(.5f + side * .25f, 0);
                    var art = paw.gameObject.AddComponent<Image>();
                    art.sprite = CatPaw();
                    art.raycastTarget = false;
                }
                foreach (int side in new[] { -1, 1 })
                    for (int k = 0; k < 3; k++)
                    {
                        var hair = Box(catFace, 0, 0, 200, 3, "FFF8ECB0");
                        hair.name = "Bıyık";
                        hair.GetComponent<Image>().raycastTarget = false;
                        hair.anchorMin = hair.anchorMax = new Vector2(.5f + side * .5f, .40f);
                        hair.pivot = new Vector2(0, .5f);
                        hair.anchoredPosition = new Vector2(side * 14, 26 - k * 26);
                        // Kenardan içeri uzanır.
                        hair.localEulerAngles = new Vector3(0, 0, side > 0 ? 180 - (9 - k * 9) : 9 - k * 9);
                    }
            }
            for (int i = 0; i < 2; i++)
            {
                var c = (RectTransform)catFace.GetChild(i);
                float beat = Mathf.Sin(Time.time * (pace > .4f ? 7 : 1.6f) + i * Mathf.PI) * (pace > .4f ? 26 : 5);
                c.anchoredPosition = new Vector2(0, 26 + beat - (1 - Mathf.SmoothStep(0, 1, level)) * 190);
                c.localEulerAngles = new Vector3(0, 0, (i == 0 ? -1 : 1) * 12 + beat * .25f);
            }
        }

        // Pati: turuncu tüy, dört parmak, pembe yastıklar.
        static Sprite CatPaw()
        {
            if (catPaw) return catPaw;
            const int N = 192;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var dots = new Color[N * N];
            Color fur = new(.95f, .62f, .30f), dark = new(.62f, .32f, .13f), pink = new(1, .70f, .72f);
            var toes = new[] { new Vector2(-.56f, .22f), new Vector2(-.21f, .52f), new Vector2(.21f, .52f), new Vector2(.56f, .22f) };
            static float Oval(float u, float v, float x, float y, float w, float h) => (1 - Mathf.Sqrt((u - x) * (u - x) / (w * w) + (v - y) * (v - y) / (h * h))) * Mathf.Min(w, h);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + .5f) / N * 2 - 1, v = (y + .5f) / N * 2 - 1;
                    float body = Mathf.Max(Oval(u, v, 0, -.18f, .62f, .56f), Oval(u, v, 0, -.75f, .44f, .60f)), pad = Oval(u, v, 0, -.18f, .33f, .25f);
                    foreach (var t in toes) { body = Mathf.Max(body, Oval(u, v, t.x, t.y, .27f, .32f)); pad = Mathf.Max(pad, Oval(u, v, t.x, t.y + .02f, .12f, .16f)); }
                    var c = Color.Lerp(dark, fur, Mathf.Clamp01((body - .035f) * 40));
                    c = Color.Lerp(c, pink, Mathf.Clamp01(pad * 40));
                    c.a = Mathf.Clamp01(body * 60);
                    dots[y * N + x] = c;
                }
            tex.SetPixels(dots);
            tex.Apply(false, true);
            return catPaw = Sprite.Create(tex, new UnityEngine.Rect(0, 0, N, N), new Vector2(.5f, .5f), 100);
        }

        // ---------- Raf ----------

        int stockFrom;

        /// <summary>Çantadaki mal: denenir; toptancıdaysak satılır.</summary>
        internal void StockPage(Action back, bool wholesale = false)
        {
            var s = CareerMode.State;
            const int Rows = 6;
            var all = s.Carry;
            stockFrom = Mathf.Clamp(stockFrom, 0, Mathf.Max(0, (all.Count - 1) / Rows * Rows));
            var p = CareerPaper(1080, 660, wholesale ? "Toptancı Tezgâhı" : "El Emeğin", back ?? CloseCareerPage);
            CareerLine(p, wholesale ? $"{Lang.T("Bugün")} {s.WholesaleLeft} {Lang.T("paket daha alır. Müşteriye elden satarsan daha çok kazanırsın.")}" : all.Count == 0 ? "Çantan boş. Zuladan mal al." : "Her paketi önce kendin dene: ne sattığını bil.", 206, 18, 900, NotebookInk, FontStyle.Italic, x: 0);
            for (int i = 0; i < Rows && stockFrom + i < all.Count; i++)
            {
                var o = all[stockFrom + i];
                var r = s.RecipeBook[o.recipe];
                float y = 152 - i * 68;
                int id = o.recipe, grade = o.grade;
                Surface(p, -478, y, 10, 50, BrewHues[r.brew] + "FF", radius: 4, rimHex: "00000022", gradient: .1f);
                Fit(NoteLabel(p, $"{s.PackName(o.recipe)}  ×{o.count}", -310, y + 13, 20, 310, NotebookDeep, 28, FontStyle.Bold, TextAnchor.MiddleLeft), 12);
                NoteLabel(p, $"{Lang.T(CareerState.GradeNames[grade])}  ·  {Cash(s.PackPrice(o))}", -310, y - 14, 16, 310, GradeHues[grade], 24, FontStyle.Bold, TextAnchor.MiddleLeft);
                TripChips(p, r.trips, 60, y + (CareerState.CountTrips(r.trips) > 3 ? 16 : 0), 400);
                if (wholesale && r.hot) NoteLabel(p, "Toptancı kaçak mal almaz", 400, y, 16, 240, NotebookRed, 30, FontStyle.Italic);
                else if (wholesale)
                {
                    Action(p, $"Sat  ·  {Cash(s.WholesalePrice(o))}", y, () => Sell(id, grade, 1), x: 348, w: 130, bg: Pine, h: 40, fontSize: 15).interactable = s.WholesaleLeft > 0;
                    Action(p, "Hepsini", y, () => Sell(id, grade, 99), x: 462, w: 86, bg: Teal, h: 40, fontSize: 15).interactable = s.WholesaleLeft > 0;
                }
                else Action(p, "Dene", y, () => TastePack(id, grade), x: 430, w: 120, bg: Pine, h: 40, fontSize: 17);
                NoteRule(p, y - 33, 990, "A8231B22");
            }
            void Sell(int id, int grade, int n)
            {
                int pay = s.SellWholesale(id, grade, n);
                if (pay > 0) { ScreenSound.Play("para", .7f); careerRunner.MoneyChanged(); CareerMode.Save(); }
                StockPage(back, true);
            }
            if (all.Count > Rows)
            {
                Action(p, "‹", -264, () => { stockFrom -= Rows; StockPage(back, wholesale); }, x: -250, w: 60, bg: Walnut, h: 42, fontSize: 22).interactable = stockFrom > 0;
                Action(p, "›", -264, () => { stockFrom += Rows; StockPage(back, wholesale); }, x: -180, w: 60, bg: Walnut, h: 42, fontSize: 22).interactable = stockFrom + Rows < all.Count;
            }
            Action(p, back == null ? "Kapat" : "Geri", -264, () => { if (back != null) back(); else CloseCareerPage(); }, x: 0, w: 200, bg: Crimson, h: 42, fontSize: 18);
        }

        // ---------- Malzeme tezgâhı ----------

        /// <summary>Aktar Safiye'nin katkıları: liste fiyatına.</summary>
        internal void ExtrasPage(Action back)
        {
            var s = CareerMode.State;
            var p = CareerPaper(900, 640, "Aktarın Katkıları", back ?? CloseCareerPage);
            CareerLine(p, "“Azı şifa, çoğu macera. Ne karıştırdığını bana sorma.”", 192, 18, 780, NotebookInk, FontStyle.Italic, x: 0);
            for (int i = 0; i < CareerState.FirstGrown; i++)
            {
                int n = i;
                var e = CareerState.Extras[i];
                bool open = s.ExtraOpen(i);
                float x = -272 + i % 3 * 272, y = 132 - i / 3 * 62;
                var row = Surface(p, x, y, 262, 56, open ? "FFFDF2C8" : "D8D0C088", radius: 9, rimHex: "8A6A4055", gradient: .03f);
                Jar(row, -106, 0, open ? e.Color : 0x9a9488);
                Fit(NoteLabel(row, open ? e.Name : $"{Lang.T("Ün")} {e.Fame}", -14, 11, 16, 136, open ? NotebookDeep : NotebookMuted, 24, FontStyle.Bold, TextAnchor.MiddleLeft));
                if (!open) continue;
                NoteLabel(row, $"×{s.Shelf(i)}", -14, -13, 16, 136, NotebookGreen, 22, FontStyle.Bold, TextAnchor.MiddleLeft);
                Action(row, Cash(e.Price), 0, () => { if (s.BuyExtra(n)) { ScreenSound.Play("para", .5f); careerRunner.MoneyChanged(); CareerMode.Save(); } ExtrasPage(back); }, x: 88, w: 72, bg: Pine, h: 34, fontSize: 15).interactable = s.Money >= e.Price;
            }
            Action(p, back == null ? "Kapat" : "Geri", -252, () => { if (back != null) back(); else CloseCareerPage(); }, x: 0, w: 200, bg: Crimson, h: 42, fontSize: 18);
        }

        // Mini oyunun çizimleri Interface'in kendi parçalarıyla yapılır.
        internal static RectTransform CraftSurface(Transform p, float x, float y, float w, float h, string color, int radius = 8, string rim = "00000033", float shade = .1f) => Surface(p, x, y, w, h, color, radius, rim, gradient: shade);
        internal Text CraftLabel(Transform p, string text, float x, float y, int size, float w, string color) => Label(p, text, x, y, size, w, color, size + 12, FontStyle.Bold);
    }

    /// <summary>Ekranda fırlayıp sönen söz.</summary>
    internal sealed class ComicWord : MonoBehaviour
    {
        const float Life = 1.25f;
        Text text;
        Vector2 from;
        float born;

        internal void Begin(float wait)
        {
            text = GetComponent<Text>();
            from = text.rectTransform.anchoredPosition;
            born = Time.time + wait;
            transform.localScale = Vector3.zero;
        }

        void Update()
        {
            float t = Time.time - born;
            if (t < 0) return;
            if (t > Life) { Destroy(gameObject); return; }
            // Yaylanarak açılır.
            float pop = t < .32f ? 1 + Mathf.Cos(t * 24) * -Mathf.Exp(-t * 11) : 1;
            transform.localScale = Vector3.one * pop;
            text.rectTransform.anchoredPosition = from + Vector2.up * (70 * t);
            var c = text.color;
            c.a = Mathf.Clamp01((Life - t) * 3);
            text.color = c;
        }
    }

    /// <summary>
    /// Dört kısa ustalık oyunu; Boşluk ya da sol tuşla oynanır, 0–1 arası puan verir. Çay: ibreyi aralıkta tut. Kahve: rengi yakala.
    /// Lokum: kepçeyi işarette yakala. Akide: çizgide kes.
    /// </summary>
    internal sealed class CraftGame : MonoBehaviour
    {
        Brew brew;
        Action<float> done;
        float score, clock, over;
        int turn;
        Text say, count;
        // Çay
        RectTransform needle, band, fire;
        float heat = .2f, push, goal = .5f;
        // Kahve
        readonly List<Image> beans = new();
        RectTransform sweep;
        float roast;
        bool waits;
        // Lokum
        RectTransform ladle;
        readonly List<RectTransform> marks = new();
        readonly List<float> angles = new();
        float spin;
        // Akide
        RectTransform strip;
        readonly List<float> lines = new();
        float slide;

        const int Pans = 3, Beats = 8, Cuts = 7;
        internal bool Finished => over > 0;

        internal void Begin(Interface ui, Brew kind, Action<float> finished)
        {
            (brew, done) = (kind, finished);
            say = ui.CraftLabel(transform, "", 0, -132, 22, 700, "F4E6C8");
            count = ui.CraftLabel(transform, "", 0, 132, 20, 700, "E8C880");
            switch (kind)
            {
                case Brew.Tea: Tea(); break;
                case Brew.Coffee: Coffee(); break;
                case Brew.Lokum: Lokum(); break;
                default: Candy(); break;
            }
        }

        static bool Tap => (Keyboard.current?.spaceKey.wasPressedThisFrame ?? false) || (Mouse.current?.leftButton.wasPressedThisFrame ?? false);
        static bool Held => (Keyboard.current?.spaceKey.isPressed ?? false) || (Mouse.current?.leftButton.isPressed ?? false);
        internal bool? Press; // tur ve denemeler: tuşun yerine

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            if (over > 0) { if ((over -= dt) <= 0) { enabled = false; done(Mathf.Clamp01(score)); } return; }
            clock += dt;
            switch (brew)
            {
                case Brew.Tea: TeaStep(dt); break;
                case Brew.Coffee: CoffeeStep(dt); break;
                case Brew.Lokum: LokumStep(dt); break;
                default: CandyStep(dt); break;
            }
            Press = null;
        }

        void End(float points)
        {
            score = points;
            over = 1.1f;
            count.text = Lang.T(points >= .92f ? "Usta elinden çıkmış gibi!" : points >= .7f ? "Çok iyi oldu." : points >= .4f ? "Fena değil." : "Biraz aceleye geldi.");
        }

        void Hit(float points)
        {
            score += points;
            say.text = Lang.T(points > .85f ? "Tam isabet!" : points > .5f ? "İyi" : points > 0 ? "Kıyısından" : "Kaçtı");
            ScreenSound.Play(points > .5f ? "klik" : "tak", .7f);
        }

        // ---------- Çay: ibre yeşil aralıkta tutulur ----------

        void Tea()
        {
            // Çaydanlık, altındaki ateş ve yanındaki ibre.
            fire = Interface.CraftSurface(transform, -220, -92, 120, 40, "FF7A2AFF", 20, "FFD23A88", .5f);
            Interface.CraftSurface(transform, -220, -22, 170, 110, "C8CCD0FF", 34, "FFFFFF66", .3f);
            Interface.CraftSurface(transform, -220, 62, 110, 66, "D8DCE0FF", 24, "FFFFFF66", .3f);
            Interface.CraftSurface(transform, -220, 100, 26, 16, "3A2A20FF", 8);
            Interface.CraftSurface(transform, -118, 6, 62, 16, "B8BCC0FF", 8);
            Interface.CraftSurface(transform, 110, 0, 420, 46, "15100CFF", 23, "C8985588", 0);
            band = Interface.CraftSurface(transform, 110, 0, 110, 40, "3FA85AFF", 18, "00000000", .15f);
            needle = Interface.CraftSurface(transform, 110, 0, 8, 74, "FFF2C8FF", 4, "00000088", 0);
        }

        void TeaStep(float dt)
        {
            const float Long = 10;
            bool held = Press ?? Held;
            push = Mathf.MoveTowards(push, held ? .62f : -.48f, dt * 2.6f);
            heat = Mathf.Clamp01(heat + push * dt);
            goal = .5f + .27f * Mathf.Sin(clock * .8f) + .08f * Mathf.Sin(clock * 2.1f);
            const float Half = .13f;
            bool inside = Mathf.Abs(heat - goal) < Half;
            if (clock > 1) score += (inside ? 1 : Mathf.Abs(heat - goal) < Half * 1.8f ? .35f : 0) * dt / (Long - 1);
            band.anchoredPosition = new Vector2(110 + (goal - .5f) * 420, 0);
            needle.anchoredPosition = new Vector2(110 + (heat - .5f) * 420, 0);
            fire.localScale = new Vector3(1, .6f + .7f * Mathf.InverseLerp(-.48f, .62f, push) + .08f * Mathf.Sin(clock * 21), 1);
            say.text = Lang.T(inside ? "Tam demini alıyor" : heat < goal ? "Harla" : "Kıs");
            count.text = Mathf.CeilToInt(Mathf.Max(0, Long - clock)).ToString();
            if (clock >= Long) End(score * 1.06f);
        }

        // ---------- Kahve: çekirdeğin rengi yakalanır ----------

        void Coffee()
        {
            Interface.CraftSurface(transform, -190, 0, 230, 230, "2A2C30FF", 115, "8A8E94AA", .3f);
            Interface.CraftSurface(transform, -40, -4, 110, 26, "4A3020FF", 13, "00000055", .2f);
            var r = new System.Random(5);
            for (int i = 0; i < 34; i++)
            {
                float a = i * 2.4f, d = 9 * Mathf.Sqrt(i) * 1.75f;
                var b = Interface.CraftSurface(transform, -190 + Mathf.Cos(a) * d, Mathf.Sin(a) * d, 24, 16, "7A9A4AFF", 8, "00000055", .25f);
                b.localRotation = Quaternion.Euler(0, 0, r.Next(180));
                beans.Add(b.GetComponent<Image>());
            }
            Interface.CraftSurface(transform, 190, 0, 300, 40, "15100CFF", 20, "C8985588", 0);
            foreach (var (at, w, c) in new[] { (-.39f, .22f, "7A9A4AFF"), (-.17f, .22f, "B08A3AFF"), (.05f, .22f, "8A5226FF"), (.21f, .10f, "5A3018FF"), (.38f, .24f, "1A100AFF") })
                Interface.CraftSurface(transform, 190 + at * 290, 0, w * 290, 30, c, 6, "00000000", 0);
            Interface.CraftSurface(transform, 190 + .21f * 290, 30, 26, 10, "FFD86AFF", 5);
            sweep = Interface.CraftSurface(transform, 190, 0, 6, 58, "FFF2C8FF", 3, "00000088", 0);
        }

        static Color Roast(float k)
        {
            Color a = new(.48f, .60f, .29f), b = new(.69f, .54f, .23f), c = new(.54f, .32f, .15f), d = new(.35f, .19f, .09f), e = new(.08f, .05f, .03f);
            return k < .3f ? Color.Lerp(a, b, k / .3f) : k < .55f ? Color.Lerp(b, c, (k - .3f) / .25f) : k < .71f ? Color.Lerp(c, d, (k - .55f) / .16f) : Color.Lerp(d, e, (k - .71f) / .2f);
        }

        void CoffeeStep(float dt)
        {
            count.text = $"{Mathf.Min(turn + 1, Pans)} / {Pans}";
            if (waits)
            {
                if (clock < .8f) return;
                waits = false;
                roast = 0;
                if (turn == Pans) { End(score / Pans); return; }
            }
            roast += dt * (.24f + turn * .09f) * (.85f + .15f * Mathf.Sin(clock * 3));
            for (int i = 0; i < beans.Count; i++) beans[i].color = Roast(roast + (i % 5 - 2) * .012f);
            sweep.anchoredPosition = new Vector2(190 + (Mathf.Min(roast, 1) - .5f) * 290, 0);
            bool tap = Press ?? Tap;
            if (!tap && roast < 1) return;
            float miss = Mathf.Abs(roast - .71f);
            Hit(roast >= 1 ? 0 : miss < .035f ? 1 : miss < .075f ? .75f : miss < .14f ? .4f : 0);
            if (roast >= .9f) say.text = Lang.T("Yandı!");
            turn++;
            waits = true;
            clock = 0;
        }
        internal float RoastNow => waits ? 0 : roast;

        // ---------- Lokum: kepçe işaretin üstünden geçerken basılır ----------

        void Lokum()
        {
            Interface.CraftSurface(transform, 0, 0, 236, 236, "8A5A32FF", 118, "E8B070AA", .25f);
            Interface.CraftSurface(transform, 0, 0, 206, 206, "F0A0B8FF", 103, "00000033", .12f);
            Interface.CraftSurface(transform, 0, 0, 120, 120, "F6B8CCFF", 60, "00000000", .1f);
            ladle = Interface.CraftSurface(transform, 0, 0, 16, 208, "00000000", 4, "00000000", 0);
            Interface.CraftSurface(ladle, 0, 52, 12, 104, "6A4020FF", 6, "00000055", .2f);
            Interface.CraftSurface(ladle, 0, 98, 34, 22, "7A4C28FF", 10, "00000055", .2f);
            var r = new System.Random(Environment.TickCount);
            float a = 100;
            for (int i = 0; i < Beats; i++)
            {
                a += 78 + r.Next(95);
                angles.Add(a);
                var m = Interface.CraftSurface(transform, 0, 0, 22, 22, "FFE070FF", 11, "7A5A10FF", .2f);
                float rad = a * Mathf.Deg2Rad;
                m.anchoredPosition = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)) * 98;
                m.gameObject.SetActive(false);
                marks.Add(m);
            }
        }

        void LokumStep(float dt)
        {
            count.text = $"{Mathf.Min(turn + 1, Beats)} / {Beats}";
            spin += dt * (125 + turn * 9);
            ladle.localRotation = Quaternion.Euler(0, 0, -spin);
            for (int i = 0; i < Beats; i++) marks[i].gameObject.SetActive(i == turn && spin > angles[i] - 200);
            float off = spin - angles[turn];
            bool tap = Press ?? Tap;
            if (tap || off > 24)
            {
                float miss = Mathf.Abs(off);
                Hit(miss < 8 ? 1 : miss < 15 ? .75f : miss < 24 ? .4f : 0);
                if (++turn == Beats) { foreach (var m in marks) m.gameObject.SetActive(false); End(score / Beats); }
            }
        }
        internal float LadleOff => turn < Beats ? spin - angles[turn] : 999;

        // ---------- Akide: şerit kayar, çizgide kesilir ----------

        void Candy()
        {
            strip = Interface.CraftSurface(transform, 0, 0, 10, 10, "00000000", 1, "00000000", 0);
            var r = new System.Random(Environment.TickCount);
            float x = 320;
            for (int i = 0; i < Cuts; i++) { x += 120 + r.Next(110); lines.Add(x); }
            float end = x + 200;
            for (int i = 0; i * 40 < end; i++) Interface.CraftSurface(strip, 20 + i * 40, 0, 40.5f, 64, i % 2 == 0 ? "E8482AFF" : "FFD8A0FF", 3, "00000000", .3f);
            foreach (float l in lines) Interface.CraftSurface(strip, l, 0, 6, 84, "FFFFFFFF", 3, "00000066", 0);
            var knife = Interface.CraftSurface(transform, 0, 74, 14, 62, "D8DCE0FF", 4, "00000066", .3f);
            Interface.CraftSurface(knife, 0, 42, 20, 34, "5A3420FF", 7, "00000055", .2f);
            needle = knife;
            gameObject.AddComponent<RectMask2D>();
        }

        void CandyStep(float dt)
        {
            count.text = $"{Mathf.Min(turn + 1, Cuts)} / {Cuts}";
            slide += dt * (190 + turn * 16);
            strip.anchoredPosition = new Vector2(-slide, -20);
            push = Mathf.MoveTowards(push, 0, dt * 6);
            needle.anchoredPosition = new Vector2(0, 74 - 46 * push);
            float off = slide - lines[turn];
            bool tap = Press ?? Tap;
            if (tap || off > 34)
            {
                float miss = Mathf.Abs(off);
                if (tap) push = 1;
                Hit(miss < 9 ? 1 : miss < 18 ? .75f : miss < 34 ? .4f : 0);
                if (++turn == Cuts) End(score / Cuts);
            }
        }
        internal float CutOff => turn < Cuts ? slide - lines[turn] : 999;
        internal bool TooCold => heat < goal;
    }
}
