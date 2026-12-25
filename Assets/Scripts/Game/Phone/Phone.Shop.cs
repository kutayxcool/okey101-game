using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Alışveriş (telefon, ev eşyası) ve tema (kılıf, duvar kâğıdı).
    internal sealed partial class Phone
    {
        static readonly string[] shelves = { "Telefon", "Tamirat", "Mobilya", "Diğer" };
        static readonly GoodsKind[][] shelf =
        {
            null, new[] { GoodsKind.Repair }, new[] { GoodsKind.Furniture }, new[] { GoodsKind.Electronics, GoodsKind.Wear, GoodsKind.Car, GoodsKind.Pet }
        };

        // Vitrindeki küçük telefon: gövde, duvar kâğıdı, çentik.
        static void Mini(Transform p, int model, float x, float y, float h, int paper)
        {
            float w = h / 2.04f;
            Color metal = model switch { 1 => ScreenKit.Hex("C4CCD8"), 2 => ScreenKit.Hex("5A6072"), _ => ScreenKit.Hex("FFCB52") };
            var body = ScreenKit.Plate(p, x, y, w, h, metal, 11, .3f);
            ScreenKit.Plate(body.transform, 0, 0, w - 4, h - 4, ScreenKit.Hex("08090C"), 9);
            float cut = model == 1 ? 18 : 0;
            RoundPic.On(body.transform, "w" + paper, 0, 0, w - 9, h - 9 - cut, model == 1 ? 2 : 7);
            if (model == 1) ScreenKit.Plate(body.transform, 0, -h / 2 + 8, 7, 7, ScreenKit.Hex("8A93A6"), 3);
            else ScreenKit.Plate(body.transform, 0, h / 2 - 10, 4, 4, Color.black, 2);
        }

        void ShopApp(int tab)
        {
            var c = App("Alışveriş", "E0701A", Home, note: $"Hesabında {ScreenKit.Cash(S.Money)}");
            var tabs = c.Empty(48);
            float tw = c.Wide / 4;
            for (int i = 0; i < 4; i++)
            {
                int to = i;
                ScreenKit.Btn(tabs, (i - 1.5f) * tw, 0, tw - 6, 42, shelves[i], i == tab ? ScreenKit.Hex("E0701A") : card, () => ShopApp(to), 17, 16);
            }
            if (tab == 0) { Phones(c); return; }
            for (int id = 0; id < CareerGoods.All.Length; id++)
            {
                var item = CareerGoods.All[id];
                if (System.Array.IndexOf(shelf[tab], item.Kind) < 0) continue;
                int which = id;
                bool own = S.Owns(id);
                var row = c.Card(118, card);
                var art = Resources.Load<Texture2D>($"Katalog/{id:00}");
                if (art) { var pic = RoundPic.On(row, "w0", -c.Wide / 2 + 70, 0, 122, 92, 12); pic.Show(art); }
                ScreenKit.Txt(row, item.Name, 72, 36, c.Wide - 160, 28, 19, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, item.Note + (item.Fame > 0 ? $". Her sabah +{item.Fame} ün" : ""), 72, 7, c.Wide - 160, 34, 14, soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(row, own ? "Sende var" : ScreenKit.Cash(S.PriceOfGoods(id)), 14, -34, c.Wide - 276, 30, 20, own ? green : S.Money >= S.PriceOfGoods(id) ? amber : red, TextAnchor.MiddleLeft, true);
                if (own) continue;
                ScreenKit.Btn(row, c.Wide / 2 - 66, -34, 112, 40, "Al", S.CanOrder(id, out _) ? ScreenKit.Hex("2FA84A") : ScreenKit.Hex("3A4058"), () =>
                {
                    if (!S.CanOrder(which, out string why)) { Snack(why, true); return; }
                    Close();
                    Runner.Deliver(which);
                }, 18, 14);
            }
        }

        void Phones(Column c)
        {
            if (S.Phone.order >= 0) c.Line($"{PhoneShop.Models[S.Phone.order].Name} yolda: kurye {S.CourierLeft} dakikaya yanında.", 40, 17, green, TextAnchor.MiddleCenter, true);
            for (int m = 1; m < PhoneShop.Models.Length; m++)
            {
                int which = m;
                var model = PhoneShop.Models[m];
                var row = c.Card(150, card);
                Mini(row, m, -c.Wide / 2 + 50, 0, 126, (m * 3 + 1) % 8);
                ScreenKit.Txt(row, model.Name, 46, 46, c.Wide - 130, 32, 23, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, model.Note, 46, 10, c.Wide - 130, 42, 16, soft, TextAnchor.MiddleLeft);
                bool mine = m == S.Phone.model, older = m < S.Phone.model;
                ScreenKit.Txt(row, mine ? "Elindeki" : older ? "Eskiden vardı" : ScreenKit.Cash(S.Haggled(model.Price)), -10, -42, c.Wide - 240, 32, 21, mine ? green : older ? soft : S.Money >= S.Haggled(model.Price) ? amber : red, TextAnchor.MiddleLeft, true);
                if (mine || older) continue;
                ScreenKit.Btn(row, c.Wide / 2 - 70, -42, 118, 44, "Satın al", S.CanOrderPhone(m, out _) ? ScreenKit.Hex("2FA84A") : ScreenKit.Hex("3A4058"), () =>
                {
                    if (!S.OrderPhone(which)) { S.CanOrderPhone(which, out string why); Snack(why, true); return; }
                    Spent();
                    ShopApp(0);
                    Snack($"Sipariş alındı. Kurye {CareerState.CourierMinutes} dakikada yanında.");
                }, 18, 14);
            }
            var style = c.Card(66, ScreenKit.Hex("2C2A5E"), () => StyleApp(true));
            ScreenKit.Pic(style, "i_tema", -c.Wide / 2 + 38, 0, 46, 46);
            ScreenKit.Txt(style, "Kılıflar ve duvar kâğıtları", 28, 0, c.Wide - 120, 30, 19, Color.white, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(style, "›", c.Wide / 2 - 20, 1, 20, 34, 26, soft);
        }

        // ---------- Tema ----------

        void StyleApp(bool covers)
        {
            var c = App("Tema", "4A44B0", Home, note: $"Hesabında {ScreenKit.Cash(S.Money)}");
            var tabs = c.Empty(48);
            ScreenKit.Btn(tabs, -c.Wide / 4, 0, c.Wide / 2 - 6, 42, "Kılıflar", covers ? ScreenKit.Hex("5A54D0") : card, () => StyleApp(true), 18, 16);
            ScreenKit.Btn(tabs, c.Wide / 4, 0, c.Wide / 2 - 6, 42, "Duvar kâğıtları", covers ? card : ScreenKit.Hex("5A54D0"), () => StyleApp(false), 18, 16);
            int count = covers ? PhoneShop.Covers.Length : PhoneShop.Papers.Length;
            float cw = c.Wide / 2 - 5, ch = covers ? 178 : 236;
            for (int i = 0; i < count; i += 2)
            {
                var row = c.Empty(ch, 10);
                for (int k = 0; k < 2 && i + k < count; k++)
                {
                    int id = i + k;
                    bool on = id == (covers ? S.Phone.cover : S.Phone.paper), has = S.Has(covers, id);
                    var (name, price) = covers ? (PhoneShop.Covers[id].name, PhoneShop.Covers[id].price) : (PhoneShop.Papers[id].name, PhoneShop.Papers[id].price);
                    price = S.Haggled(price);
                    var tile = ScreenKit.Plate(row, (k - .5f) * (cw + 10), 0, cw, ch, card, 18, .1f);
                    tile.raycastTarget = true;
                    ScreenKit.Rim(tile.transform, on ? green : new Color(1, 1, 1, .1f), 18, on ? 3 : 1.5f);
                    if (covers)
                    {
                        var hue = id == 0 ? Metal() : ScreenKit.Hex(PhoneShop.Covers[id].hex);
                        var shell = ScreenKit.Plate(tile.transform, 0, 24, 62, 112, hue, 14, .35f);
                        ScreenKit.Rim(shell.transform, new Color(1, 1, 1, .4f), 14, 2);
                        // Arka yüz: kamera adası.
                        var lens = ScreenKit.Plate(shell.transform, -13, 34, 26, 32, new Color(0, 0, 0, .55f), 8);
                        ScreenKit.Plate(lens.transform, 0, 7, 11, 11, ScreenKit.Hex("2A3A5A"), 5);
                        ScreenKit.Plate(lens.transform, 0, -7, 11, 11, ScreenKit.Hex("2A3A5A"), 5);
                    }
                    else RoundPic.On(tile.transform, "w" + id, 0, 26, cw - 16, ch - 68, 14);
                    ScreenKit.Txt(tile.transform, name, 0, -ch / 2 + 40, cw - 14, 24, 16, Color.white, heavy: true);
                    ScreenKit.Txt(tile.transform, on ? "Takılı" : has ? "Kullan" : ScreenKit.Cash(price), 0, -ch / 2 + 18, cw - 14, 22, 15, on ? green : has ? soft : S.Money >= price ? amber : red, heavy: true);
                    Tap.On(tile, () =>
                    {
                        if (on) return;
                        if (!S.Dress(covers, id, out string why)) { Snack(why, true); return; }
                        Spent();
                        if (covers)
                        {
                            // Yeni kılıf hemen elde görünür.
                            Build();
                            rig.anchoredPosition = seat;
                        }
                        StyleApp(covers);
                        Snack(name + (covers ? " takıldı." : " duvar kâğıdın oldu."));
                    }, null);
                }
            }
        }
    }
}
