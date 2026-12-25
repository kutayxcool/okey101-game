using Okey.Core;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Emlak uygulaması: oturulan ev, işyerlerinin kasaları ve satılık ilanlar.
    internal sealed partial class Phone
    {
        /// <summary>Uygulamayı dışarıdan açar (deneme turu).</summary>
        internal void ShowEstate(int tab) { if (!IsOpen) Open(); EstateApp(tab); }

        bool EstateNews
        {
            get
            {
                foreach (var f in S.OwnFirms) if (f.trouble > 0 || f.till >= CareerState.TillLimit(f)) return true;
                return false;
            }
        }

        void EstateApp(int tab = 0)
        {
            const string Hue = "1F6A50";
            var c = App("Emlak", Hue, Home, note: S.EstateWorth > 0 ? string.Format(Lang.T("Mal varlığın: {0}"), ScreenKit.Cash(S.EstateWorth)) : null);
            var tabs = c.Card(56, new Color(1, 1, 1, .05f));
            string[] names = { "Benim", "Evler", "İşyerleri" };
            for (int i = 0; i < 3; i++)
            {
                int to = i;
                float w = (c.Wide - 24) / 3;
                ScreenKit.Btn(tabs, (i - 1) * (w + 4), 0, w - 4, 42, names[i], i == tab ? ScreenKit.Hex(Hue) : new Color(1, 1, 1, .10f), () => EstateApp(to), 18, 14);
            }
            if (tab == 0) Mine(c);
            else if (tab == 1) for (int i = 1; i < CareerState.Homes.Length; i++) HomeAd(c, (HomeKind)i);
            else for (int i = 0; i < CareerState.Firms.Length; i++) FirmAd(c, (FirmKind)i);
        }

        void Mine(Column c)
        {
            var home = CareerState.Homes[(int)S.Living];
            var top = c.Card(128, card);
            RoundPic.On(top, "i_ev", -c.Wide / 2 + 56, 8, 72, 72, 18);
            ScreenKit.Txt(top, "Oturduğun ev", 48, 36, c.Wide - 140, 24, 15, soft, TextAnchor.MiddleLeft);
            ScreenKit.Txt(top, home.Name, 48, 8, c.Wide - 140, 32, 23, Color.white, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(top, S.Living == HomeKind.Flat ? "Üçüncü kat, hiç kira istemez" : S.SnackReady ? "Dolapta bugünün yemeği duruyor" : "Bugünkü yemeği yedin", 48, -20, c.Wide - 140, 24, 15, soft, TextAnchor.MiddleLeft);
            // Başka evi varsa buradan taşınır.
            for (int i = 0; i < CareerState.Homes.Length; i++)
            {
                var k = (HomeKind)i;
                if (k == S.Living || !S.OwnsHome(k) || S.Living == HomeKind.Flat && k == HomeKind.Flat) continue;
                var row = c.Card(66, card);
                ScreenKit.Txt(row, CareerState.Homes[i].Name, -40, 0, c.Wide - 170, 28, 18, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Btn(row, c.Wide / 2 - 72, 0, 118, 44, "Taşın", ScreenKit.Hex("1F9A5A"), () =>
                {
                    S.MoveTo(k);
                    CareerMode.Save();
                    EstateApp();
                    Snack($"{CareerState.Homes[(int)k].Name} artık evin.");
                }, 17, 14);
            }
            if (S.OwnFirms.Count == 0)
            {
                var none = c.Card(96, card);
                ScreenKit.Txt(none, "Daha işyerin yok. Devren satılıklar İşyerleri sayfasında; anahtarı Perihan Hanım verir.", 0, 0, c.Wide - 40, 70, 16, soft, TextAnchor.MiddleLeft);
            }
            foreach (var f in S.OwnFirms)
            {
                var own = f;
                var spec = CareerState.Firms[f.kind];
                string wrong = CareerState.TroubleOf(f);
                var it = c.Card(wrong != null ? 208 : 172, card);
                float y = wrong != null ? 78 : 60;
                ScreenKit.Txt(it, spec.Name, 0, y, c.Wide - 36, 30, 21, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(it, ScreenKit.Cash(f.till), 0, y, c.Wide - 36, 30, 23, green, TextAnchor.MiddleRight, true);
                // Kasanın doluluğu.
                float full = Mathf.Clamp01((float)f.till / CareerState.TillLimit(f)), wide = c.Wide - 36;
                ScreenKit.Plate(it, 0, y - 26, wide, 8, new Color(1, 1, 1, .12f), 4);
                if (full > .02f) ScreenKit.Plate(it, -wide / 2 + wide * full / 2, y - 26, wide * full, 8, full >= 1 ? ScreenKit.Hex("E8B23A") : ScreenKit.Hex("1F9A5A"), 4);
                ScreenKit.Txt(it, full >= 1 ? "Kasa dolu, fazlası işlemiyor" : f.last > 0 ? $"Dün {ScreenKit.Cash(f.last)} kazandı" : "Yarın sabah ilk hesabı kapatır", 0, y - 48, c.Wide - 36, 24, 15, full >= 1 ? ScreenKit.Hex("F2B81C") : soft, TextAnchor.MiddleLeft);
                float at = y - 92;
                if (wrong != null)
                {
                    ScreenKit.Txt(it, wrong, 0, y - 76, c.Wide - 36, 24, 15, red, TextAnchor.MiddleLeft, true);
                    at -= 30;
                }
                float half = (c.Wide - 36) / 2;
                ScreenKit.Btn(it, -half / 2 - 4, at, half, 46, "Getirt (%10)", ScreenKit.Hex("1F9A5A"), () =>
                {
                    long got = S.CollectTill(own, true);
                    After($"{Lang.T(spec.Manager)}: {ScreenKit.Cash(got)}");
                }, 17, 14).Enabled = f.till > 0;
                if (wrong != null)
                    ScreenKit.Btn(it, half / 2 + 4, at, half, 46, $"Tamir {ScreenKit.Cash(CareerState.FixPrice(f))}", ScreenKit.Hex("C8502E"), () =>
                    {
                        if (S.FixFirm(own)) After("Arıza giderildi."); else Snack("Tamir parası çıkışmıyor.", true);
                    }, 17, 14);
                else Route(it, half / 2 + 4, at, half, spec.Spot);
            }

            void After(string text)
            {
                Runner.MoneyChanged();
                CareerMode.Save();
                EstateApp();
                Snack(text);
            }
        }

        void Route(Transform p, float x, float y, float w, RichCity.Place place)
        {
            var spot = RichCity.Spots[(int)place];
            ScreenKit.Btn(p, x, y, w, 46, "Yol tarifi", ScreenKit.Hex("2A7AE0"), () =>
            {
                CityMap.Aim(spot.Name, spot.X, spot.Z);
                Close();
                Runner.Ui.Toast($"Yol çizildi: {spot.Name}");
            }, 17, 14).Enabled = RichCity.Joined(S.Place);
        }

        // İlan kartı: fotoğraf, ad, not, fiyat; anahtar Perihan Hanım'dadır.
        Transform Ad(Column c, Texture2D shot, string name, string note, string price, Color tone, RichCity.Place place, string extra)
        {
            float photo = c.Wide * .44f, high = photo + 176;
            var it = c.Card(high, card);
            if (shot)
            {
                var pic = Art(it, shot, 0, high / 2 - photo / 2 - 8, c.Wide - 16, photo);
                pic.uvRect = new Rect(0, .17f, 1, .66f);
            }
            float y = high / 2 - photo - 32;
            ScreenKit.Txt(it, name, 0, y, c.Wide - 36, 30, 21, Color.white, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(it, price, 0, y, c.Wide - 36, 30, 21, tone, TextAnchor.MiddleRight, true);
            ScreenKit.Txt(it, note, 0, y - 36, c.Wide - 36, 42, 15, soft, TextAnchor.MiddleLeft);
            ScreenKit.Txt(it, extra, 0, y - 68, c.Wide - 36, 24, 15, green, TextAnchor.MiddleLeft);
            float half = (c.Wide - 36) / 2;
            Route(it, -half / 2 - 4, y - 110, half, place);
            var office = RichCity.Spots[(int)RichCity.Place.Estate];
            ScreenKit.Btn(it, half / 2 + 4, y - 110, half, 46, "Ofise git", ScreenKit.Hex("1F6A50"), () =>
            {
                CityMap.Aim(office.Name, office.X, office.Z);
                Close();
                Runner.Ui.Toast("Perihan Hanım ofiste, anahtarlar onda.");
            }, 17, 14).Enabled = RichCity.Joined(S.Place);
            return it;
        }

        void HomeAd(Column c, HomeKind k)
        {
            var spec = CareerState.Homes[(int)k];
            bool own = S.OwnsHome(k);
            Ad(c, EstateArt.Of(k, Runner), spec.Name, spec.Note, own ? "Senin" : ScreenKit.Cash(spec.Price), own || S.Money >= spec.Price ? green : red, spec.Spot, spec.Perks[2]);
        }

        void FirmAd(Column c, FirmKind k)
        {
            var spec = CareerState.Firms[(int)k];
            bool own = S.FirmOf(k) != null;
            Ad(c, EstateArt.Of(k, Runner), spec.Name, spec.Note, own ? "Senin" : ScreenKit.Cash(spec.Price), own || S.Money >= spec.Price ? green : red, spec.Spot, string.Format(Lang.T("Günde yaklaşık {0}"), ScreenKit.Cash(spec.Daily)));
        }
    }
}
