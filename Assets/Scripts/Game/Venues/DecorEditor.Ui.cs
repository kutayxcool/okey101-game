using System;
using System.Collections;
using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Düzenleme ekranının yüzü: üst şerit, tuş ipuçları, katalog, renk ve biçim sayfaları.
    internal sealed partial class DecorEditor
    {
        const float PageW = 500, PageH = 1000;
        static readonly Color ink = ScreenKit.Hex("17110DF4"), tile = ScreenKit.Hex("2A201A"), gold = ScreenKit.Hex("E0B45A"), soft = ScreenKit.Hex("C4B49C"), good = ScreenKit.Hex("6FD08A"), bad = ScreenKit.Hex("FF8A78"), chosen = ScreenKit.Hex("8A5E22");

        RectTransform canvas, bar, hints, page;
        Text cash, say, hintText;
        float sayUntil;
        string hintsFor;
        int tab = -1;                       // açık katalog rafı; -1: eşya ya da yüzey sayfası
        Action leave;                       // sayfadan çıkarken yapılacak iş (alınmamış biçimi geri çevirir)
        ScrollRect list;
        static int shelf;                   // son bakılan raf: katalog orada açılır

        void BuildUi()
        {
            canvas = BigScreen.Canvas("Düzenleme", 240);
            say = null;
            var line = ScreenKit.Plate(canvas, 0, 0, 900, 52, ScreenKit.Hex("120D0AE6"), 18);
            Anchor(line.rectTransform, .5f, 0, 0, 128);
            ScreenKit.Rim(line.transform, new Color(1, 1, 1, .14f), 18, 1.5f);
            say = ScreenKit.Txt(line.transform, "", 0, 0, 860, 46, 23, Color.white, heavy: true);
            line.gameObject.SetActive(false);
            var foot = ScreenKit.Plate(canvas, 0, 0, 1180, 56, ink, 18);
            Anchor(foot.rectTransform, .5f, 0, 0, 58);
            ScreenKit.Rim(foot.transform, new Color(1, 1, 1, .12f), 18, 1.5f);
            hints = foot.rectTransform;
            hintText = ScreenKit.Txt(foot.transform, "", 0, 0, 1150, 48, 21, Color.white);
            Bar();
        }

        static void Anchor(RectTransform r, float ax, float ay, float x, float y)
        {
            r.anchorMin = r.anchorMax = new Vector2(ax, ay);
            r.anchoredPosition = new Vector2(x, y);
        }

        // Üst şerit: mekânın adı, para, bakış ve kat düğmeleri.
        void Bar()
        {
            if (bar) { bar.gameObject.SetActive(false); Destroy(bar.gameObject); }
            bool floors = Bird && site.Levels.Count > 1;
            float w = Bird ? floors ? 1240 : 1000 : 640;
            var b = ScreenKit.Plate(canvas, 0, 0, w, 66, ink, 20);
            bar = b.rectTransform;
            Anchor(bar, .5f, 1, Bird ? -250 : 0, -50);
            ScreenKit.Rim(bar, new Color(1, 1, 1, .14f), 20, 1.5f);
            ScreenKit.Plate(bar, -w / 2 + 14, 0, 5, 38, gold, 2);
            ScreenKit.Txt(bar, site.Title, -w / 2 + 174, 11, 296, 30, 22, Color.white, TextAnchor.MiddleLeft, true);
            cash = ScreenKit.Txt(bar, "", -w / 2 + 174, -15, 296, 24, 18, gold, TextAnchor.MiddleLeft, true);
            Money();
            if (!Bird)
            {
                ScreenKit.Txt(bar, "Düzenleme: saat durdu", w / 2 - 160, 0, 290, 30, 19, soft, TextAnchor.MiddleRight);
                return;
            }
            float x = w / 2 - 92;
            ScreenKit.Btn(bar, x, 0, 150, 46, "Bitir", ScreenKit.Hex("2F7A4A"), Finish, 21, 14);
            ScreenKit.Btn(bar, x - 190, 0, 210, 46, "İçinde yürü", ScreenKit.Hex("4A3828"), () => SetBird(false), 21, 14);
            if (!floors) return;
            for (int i = 0; i < site.Levels.Count; i++)
            {
                int to = site.Levels[i];
                ScreenKit.Btn(bar, x - 378 - (site.Levels.Count - 1 - i) * 152, 0, 144, 46, site.LevelName(to), to == level ? chosen : tile, () => Storey(to), 19, 14);
            }
        }

        void Money() { if (cash) cash.text = "Cebinde " + ScreenKit.Cash(CareerMode.State.Money); }

        void Say(string text, bool wrong = false)
        {
            say.text = text;
            say.color = wrong ? bad : Color.white;
            sayUntil = Time.unscaledTime + 3.2f;
            if (wrong) ScreenSound.Play("hata", .5f);
        }

        void Hints()
        {
            // Taşırken konamama nedeni sürekli yazar.
            bool stuck = held && trouble != null;
            if (stuck) { say.text = trouble; say.color = bad; }
            var line = say.transform.parent.gameObject;
            bool show = stuck || Time.unscaledTime < sayUntil;
            if (line.activeSelf != show) line.SetActive(show);
            string key = $"{Bird}{(held ? 1 : 0)}{(fresh ? 1 : 0)}{(Picked ? Picked.GetHashCode() : 0)}{(page ? 1 : 0)}";
            if (key == hintsFor) return;
            hintsFor = key;
            static string K(string k, string what) => $"<color=#E0B45A><b>{k}</b></color> {what}";
            string gap = "     ";
            hints.gameObject.SetActive(Bird || !page);
            Anchor(hints, .5f, 0, Bird ? -250 : 0, 58);
            Anchor((RectTransform)say.transform.parent, .5f, 0, Bird || page ? -250 : 0, 128);
            hintText.text = held
                ? string.Join(gap, K("Sol tık", fresh ? $"Koy ve öde ({ScreenKit.Cash(site.Cost(DecorShop.Of(held.Item.id).Price))})" : "Koy"), K(Bird ? "R" : "R / Tekerlek", "Döndür"), fresh ? K("Shift + Sol tık", "Bir tane daha") : HomePieces.Is(held.Item.id) ? "" : K("X", "Geri ver"), K("Sağ tık", "Vazgeç"))
                : Bird ? string.Join(gap, K("Tut, sürükle", "Taşı"), K("R", "Döndür"), K("C", "Renk"), K("X", "Geri ver"), K("W A S D", "Gez"), K("Tekerlek", "Yaklaş"), K("V", "Yürü"))
                : Picked ? string.Join(gap, K("Sol tık", "Al: " + DecorShop.Of(Picked.Item.id).Name), HomePieces.Is(Picked.Item.id) ? "" : K("C", "Renk ve biçim"), K("R", "Döndür"), HomePieces.Is(Picked.Item.id) ? "" : K("X", "Geri ver"), K("V", "Kuş bakışı"))
                : string.Join(gap, K("Q", "Katalog"), site.Faces.Length > 0 ? K("C", "Bakılan yüzeyi boya") : "", K("V", "Kuş bakışı"), K("Esc", "Bitir"));
        }

        // ---------- Sayfa ----------

        RectTransform Page(string title, Action back)
        {
            leave?.Invoke();
            leave = null;
            if (page) { page.gameObject.SetActive(false); Destroy(page.gameObject); }
            else if (!Bird) HouseHud.OpenModal(Back, true);
            var p = ScreenKit.Plate(canvas, 0, 0, PageW, PageH, ink, 24);
            p.raycastTarget = true;
            page = p.rectTransform;
            Anchor(page, 1, .5f, -PageW / 2 - 24, 0);
            ScreenKit.Rim(page, new Color(1, 1, 1, .16f), 24, 1.5f);
            float x = -PageW / 2 + 28;
            if (back != null) { ScreenKit.Btn(page, -PageW / 2 + 46, PageH / 2 - 44, 48, 48, "‹", tile, back, 32, 16).Sound = "kapat"; x += 52; }
            ScreenKit.Txt(page, title, x + (PageW - 170) / 2, PageH / 2 - 44, PageW - 170, 42, 29, Color.white, TextAnchor.MiddleLeft, true);
            if (!Bird) ScreenKit.Btn(page, PageW / 2 - 46, PageH / 2 - 44, 48, 48, "✕", tile, () => ClosePage(), 24, 16).Sound = "kapat";
            tab = -1;
            hintsFor = null;
            return page;
        }

        void ClosePage(bool quiet = false)
        {
            if (!page) return;
            leave?.Invoke();
            leave = null;
            page.gameObject.SetActive(false);
            Destroy(page.gameObject);
            page = null;
            tab = -1;
            hintsFor = null;
            if (!Bird) HouseHud.CloseModal();
            if (!quiet) ScreenSound.Play("kapat", .5f);
        }

        RectTransform content;
        float y;
        void Scroller(float top, float height)
        {
            list = ScreenKit.List(page, 0, PageH / 2 - top - height / 2, PageW - 20, height, height);
            content = list.content;
            y = 6;
        }
        RectTransform Row(float h, float gap = 10)
        {
            var r = ScreenKit.Node(content, 0, 0, PageW - 44, h);
            r.anchorMin = r.anchorMax = new Vector2(.5f, 1);
            r.anchoredPosition = new Vector2(0, -y - h / 2);
            y += h + gap;
            content.sizeDelta = new Vector2(content.sizeDelta.x, Mathf.Max(list.viewport.rect.height, y + 16));
            return r;
        }

        // ---------- Katalog ----------

        List<(string name, DecorGroup? group, int kind)> Shelves()
        {
            var s = new List<(string, DecorGroup?, int)>();
            if (site.Faces.Length > 0) s.Add(("Yüzeyler", null, 0));
            foreach (var g in site.Groups) s.Add((DecorShop.GroupNames[(int)g], g, 1));
            if (site.Music) s.Add(("Müzik", null, 2));
            return s;
        }

        internal void Catalogue(int to = -1)
        {
            var shelves = Shelves();
            if (to < 0) to = Mathf.Min(shelf, shelves.Count - 1);
            shelf = to;
            Page("Katalog", null);
            tab = to;
            const int Cols = 3;
            float w = (PageW - 44) / Cols;
            int rows = (shelves.Count + Cols - 1) / Cols;
            for (int i = 0; i < shelves.Count; i++)
            {
                int k = i;
                ScreenKit.Btn(page, (i % Cols - 1) * w, PageH / 2 - 104 - i / Cols * 50, w - 8, 43, shelves[i].name, i == to ? chosen : tile, () => Catalogue(k), 20, 13);
            }
            float top = 84 + rows * 50 + 4;
            Scroller(top, PageH - top - 18);
            switch (shelves[to].kind)
            {
                case 0: FaceShelf(); break;
                case 2: MusicShelf(); break;
                default: StartCoroutine(GoodShelf(shelves[to].group.Value)); break;
            }
        }

        IEnumerator GoodShelf(DecorGroup group)
        {
            var mine = page;
            const float H = 214;
            float w = (PageW - 44 - 10) / 2;
            RectTransform row = null;
            int n = 0;
            var shots = new List<(RoundPic pic, int id)>();
            for (int id = 0; id < DecorShop.Items.Length; id++)
            {
                var item = DecorShop.Items[id];
                if (item.Group != group || !site.Offers(id)) continue;
                int which = id;
                if (n % 2 == 0) row = Row(H);
                var card = ScreenKit.Plate(row, (n % 2 - .5f) * (w + 10), 0, w, H, tile, 18, .12f);
                card.raycastTarget = true;
                ScreenKit.Rim(card.transform, new Color(1, 1, 1, .10f), 18, 1.5f);
                var pic = RoundPic.On(card.transform, "w0", 0, 26, 150, 150, 14);
                pic.color = Color.clear;
                shots.Add((pic, id));
                ScreenKit.Txt(card.transform, item.Name, 0, -H / 2 + 44, w - 16, 26, 19, Color.white, heavy: true);
                bool rich = CareerMode.State.Money >= site.Cost(item.Price);
                ScreenKit.Txt(card.transform, ScreenKit.Cash(site.Cost(item.Price)), 0, -H / 2 + 20, w - 16, 24, 18, rich ? gold : bad, heavy: true);
                Tap.On(card, () => Fresh(which), null).Hover = 1.02f;
                n++;
            }
            // Görseller kare kare çekilir: raf hemen açılır.
            foreach (var (pic, id) in shots)
            {
                yield return null;
                if (mine != page || !pic) yield break;
                pic.Show(VenueIcons.Decor(id));
                pic.color = Color.white;
            }
        }

        void MusicShelf()
        {
            var names = DecorShop.MusicNames;
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                bool on = site.Data.music == i;
                var row = Row(74);
                var card = ScreenKit.Plate(row, 0, 0, PageW - 44, 74, on ? chosen : tile, 16, .12f);
                card.raycastTarget = true;
                ScreenKit.Txt(card.transform, i == 0 ? "■" : on ? "♪" : "▶", -PageW / 2 + 62, 0, 50, 50, 27, on ? Color.white : gold, heavy: true);
                ScreenKit.Txt(card.transform, names[i], 26, 0, PageW - 160, 36, 22, Color.white, TextAnchor.MiddleLeft, true);
                Tap.On(card, () => { site.Data.music = k; site.Play(k); Catalogue(tab); }, null).Hover = 1.015f;
            }
            ScreenKit.Txt(Row(60), "Dükkânda açıkken çalar, kapıdan da hafifçe duyulur.", 0, 0, PageW - 60, 56, 18, soft);
        }

        // ---------- Yüzeyler ----------

        void FaceShelf()
        {
            foreach (var f in site.Faces)
            {
                var face = f;
                int k = (int)f, style = site.Data.style[k];
                var row = Row(86);
                var card = ScreenKit.Plate(row, 0, 0, PageW - 44, 86, tile, 16, .12f);
                card.raycastTarget = true;
                Preview(card.transform, f, style, -PageW / 2 + 74, 0, 74, 62, DecorShop.HueOf(site.Data, f), DecorShop.Hue2Of(site.Data, f));
                ScreenKit.Txt(card.transform, DecorShop.FaceNames[k], 52, 14, PageW - 190, 32, 23, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(card.transform, NameOf(f, style), 52, -17, PageW - 190, 26, 18, soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(card.transform, "›", PageW / 2 - 46, 1, 24, 40, 32, soft);
                Tap.On(card, () => FacePage(face), null).Hover = 1.015f;
            }
        }

        string NameOf(DecorFace f, int style) => style == 0 && site.First(f) is { } first ? first : DecorShop.Faces[(int)f][style].Name;

        // Biçimin küçük örneği: dokusu olanların dokusu, ötekilerin renkleri.
        static readonly Dictionary<string, Texture2D> samples = new();
        static string PatternOf(DecorFace f, int s) => f switch
        {
            DecorFace.Floor => new[] { "karo", "parke", "dama", "desenli", "mermer", "balıksırtı", "halıfleks", "mozaik" }[s],
            DecorFace.Wall => new[] { "eski sıva", "sıva", "lambri", "tuğla", "çizgili", "damask", "çini", "kadife" }[s],
            DecorFace.Ceiling => new[] { "sıva", "ahşap", "sıva", "teneke", "lambri" }[s],
            DecorFace.Front => new[] { "eski sıva", "sıva", "cephe tahta", "taş", "çini", "tuğla" }[s],
            DecorFace.Curtain => s == 5 ? "ahşap" : "kumaş",
            DecorFace.Uniform => "kumaş",
            _ => null
        };

        void Preview(Transform p, DecorFace f, int style, float x, float py, float w, float h, int a, int b)
        {
            if (style == 0 && site.First(f) != null)
            {
                var chip = ScreenKit.Plate(p, x, py, w, h, ScreenKit.Hex("4A3828"), 12, .25f);
                ScreenKit.Pic(chip.transform, "i_ev", 0, 0, h * .62f, h * .62f);
                ScreenKit.Rim(chip.transform, new Color(1, 1, 1, .2f), 12, 1.5f);
                return;
            }
            string name = PatternOf(f, style);
            if (f == DecorFace.Curtain && style == 0) name = null;
            bool half = f == DecorFace.Wall && style is 0 or 2 or 6;   // altı ve üstü ayrı renk
            if (name == null)
            {
                bool none = f == DecorFace.Curtain;
                var chip = ScreenKit.Plate(p, x, py, w, h, none ? ScreenKit.Hex("120D0A") : Dye.Rgb(a), 12, .25f);
                if (none) ScreenKit.Txt(chip.transform, "yok", 0, 0, w, h, 17, soft);
                else if (b >= 0) ScreenKit.Plate(chip.transform, 0, -h * .02f, w * .62f, h * .26f, Dye.Rgb(b), 6);
                ScreenKit.Rim(chip.transform, new Color(1, 1, 1, .2f), 12, 1.5f);
                return;
            }
            int main = f == DecorFace.Wall && style is 0 or 2 ? style == 2 ? b : a : f == DecorFace.Front && style == 4 ? 0xf0ece0 : a, second = f == DecorFace.Front && style == 4 ? a : half && style != 6 ? main : b < 0 ? main : b;
            string key = $"{name} {main} {second}";
            if (!samples.TryGetValue(key, out var tex) || !tex)
            {
                if (samples.Count > 90) { foreach (var t in samples.Values) if (t) Destroy(t); samples.Clear(); }
                var pattern = Pattern.Of(name);
                var data = new Color32[pattern.Side * pattern.Side];
                pattern.Paint(data, main, second);
                tex = new Texture2D(pattern.Side, pattern.Side, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
                tex.SetPixels32(data);
                tex.Apply(true);
                samples[key] = tex;
            }
            var pic = RoundPic.On(p, "w0", x, py, w, h, 12);
            pic.Show(tex);
            if (half) ScreenKit.Plate(pic.transform, 0, (style == 0 ? -1 : 1) * h * .3f, w - 2, h * .4f, Dye.Rgb(style == 0 ? b : a), 8);
        }

        internal void FacePage(DecorFace f)
        {
            int k = (int)f;
            var d = site.Data;
            // Alınmamış biçim önce denenir; sayfadan çıkınca eskisi geri gelir.
            var kept = (style: d.style[k], hue: d.hue[k], hue2: d.hue2[k]);
            Page(DecorShop.FaceNames[k], () => Catalogue());
            leave = () =>
            {
                if (site.Owns(f, d.style[k])) return;
                (d.style[k], d.hue[k], d.hue2[k]) = kept;
                site.Build(f);
            };
            Scroller(84, PageH - 100);
            Fill();

            void Fill()
            {
                ScreenKit.Wipe(content);
                y = 6;
                var styles = DecorShop.Faces[k];
                const float H = 118;
                float w = (PageW - 44 - 20) / 3;
                RectTransform row = null;
                for (int i = 0; i < styles.Length; i++)
                {
                    int s = i;
                    if (i % 3 == 0) row = Row(H);
                    bool on = d.style[k] == i, own = site.Owns(f, i);
                    var card = ScreenKit.Plate(row, (i % 3 - 1) * (w + 10), 0, w, H, on ? chosen : tile, 14, .1f);
                    card.raycastTarget = true;
                    if (on) ScreenKit.Rim(card.transform, gold, 14, 2.5f);
                    Preview(card.transform, f, i, 0, 20, w - 16, 62, styles[i].Hue, styles[i].Hue2);
                    ScreenKit.Txt(card.transform, NameOf(f, i), 0, -26, w - 10, 22, 16, Color.white, heavy: true);
                    ScreenKit.Txt(card.transform, own ? "Senin" : ScreenKit.Cash(site.Cost(styles[i].Price)), 0, -45, w - 10, 20, 15, own ? good : CareerMode.State.Money >= site.Cost(styles[i].Price) ? gold : bad, heavy: true);
                    Tap.On(card, () => Try(s), null).Hover = 1.02f;
                }
                int now = d.style[k];
                if (!site.Owns(f, now))
                {
                    ScreenKit.Btn(Row(64), 0, 0, PageW - 60, 58, $"Satın al: {styles[now].Name}, {ScreenKit.Cash(site.Cost(styles[now].Price))}", ScreenKit.Hex("2F7A4A"), () =>
                    {
                        // Denenen renkler korunur: satın alma yalnız biçimi işler.
                        var hues = (d.hue[k], d.hue2[k]);
                        if (!site.BuyFace(f, now, out var why)) { Say(why, true); return; }
                        (d.hue[k], d.hue2[k]) = hues;
                        runner.MoneyChanged();
                        Money();
                        ScreenSound.Play("para", .55f);
                        kept = (now, d.hue[k], d.hue2[k]);
                        Fill();
                    }, 21, 16);
                }
                if (now == 0 && (f == DecorFace.Curtain || site.First(f) != null)) return;
                bool two = styles[now].Hue2 >= 0;
                Colours(two ? 2 : 1, new[] { "Ana renk", "İkinci renk" },
                    i => i == 0 ? DecorShop.HueOf(d, f) : DecorShop.Hue2Of(d, f),
                    (i, c) => { if (i == 0) d.hue[k] = c; else d.hue2[k] = c; site.Recolor(f); });
            }

            void Try(int s)
            {
                if (d.style[k] == s) return;
                if (site.Bars(f, s) is { } why) { Say(why, true); return; }
                d.style[k] = s;
                d.hue[k] = d.hue2[k] = -1;
                if (site.Owns(f, s)) kept = (s, -1, -1);
                site.Build(f);
                float at = list.verticalNormalizedPosition;
                Fill();
                list.verticalNormalizedPosition = at;
            }
        }

        // ---------- Eşya ----------

        internal void ItemPage(DecorBody body)
        {
            var i = body.Item;
            var g = DecorShop.Of(i.id);
            Page(g.Name, () => { if (Bird) Pick(null); Catalogue(); });
            if (HomePieces.Is(i.id)) { PiecePage(body); return; }
            Scroller(84, PageH - 100);
            var top = Row(190);
            var back = ScreenKit.Plate(top, 0, 0, PageW - 44, 190, tile, 18, .12f);
            var pic = RoundPic.On(back.transform, "w0", g.Styles > 1 ? 0 : 0, g.Styles > 1 ? 16 : 0, 164, 150, 14);
            void Show() => pic.Show(VenueIcons.Decor(i.id, i.style, i.hue, i.hue2));
            Show();
            if (g.Styles > 1)
            {
                var names = g.Group == DecorGroup.Table ? DecorShop.ChairNames : g.Group == DecorGroup.Rug ? DecorShop.RugNames : DecorShop.PictureNames;
                var label = ScreenKit.Txt(back.transform, names[i.style], 0, -74, 250, 32, 20, Color.white, heavy: true);
                void Step(int by)
                {
                    i.style = (i.style + by + g.Styles) % g.Styles;
                    boxes.Remove(body);
                    bool was = Picked == body;
                    body = site.Renew(body);
                    if (was) Picked = body;
                    label.text = names[i.style];
                    Show();
                }
                ScreenKit.Btn(back.transform, -PageW / 2 + 72, -8, 60, 72, "‹", ScreenKit.Hex("4A3828"), () => Step(-1), 36, 16);
                ScreenKit.Btn(back.transform, PageW / 2 - 72, -8, 60, 72, "›", ScreenKit.Hex("4A3828"), () => Step(1), 36, 16);
            }
            var acts = Row(56);
            float w = (PageW - 44 - 20) / 3;
            bool wall = g.Mount == DecorMount.Wall;
            ScreenKit.Btn(acts, -w - 10, 0, w, 54, wall && Bird ? "Yükselt" : "Taşı", ScreenKit.Hex("3A5A7A"), () => { if (wall && Bird) Lift(.1f); else if (Take(body) && !Bird) ClosePage(); }, 20, 15);
            ScreenKit.Btn(acts, 0, 0, w, 54, wall ? "Alçalt" : "Döndür", ScreenKit.Hex("4A3828"), () => { Pick(body); if (wall) Lift(-.1f); else Turn(1); }, 20, 15);
            ScreenKit.Btn(acts, w + 10, 0, w, 54, $"Sat  +{ScreenKit.Cash(DecorShop.Resale(i.id))}", ScreenKit.Hex("7A2A24"), () => { Pick(body); Sell(); }, 18, 15);
            int n = g.Hue < 0 ? 0 : g.Hue2 < 0 ? 1 : 2;
            if (n > 0) Colours(n, new[] { g.Group == DecorGroup.Table ? "Masa" : g.Group == DecorGroup.Rug ? "Zemin" : "Ana renk", g.Group == DecorGroup.Table ? "Sandalye" : g.Group == DecorGroup.Rug ? "Desen" : "İkinci renk" },
                c => c == 0 ? DecorShop.HueOf(i) : DecorShop.Hue2Of(i),
                (c, rgb) => { if (c == 0) i.hue = rgb; else i.hue2 = rgb; body.Recolor(); });
        }

        // Evin kendi parçası: taşınır, döndürülür, ilk yerine döner; satılmaz.
        void PiecePage(DecorBody body)
        {
            var c = ScreenKit.Plate(page, 0, PageH / 2 - 150, PageW - 44, 120, tile, 18, .12f);
            ScreenKit.Txt(c.transform, "Evin kendi eşyası. Yerini ve yönünü değiştirebilirsin, satılmaz.", 0, 0, PageW - 90, 100, 21, soft);
            float w = (PageW - 44 - 10) / 2, at = PageH / 2 - 250;
            ScreenKit.Btn(page, -w / 2 - 5, at, w, 58, "Taşı", ScreenKit.Hex("3A5A7A"), () => { if (Take(body) && !Bird) ClosePage(); }, 21, 15);
            ScreenKit.Btn(page, w / 2 + 5, at, w, 58, "Döndür", ScreenKit.Hex("4A3828"), () => { Pick(body); Turn(1); }, 21, 15);
            ScreenKit.Btn(page, 0, at - 70, PageW - 44, 58, "İlk yerine koy", ScreenKit.Hex("4A3828"), () => Home(body), 21, 15);
        }

        // ---------- Renk ----------

        // Hazır renkler ve serbest seçici. Renk -1: biçimin kendi rengi.
        void Colours(int count, string[] names, Func<int, int> get, Action<int, int> set)
        {
            int which = 0;
            var tabs = Row(count > 1 ? 46 : 34);
            var swatches = Row(176, 14);
            var free = Row(262, 14);
            var own = Row(50);
            HuePicker picker = null;
            var picked = new List<(int rgb, GameObject rim)>();
            Image[] heads = new Image[2];
            int pending = int.MinValue;

            void Tabs()
            {
                ScreenKit.Wipe(tabs);
                if (count == 1) { ScreenKit.Txt(tabs, "Renk", 0, 0, PageW - 60, 32, 21, Color.white, TextAnchor.MiddleLeft, true); return; }
                float w = (PageW - 44) / 2;
                for (int i = 0; i < 2; i++)
                {
                    int to = i;
                    var b = ScreenKit.Btn(tabs, (i - .5f) * w, 0, w - 8, 44, names[i], i == which ? chosen : tile, () => { which = to; Tabs(); picker.Set(get(which)); Rims(); }, 20, 14);
                    heads[i] = ScreenKit.Plate(b.transform, -w / 2 + 30, 0, 24, 24, Dye.Rgb(get(i)), 12);
                    ScreenKit.Rim(heads[i].transform, new Color(1, 1, 1, .6f), 12, 1.5f);
                }
            }
            void Rims()
            {
                int now = get(which);
                foreach (var (rgb, rim) in picked) rim.SetActive(rgb == now);
                if (heads[which]) heads[which].color = Dye.Rgb(now);
            }
            void Apply(int rgb, bool fromPicker = false)
            {
                set(which, rgb);
                if (!fromPicker) picker.Set(get(which));
                Rims();
            }
            Tabs();
            const int Cols = 8;
            float cell = (PageW - 44) / Cols;
            for (int i = 0; i < DecorShop.Swatches.Length; i++)
            {
                int rgb = DecorShop.Swatches[i];
                var s = ScreenKit.Plate(swatches, (i % Cols - 3.5f) * cell, 58 - i / Cols * 58, cell - 9, 49, Dye.Rgb(rgb), 12, .12f);
                s.raycastTarget = true;
                ScreenKit.Rim(s.transform, new Color(1, 1, 1, .18f), 12, 1.5f);
                var rim = ScreenKit.Rim(s.transform, Color.white, 12, 4).gameObject;
                picked.Add((rgb, rim));
                Tap.On(s, () => Apply(rgb), null).Hover = 1.08f;
            }
            ScreenKit.Txt(free, "Serbest renk", 0, 118, PageW - 60, 26, 19, soft, TextAnchor.MiddleLeft, true);
            // Sürüklerken doku karede bir kez boyanır.
            picker = HuePicker.On(free, 0, -14, PageW - 56, 222, get(0), rgb => { if (pending == int.MinValue) StartCoroutine(Later()); pending = rgb; });
            IEnumerator Later() { yield return null; int rgb = pending; pending = int.MinValue; if (free) Apply(rgb, true); }
            ScreenKit.Btn(own, 0, 0, PageW - 60, 48, "Kendi rengine dön", tile, () => Apply(-1), 19, 14);
            Rims();
        }
    }
}
