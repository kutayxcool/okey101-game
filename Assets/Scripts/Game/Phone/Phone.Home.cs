using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // "Evim": evin değeri, eksik kalan eşya ve düzenleme ekranının kapısı.
    internal sealed partial class Phone
    {
        const string HomeHue = "127A78";

        void HomeApp()
        {
            var d = S.Home;
            bool inside = Runner.Home.Inside;
            var c = App("Evim", HomeHue, Home, note: inside ? "Şu an evdesin" : "Düzenlemek için eve git");
            int bought = 0, moved = 0, styles = 0, own = 0;
            foreach (var i in d.items) if (!HomePieces.Is(i.id)) bought++; else if (CareerState.Moved(i)) moved++;
            foreach (int s in d.style) if (s > 0) styles++;
            foreach (var g in S.Data.goods) if (CareerGoods.All[g].Fame > 0) own += CareerGoods.All[g].Fame;
            var top = c.Card(196, ScreenKit.Hex("0F5A58"));
            ScreenKit.Rim(top, new Color(1, 1, 1, .16f), 18);
            ScreenKit.Pic(top, "i_ev", -c.Wide / 2 + 62, 40, 88, 88);
            ScreenKit.Txt(top, "Evin ve eşyaların", 52, 62, c.Wide - 150, 26, 17, new Color(1, 1, 1, .8f), TextAnchor.MiddleLeft);
            ScreenKit.Txt(top, ScreenKit.Cash(CareerGoods.Worth(S.Data.goods) + S.HomeDecorWorth), 52, 28, c.Wide - 150, 42, 31, Color.white, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(top, own > 0 ? $"Her sabah +{own} ün getiriyor" : "Güzel bir ev her sabah ün getirir", 0, -28, c.Wide - 40, 26, 17, Color.white, TextAnchor.MiddleLeft);
            ScreenKit.Txt(top, bought + moved + styles == 0 ? "Ev ilk günkü düzeninde duruyor." : $"{bought} süs eşyası, yeri değişen {moved} parça, {styles} yeni yüzey", 0, -62, c.Wide - 40, 26, 16, new Color(1, 1, 1, .8f), TextAnchor.MiddleLeft);

            var go = c.Card(84, inside ? ScreenKit.Hex("2F9A4A") : card, () =>
            {
                if (!Runner.Home.Inside) { Snack("Düzenlemek için evin içinde olmalısın.", true); return; }
                Close(true);
                Runner.Home.Decorate();
            });
            ScreenKit.Txt(go, "Evi düzenle", -10, 14, c.Wide - 70, 32, 23, Color.white, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(go, "Eşyayı taşı, süs al, zemini ve duvarı değiştir", -10, -17, c.Wide - 70, 24, 15, new Color(1, 1, 1, .82f), TextAnchor.MiddleLeft);
            ScreenKit.Txt(go, "›", c.Wide / 2 - 20, 1, 20, 36, 28, Color.white);

            c.Title("Eve daha neler gelebilir");
            for (int id = 0; id < CareerGoods.All.Length; id++)
            {
                if (S.Owns(id)) continue;
                var g = CareerGoods.All[id];
                var row = c.Card(88, card);
                var art = Resources.Load<Texture2D>($"Katalog/{id:00}");
                if (art)
                {
                    var frame = ScreenKit.Plate(row, -c.Wide / 2 + 62, 0, 96, 66, ScreenKit.Hex("E9DFC6"), 10);
                    var pic = ScreenKit.Node(frame.transform, 0, 0, 90, 60, "Resim").gameObject.AddComponent<UnityEngine.UI.RawImage>();
                    pic.texture = art;
                    pic.raycastTarget = false;
                }
                ScreenKit.Txt(row, g.Name, 56, 14, c.Wide - 150, 28, 19, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, ScreenKit.Cash(S.PriceOfGoods(id)) + (g.Fame > 0 ? $"  ·  +{g.Fame} ün" : ""), 56, -15, c.Wide - 150, 24, 16, S.Money >= S.PriceOfGoods(id) ? green : amber, TextAnchor.MiddleLeft, true);
            }
            c.Line("Bunlar salondaki telefon sehpasının üstündeki katalogdan ısmarlanır.", 54, 16, soft, TextAnchor.MiddleCenter);
        }
    }
}
