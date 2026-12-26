using System;
using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Mekânlarım: oyuncunun dükkânının telefondan yönetimi. Kurallar Venue'dedir; bu sayfalar yalnız gösterir ve sorar.
    internal sealed partial class Phone
    {
        const string VenueHue = "9A6420";
        static readonly Color brown = ScreenKit.Hex("3A2A1A"), leaf = ScreenKit.Hex("2FA84A"), dull = ScreenKit.Hex("3A4058"), wine = ScreenKit.Hex("8A2A34");

        static string Stars(float s) => s.ToString("0.0", ScreenKit.Turkish);

        // Beş yıldızlık puan çizgisi: boş yıldızların üstünde dolular soldan açılır.
        static void StarLine(Transform p, float stars, float x, float y, float size)
        {
            for (int i = 0; i < 5; i++)
            {
                float full = Mathf.Clamp01(stars - i);
                ScreenKit.Txt(p, "★", x + i * size * 1.02f, y, size * 1.3f, size * 1.4f, (int)size, Color.Lerp(new Color(1, 1, 1, .20f), amber, full));
            }
        }

        static void Thing(Transform p, Texture art, float x, float y, float size)
        {
            var pic = RoundPic.On(p, "w0", x, y, size, size, size * .22f);
            pic.Show(art);
        }

        internal void VenuesApp()
        {
            var all = S.Venues;
            var c = App("Mekânlarım", VenueHue, Home, note: all.Count == 0 ? "Henüz bir yerin yok" : $"{all.Count} mekân, toplam değeri {ScreenKit.Cash(S.VenueWorth)}");
            // Arkadaşın üstüne kayıtlı ortak mekânlar: işini sahibi yürütür, pay sabah yatar.
            if (TownLife.On)
                foreach (var shop in TownLife.Current.Shops)
                {
                    if (!TownLife.Current.Partner(shop)) continue;
                    var row = c.Card(86, card);
                    ScreenKit.Pic(row, "i_mekan", -c.Wide / 2 + 46, 0, 54, 54);
                    ScreenKit.Txt(row, Interface.ShopTitle(shop), 40, 16, c.Wide - 120, 30, 21, Color.white, TextAnchor.MiddleLeft, true);
                    ScreenKit.Txt(row, $"{TownLife.Current.NameOf(shop.owner)} işletiyor, payın 1/{shop.partners.Count + 1}", 40, -16, c.Wide - 120, 24, 16, green, TextAnchor.MiddleLeft);
                }
            foreach (var v in all)
            {
                var it = v;
                var row = c.Card(104, card, () => VenuePage(it, VenuesApp));
                ScreenKit.Pic(row, "i_mekan", -c.Wide / 2 + 46, 0, 62, 62);
                ScreenKit.Txt(row, v.Name, 40, 24, c.Wide - 120, 32, 21, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, v.D.open ? "Açık" : "Kapalı", -c.Wide / 2 + 128, -14, 80, 24, 16, v.D.open ? green : red, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, $"Puan {Stars(v.Stars)}  ·  Kasada {ScreenKit.Cash(v.D.till)}", 78, -14, c.Wide - 200, 24, 16, soft, TextAnchor.MiddleLeft);
            }
            if (S.VenueOf(VenueKind.Kahvehane) == null)
            {
                var plan = VenueSpec.All[(int)VenueKind.Kahvehane];
                var big = c.Card(226, ScreenKit.Hex("34225A"));
                ScreenKit.Rim(big, new Color(1, 1, 1, .16f), 18);
                ScreenKit.Pic(big, "i_mekan", 0, 66, 76, 76);
                ScreenKit.Txt(big, "Meydanda kahvehane", 0, 8, c.Wide - 40, 34, 24, Color.white, heavy: true);
                ScreenKit.Txt(big, $"Çınaraltı Meydanı'nda, {plan.Shops[0].Tables} masa. Turnuva, maç yayını, mutfak, bahçe ve teras. Bedeli {ScreenKit.Cash(plan.Price)}.", 0, -34, c.Wide - 40, 52, 16, soft);
                ScreenKit.Btn(big, 0, -82, c.Wide - 48, 44, "Haritada göster", ScreenKit.Hex("6A3AC8"), () => CityApp(4), 18, 16);
            }
            if (S.VenueOf(VenueKind.Kumarhane) == null && all.Count > 0)
            {
                var plan = VenueSpec.All[(int)VenueKind.Kumarhane];
                var big = c.Card(226, ScreenKit.Hex("4A2030"));
                ScreenKit.Rim(big, new Color(1, .84f, .55f, .4f), 18);
                ScreenKit.Pic(big, "i_mekan", 0, 66, 76, 76);
                ScreenKit.Txt(big, "Fener Burnu sarayı", 0, 8, c.Wide - 40, 34, 24, Color.white, heavy: true);
                ScreenKit.Txt(big, $"Denize uzanan burunda terk edilmiş saray. Kumar masaları, makineler, VIP salon ve sahne. Bedeli {ScreenKit.Cash(plan.Price)}.", 0, -34, c.Wide - 40, 52, 16, soft);
                ScreenKit.Btn(big, 0, -82, c.Wide - 48, 44, "Haritada göster", ScreenKit.Hex("B8892E"), () => CityApp(7), 18, 16);
            }
            if (S.VenueOf(VenueKind.Kiraathane) != null) return;
            var spec = VenueSpec.All[(int)VenueKind.Kiraathane];
            var top = c.Card(196, brown);
            ScreenKit.Pic(top, "i_mekan", 0, 48, 84, 84);
            ScreenKit.Txt(top, "Kendi kıraathaneni aç", 0, -14, c.Wide - 40, 34, 24, Color.white, heavy: true);
            ScreenKit.Txt(top, $"Sokağında üç dükkân devrediliyor. Bedeli {ScreenKit.Cash(spec.Price)}. SATILIK yazan kepenge gidip bak.", 0, -58, c.Wide - 40, 52, 17, soft);
            c.Title("Satılık dükkânlar");
            foreach (var shop in spec.Shops)
            {
                var row = c.Card(118, card);
                ScreenKit.Txt(row, shop.Name, 0, 36, c.Wide - 40, 30, 21, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, shop.Note, 0, 2, c.Wide - 40, 44, 16, soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(row, $"Haftalık {ScreenKit.Cash(shop.Rent + spec.Bills)}  ·  {shop.Tables} masa", 0, -38, c.Wide - 40, 26, 17, amber, TextAnchor.MiddleLeft, true);
            }
            c.Line(S.Money >= spec.Price ? "Paran yetiyor. Git, dükkânını seç." : $"Bir dükkân için {ScreenKit.Cash(spec.Price - S.Money)} daha lazım.", 40, 17, S.Money >= spec.Price ? green : soft, TextAnchor.MiddleCenter, true);
        }

        void VenuePage(Venue v, Action back)
        {
            if (v.IsHouse) { HousePage(v, back); return; }
            Action again = () => VenuePage(v, back);
            var d = v.D;
            var c = App(v.Name, VenueHue, back, note: v.Present ? "Şu an içeridesin" : v.RunsAlone ? "Sen yokken işçilerin bakıyor" : "İşçin olmadan sen yokken açılmaz");
            // Durum kartı.
            var top = c.Card(188, brown);
            ScreenKit.Rim(top, new Color(1, 1, 1, .16f), 18);
            var state = ScreenKit.Txt(top, "", -c.Wide / 4 + 8, 62, c.Wide / 2 - 30, 34, 25, Color.white, TextAnchor.MiddleLeft, true);
            StarLine(top, v.Stars, c.Wide / 2 - 128, 62, 24);
            var till = BigNumber.On(top, -c.Wide / 2 + 22, 10, 40, align: -1, room: c.Wide - 200);
            ScreenKit.Txt(top, "kasada", -c.Wide / 2 + 62, -22, 84, 22, 15, soft, TextAnchor.MiddleLeft);
            var crowd = ScreenKit.Txt(top, "", c.Wide / 4 + 6, 6, c.Wide / 2 - 40, 54, 17, Color.white, TextAnchor.MiddleRight);
            bool can = d.open || v.Present || v.RunsAlone;
            ScreenKit.Btn(top, -c.Wide / 4 + 4, -62, c.Wide / 2 - 24, 46, d.open ? "Dükkânı kapat" : "Dükkânı aç", d.open ? wine : can && !v.Sealed ? leaf : dull, () =>
            {
                if (!v.Flip(out var why)) { Snack(why, true); return; }
                Runner.Touched();
                again();
            }, 19, 16);
            ScreenKit.Btn(top, c.Wide / 4 - 4, -62, c.Wide / 2 - 24, 46, "Kasayı al", d.till > 0 ? ScreenKit.Hex("2A5FD0") : dull, () =>
            {
                if (d.till == 0) { Snack("Kasa boş.", true); return; }
                if (!v.Present && !v.HasJob(StaffJob.Manager)) { Snack("Parayı müdür yatırır. Müdürün yoksa sabah hesabına geçer.", true); return; }
                long got = v.EmptyTill();
                Spent();
                ScreenSound.Play("para");
                again();
                Snack($"{ScreenKit.Cash(got)} hesabına geçti.");
            }, 19, 16);
            tick = () =>
            {
                state.text = v.Sealed ? "Mühürlü" : d.open ? "Açık" : "Kapalı";
                state.color = d.open ? green : red;
                till.Value = ScreenKit.Cash(d.till);
                int n = 0, w = 0;
                foreach (var p in v.Parties) foreach (var g in p.Guests) { if (!p.Leaving) n++; if (g.Waits) w++; }
                crowd.text = !d.open && n == 0 ? $"Bugün {d.today.guests} müşteri\nCiro {ScreenKit.Cash(d.today.sales)}" : $"{n} müşteri, {w} bekliyor\nBugün ciro {ScreenKit.Cash(d.today.sales)}";
            };
            tick();

            // Dikkat isteyenler.
            void Alert(string title, string note, string verb, Action go)
            {
                var row = c.Card(94, ScreenKit.Hex("4A1E26"));
                ScreenKit.Rim(row, new Color(1, .5f, .45f, .5f), 18);
                ScreenKit.Txt(row, title, -48, 20, c.Wide - 150, 28, 19, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, note, -48, -14, c.Wide - 150, 40, 15, new Color(1, 1, 1, .8f), TextAnchor.MiddleLeft);
                if (verb != null) ScreenKit.Btn(row, c.Wide / 2 - 62, 0, 104, 46, verb, wine, go, 17, 15);
            }
            if (d.rentDue > 0) Alert(v.Sealed ? "Kepenk mühürlü" : "Kira gecikti", $"{ScreenKit.Cash(d.rentDue)} borç. {(v.Sealed ? "Ödeyince açılır." : "Haftaya da kalırsa kepenk iner.")}", "Öde", () => { if (v.PayRent()) { Spent(); again(); Snack("Kira ve faturalar ödendi."); } else Snack("Paran yetmiyor.", true); });
            if (v.Asking) Alert(v.Trouble == VenueTrouble.Tab ? $"{d.troubleWho} veresiye istiyor" : "Haraç istiyorlar", v.Trouble == VenueTrouble.Tab ? $"Hesap {ScreenKit.Cash(d.troubleSum)}, cüzdanı evdeymiş." : $"İki adam {ScreenKit.Cash(d.troubleSum)} istiyor.", "Cevapla", () => AnswerPage(v, again));
            if (v.Worried() is { } sad) Alert($"{sad.name} konuşmak istiyor", "Bir derdi var, dinlersen sana bağlanır.", "Dinle", () => CrewPage(v, sad, again));
            if (v.Troubled(VenueTrouble.Blackout) && !v.HasGear(VenueGear.Generator)) Alert("Elektrik kesik", "Tost, döner ve ekran çalışmıyor.", null, null);
            if (v.RaidComing) Alert("Polis geliyor!", v.D.denHidden ? "Masalar okey masası gibi duruyor." : "Masaları gizleyen kol merdivenin ağzında.", null, null);
            if (v.CupReady) Alert($"{Venue.CupRounds[v.Cup.round]} seni bekliyor", $"Rakibin {v.CupRival}. Bir masanın başına geçip otur.", "Tablo", () => CupPage(v, again));
            if (v.StarTonight >= 0 && !v.StarInside) Alert($"{VenueStars.All[v.StarTonight].Name} bu akşam gelebilir", $"En sevdiği şey {VenueMenu.All[VenueStars.All[v.StarTonight].Wish].Name.ToLower(ScreenKit.Turkish)}.", "Kim?", () => StarsPage(v, again));
            else if (v.Troubled(VenueTrouble.Fight)) Alert("İçeride kavga var", v.HasJob(StaffJob.Manager) ? "Müdür araya giriyor." : "Koş, araya gir!", null, null);
            int empty = 0, low = 0;
            for (int i = 0; i < VenueMenu.Count; i++) if (v.OnMenu(i)) { if (v.Held(i) == 0) empty++; else if (v.Held(i) < 20) low++; }
            if (empty > 0) Alert("Malın bitti", $"Menüdeki {empty} şeyden hiç kalmadı.", "Toptancı", () => StockPage(v, again));

            void Row(string glyph, string hue, string name, string note, Action open, Color? mark = null)
            {
                var row = c.Card(72, card, open, 8);
                var chip = ScreenKit.Plate(row, -c.Wide / 2 + 38, 0, 48, 48, ScreenKit.Hex(hue), 15, .25f);
                ScreenKit.Txt(chip.transform, glyph, 0, 0, 46, 46, 26, Color.white, heavy: true);
                ScreenKit.Txt(row, name, 24, 13, c.Wide - 130, 28, 19, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, note, 24, -14, c.Wide - 130, 24, 15, mark ?? soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(row, "›", c.Wide / 2 - 18, 1, 20, 34, 26, soft);
            }
            int way = 0;
            foreach (var s in d.supplies) way += s.count;
            Row("▤", "2A62D8", "Toptancı ve stok", way > 0 ? $"{way} parça yolda" : empty > 0 ? $"{empty} şey bitti" : low > 0 ? $"{low} şey azaldı" : "Depon dolu sayılır", () => StockPage(v, again), way > 0 ? green : empty > 0 ? red : low > 0 ? amber : null);
            if (d.kind == (int)VenueKind.Kahvehane)
            {
                Row("♛", "B8892E", "Turnuva", v.CupOn ? $"{Venue.CupRounds[v.Cup.round]} oynanıyor" : v.CupPlanned ? $"{Core.RoomRules.GameNames[v.Cup.game]}, {(v.Cup.day == S.Data.day ? "bu akşam" : "yarın")} 20:00" : "Duyur, salon dolsun", () => CupPage(v, again), v.CupPlanned ? green : null);
                Row("▶", "D0453A", "Maç yayını", MatchNote(v), () => MatchPage(v, again), v.Airing != null ? green : null);
                Row("★", "C8941A", "Ünlü müdavimler", v.StarInside ? $"{VenueStars.All[v.StarTonight].Name} içeride!" : v.StarTonight >= 0 ? $"Bu akşam {VenueStars.All[v.StarTonight].Name}" : $"{StarCount(v)} / {VenueStars.All.Length} imzalı fotoğraf", () => StarsPage(v, again), v.StarTonight >= 0 ? green : null);
                Row("♠", "5A1420", "Gizli kat", !v.HasDen ? "Kitaplığın arkasında bir merdiven boşluğu var" : v.DenShut ? "Mühürlü" : v.DenRuns ? $"{v.DenGuests} oyuncu, {v.DenServed} masa dönüyor" : v.D.denOn ? "Akşam sekizde açılır" : "Kapalı", () => DenPage(v, again), v.DenRuns ? green : v.DenShut ? red : null);
            }
            Row("➤", "C8501E", "Paket servis", PostNote(v), () => PostPage(v, again), LatePosts(v) > 0 ? red : null);
            Row("✤", "B0407A", "El emeği vitrini", !v.HasCase ? "Düzenle menüsünde, süslerin arasında" : v.D.today.crafts > 0 ? $"{v.CaseCount} paket var, bugün {v.D.today.crafts} satıldı" : v.CaseCount > 0 ? $"{v.CaseCount} paket var" : "Boş, çantandan mal koy", () =>
            {
                if (!v.HasCase) { Snack("Vitrini Düzenle menüsünden alıp dükkâna koy.", true); return; }
                if (!v.Present) { Snack("Mal koymak için dükkânın içinde olmalısın.", true); return; }
                Close(true);
                Runner.Ui.CasePage(v);
            }, v.HasCase && v.CaseCount == 0 ? amber : null);
            Row("₺", "2F9A4A", "Menü ve fiyatlar", PriceNote(v), () => MenuPage(v, again), v.PriceLevel > 1.25f ? red : null);
            Row("✉", "D89A1E", "Yorumlar", ReviewNote(v), () => ReviewsPage(v, again), v.FreshReviews > 0 ? amber : null);
            Row("☺", "C2557A", "İşçiler", d.staff.Count == 0 ? "Tek başınasın" : $"{d.staff.Count} / {v.MaxStaff} kişi, günlük {ScreenKit.Cash(v.DailyWages)}", () => StaffPage(v, again, false));
            Row("⚙", "5A6A8A", "Donanım ve büyütme", GearNote(v), () => GearPage(v, again));
            Row("✿", "7A4AE0", "Düzenle", v.Present ? "Eşya, renk, tabela, müzik" : "Dükkânın içindeyken açılır", () =>
            {
                if (!v.Present) { Snack("Düzenlemek için dükkânın içinde olmalısın.", true); return; }
                Close(true);
                Runner.Venues.Decorate();
            });
            if (CareerMode.InTown && !S.InWorld || v.Partners > 0) Row("⚭", "3A7AC8", "Ortaklar", ShareNote(v), () => SharesPage(v, again), v.Partners > 0 ? green : null);
            Row("✎", "B8641A", "Rapor ve veresiye", d.tabs.Count > 0 ? $"Defterde {d.tabs.Count} kişi var" : d.earned == 0 ? "Hesabı ilk sabah çıkar" : $"Bugüne dek {ScreenKit.Cash(d.earned)} kazandırdı", () => ReportPage(v, again));
        }

        // ---------- Ortaklar ----------

        static string ShareNote(Venue v) => v.Partners == 0 ? "Tek sahibi sensin" : "Ortağın " + string.Join(", ", v.D.partnerNames);

        void SharesPage(Venue v, Action back)
        {
            Action again = () => SharesPage(v, back);
            var c = App("Ortaklar", "3A7AC8", back, note: v.Name);
            var top = c.Card(150, brown);
            ScreenKit.Rim(top, new Color(1, 1, 1, .16f), 18);
            ScreenKit.Txt(top, $"Kazanç {v.Partners + 1} eşit pay", 0, 42, c.Wide - 40, 34, 24, Color.white, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(top, v.Partners == 0 ? "Hisse satınca bedeli hemen hesabına geçer, sonraki kazanç eşit bölünür." : "Paylar her sabah hesaplara yatar. Mekân ekside kaldıysa önce açık kapanır.", 0, 2, c.Wide - 40, 44, 16, soft, TextAnchor.MiddleLeft);
            ScreenKit.Txt(top, $"Bugüne dek ortaklara {ScreenKit.Cash(v.D.sharedOut)}  ·  ortak hesap {ScreenKit.Cash(v.D.common)}", 0, -44, c.Wide - 40, 26, 17, amber, TextAnchor.MiddleLeft, true);
            foreach (string who in v.D.partnerNames)
            {
                var row = c.Card(62, card);
                ScreenKit.Txt(row, who, 0, 0, c.Wide - 40, 30, 20, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, $"%{100 / (v.Partners + 1)}", 0, 0, c.Wide - 40, 30, 20, green, TextAnchor.MiddleRight, true);
            }
            if (!TownLife.On) return;
            var t = TownLife.Current;
            c.Title("Hisse sat");
            bool any = false;
            foreach (int m in t.Friends)
            {
                if (v.D.partners.Contains(m)) continue;
                any = true;
                int to = m;
                var row = c.Card(76, card);
                ScreenKit.Txt(row, t.NameOf(m), -60, 13, c.Wide - 170, 28, 20, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, $"Hisse bedeli {ScreenKit.Cash(v.SharePrice)}", -60, -14, c.Wide - 170, 24, 16, soft, TextAnchor.MiddleLeft);
                ScreenKit.Btn(row, c.Wide / 2 - 68, 0, 116, 48, "Teklif et", leaf, () => { bool ok = t.Sell(v, to, out var why); again(); Snack(ok ? "Teklifin gitti, cevabını bekle." : why, !ok); }, 18, 15);
            }
            if (!any) c.Line(v.Partners >= Town.Crew - 1 ? "Mekânın dört ortağı var, hisse kalmadı." : "Hisse alabilecek bir arkadaşın şu an mahallede değil.", 50, 17, soft, TextAnchor.MiddleCenter);
        }

        static string PriceNote(Venue v)
        {
            int p = Mathf.RoundToInt((v.PriceLevel - 1) * 100);
            return p > 3 ? $"Semte göre %{p} pahalısın" : p < -3 ? $"Semte göre %{-p} ucuzsun" : "Semtin alıştığı fiyatlar";
        }

        static string GearNote(Venue v)
        {
            int n = 0;
            for (int i = 0; i < VenueGear.All.Length; i++) if (VenueGear.For(i, v.D.kind) && v.HasGear(i)) n++;
            return $"{n} / {VenueGear.CountFor(v.D.kind)} donanım, {v.TableCount} / {v.MaxTables} masa";
        }

        // ---------- Olaylar ----------

        void AnswerPage(Venue v, Action back)
        {
            var c = App(v.Trouble == VenueTrouble.Tab ? "Veresiye" : "Koruma Parası", "8A2A34", back);
            var card1 = c.Card(150, card);
            ScreenKit.Txt(card1, v.Trouble == VenueTrouble.Tab ? $"“Hesap {ScreenKit.Cash(v.D.troubleSum)} tuttu ama cüzdanı evde unutmuşum. Deftere yazıver.”\n{v.D.troubleWho}" : $"“Güzel yer açmışsın. Bu ay {ScreenKit.Cash(v.D.troubleSum)} verirsen kimse dokunmaz.”", 0, 0, c.Wide - 40, 130, 20, Color.white, TextAnchor.MiddleLeft);
            void Say(string label, string hue, Action act) => ScreenKit.Btn(c.Empty(66), 0, 0, c.Wide, 60, label, ScreenKit.Hex(hue), () => { act(); Spent(); back(); }, 21, 18);
            if (v.Trouble == VenueTrouble.Tab)
            {
                Say("Deftere yaz", "2FA84A", () => v.AnswerTab(true));
                Say("Peşin öde de", "8A2A34", () => v.AnswerTab(false));
                c.Line("Çoğu getirir, beşte biri ortadan kaybolur. Vermezsen puanın biraz düşer.", 60, 16, soft, TextAnchor.MiddleCenter);
                return;
            }
            Say("Polisi ara", "2FA84A", () => v.AnswerRacket(2));
            Say("Kapıyı göster", "8A2A34", () => v.AnswerRacket(1));
            if (S.Money >= v.D.troubleSum) Say($"{ScreenKit.Cash(v.D.troubleSum)} ver", "5A4A3A", () => v.AnswerRacket(0));
        }

        // ---------- Stok ----------

        void StockPage(Venue v, Action back)
        {
            var cart = new int[VenueMenu.Count];
            float at = 1;
            Paint();

            void Paint()
            {
                var c = App("Toptancı", "2A62D8", back, 104, $"Kamyonet {Venue.SupplyMinutes} dakikada gelir, nakliye {ScreenKit.Cash(Venue.SupplyFee)}");
                long sum = 0;
                int count = 0;
                for (int i = 0; i < cart.Length; i++) if (cart[i] > 0) { sum += Venue.SupplyPrice(i, cart[i]); count += cart[i]; }
                var quick = c.Empty(50);
                ScreenKit.Btn(quick, -c.Wide / 4, 0, c.Wide / 2 - 8, 46, "Eksikleri tamamla", ScreenKit.Hex("3A5AA8"), () => { Fill(120); }, 18, 16);
                ScreenKit.Btn(quick, c.Wide / 4, 0, c.Wide / 2 - 8, 46, "Depoyu doldur", ScreenKit.Hex("3A5AA8"), () => { Fill(Venue.StockCap); }, 18, 16);
                c.Line($"{Venue.BulkFrom} ve üstü alınca %{Venue.BulkCut} indirim.", 26, 15, soft, TextAnchor.MiddleCenter);
                for (int i = 0; i < VenueMenu.Count; i++)
                {
                    if (!v.Unlocked(i)) continue;
                    int id = i;
                    var it = VenueMenu.All[i];
                    var row = c.Card(98, v.OnMenu(i) ? card : ScreenKit.Hex("161B2F"), null, 8);
                    Thing(row, VenueIcons.Item(i), -c.Wide / 2 + 42, 0, 66);
                    ScreenKit.Txt(row, it.Name, 4, 28, c.Wide - 170, 28, 20, Color.white, TextAnchor.MiddleLeft, true);
                    int left = v.D.stock[i], way = v.Coming(i);
                    ScreenKit.Txt(row, $"{left} adet" + (way > 0 ? $", {way} yolda" : ""), 4, 4, c.Wide - 170, 22, 16, left == 0 ? red : left < 20 ? amber : soft, TextAnchor.MiddleLeft);
                    // Depo çubuğu: elde olan, yolda gelen, sepetteki.
                    float w = c.Wide - 178, x0 = -c.Wide / 2 + 84;
                    void Bar(float from, float to, Color col) { if (to > from) ScreenKit.Plate(row, x0 + w * (from + to) / 2, -20, w * (to - from), 9, col, 4); }
                    Bar(0, 1, new Color(1, 1, 1, .10f));
                    float a = Mathf.Min(1, left / (float)Venue.StockCap), b = Mathf.Min(1, (left + way) / (float)Venue.StockCap), e = Mathf.Min(1, (left + way + cart[i]) / (float)Venue.StockCap);
                    Bar(0, a, left < 20 ? amber : ScreenKit.Hex("4A8AF0"));
                    Bar(a, b, green);
                    Bar(b, e, ScreenKit.Hex("FF9A4A"));
                    ScreenKit.Txt(row, $"tanesi {ScreenKit.Cash(it.Cost)}", 4, -37, c.Wide - 170, 18, 13, soft, TextAnchor.MiddleLeft);
                    ScreenKit.Btn(row, c.Wide / 2 - 34, 24, 52, 38, "+10", leaf, () => Add(id, 10), 17, 12);
                    if (cart[i] == 0) ScreenKit.Btn(row, c.Wide / 2 - 34, -22, 52, 38, "+50", leaf, () => Add(id, 50), 17, 12);
                    else ScreenKit.Btn(row, c.Wide / 2 - 34, -22, 52, 38, cart[i].ToString(), ScreenKit.Hex("C8701A"), () => { cart[id] = 0; Again(); }, 17, 12);
                }
                var foot = ScreenKit.Plate(page, 0, -H / 2 + 52, W, 104, ScreenKit.Hex("141930"), 0);
                ScreenKit.Txt(foot.transform, count == 0 ? "Sepet boş" : $"{count} parça", -W / 4 + 4, 18, W / 2 - 40, 26, 18, soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(foot.transform, ScreenKit.Cash(count == 0 ? 0 : sum + Venue.SupplyFee), -W / 4 + 4, -10, W / 2 - 40, 36, 27, S.Money >= sum + Venue.SupplyFee ? Color.white : red, TextAnchor.MiddleLeft, true);
                var go = ScreenKit.Btn(foot.transform, W / 4 - 6, 4, W / 2 - 30, 62, "Sipariş ver", leaf, () =>
                {
                    var list = new List<(int, int)>();
                    for (int i = 0; i < cart.Length; i++) if (cart[i] > 0) list.Add((i, cart[i]));
                    if (!v.Order(list, out var why)) { Snack(why, true); return; }
                    Array.Clear(cart, 0, cart.Length);
                    Spent();
                    ScreenSound.Play("para");
                    Again();
                    Snack($"Kamyonet yola çıktı, {Venue.SupplyMinutes} dakikaya orada.");
                }, 21, 18);
                go.Enabled = count > 0;
                c.Scroll.verticalNormalizedPosition = at;
                keep = c.Scroll;
            }
            void Again() { at = keep ? keep.verticalNormalizedPosition : 1; Paint(); }
            void Add(int id, int n) { cart[id] = Mathf.Min(cart[id] + n, Venue.StockCap - v.Held(id)); if (cart[id] <= 0) { cart[id] = 0; Snack("Depoda buna yer kalmadı.", true); return; } Again(); }
            void Fill(int target)
            {
                Array.Clear(cart, 0, cart.Length);
                foreach (var (item, count) in v.Shortage(target)) cart[item] = count;
                Again();
            }
        }
        ScrollRect keep;

        // ---------- Menü ----------

        void MenuPage(Venue v, Action back)
        {
            float at = 1;
            Paint();
            void Again() { at = keep ? keep.verticalNormalizedPosition : 1; Runner.Touched(); Paint(); }
            void Paint()
            {
                var c = App("Menü ve Fiyatlar", "2F9A4A", back, note: PriceNote(v));
                c.Line("Pahalı satarsan gelen azalır, puan düşer. Ucuz satarsan dolar taşar ama kâr erir.", 46, 15, soft, TextAnchor.MiddleCenter);
                var quick = c.Empty(48);
                void All(float k, string name, int col) => ScreenKit.Btn(quick, (col - 1) * c.Wide / 3, 0, c.Wide / 3 - 8, 44, name, ScreenKit.Hex("2A5A3A"), () => { for (int i = 0; i < VenueMenu.Count; i++) v.SetPrice(i, Round(VenueMenu.All[i].Price * k)); Again(); }, 17, 15);
                All(.85f, "Ucuz", 0); All(1, "Semt fiyatı", 1); All(1.2f, "Pahalı", 2);
                for (int i = 0; i < VenueMenu.Count; i++)
                {
                    if (!v.Sells(i)) continue;
                    int id = i;
                    var it = VenueMenu.All[i];
                    bool open = v.Unlocked(i), on = v.OnMenu(i);
                    var row = c.Card(96, on ? card : ScreenKit.Hex("161B2F"), null, 8);
                    Thing(row, VenueIcons.Item(i), -c.Wide / 2 + 42, 0, 66);
                    ScreenKit.Txt(row, it.Name, 4, 26, c.Wide - 170, 28, 20, open ? Color.white : soft, TextAnchor.MiddleLeft, true);
                    if (!open)
                    {
                        ScreenKit.Txt(row, $"{VenueGear.All[it.Gear].Name} ister", 4, -4, c.Wide - 170, 24, 16, soft, TextAnchor.MiddleLeft);
                        ScreenKit.Btn(row, c.Wide / 2 - 54, 0, 88, 42, "Al", ScreenKit.Hex("5A6A8A"), () => GearPage(v, () => MenuPage(v, back)), 17, 14);
                        continue;
                    }
                    int price = v.D.price[i], step = it.Price >= 100 ? 10 : 5;
                    float k = price / (float)it.Price;
                    ScreenKit.Txt(row, $"Maliyet {ScreenKit.Cash(it.Cost)}  ·  semtte {ScreenKit.Cash(it.Price)}", 4, 0, c.Wide - 170, 22, 14, soft, TextAnchor.MiddleLeft);
                    ScreenKit.Btn(row, -c.Wide / 2 + 105, -28, 42, 34, "−", ScreenKit.Hex("2A3354"), () => { v.SetPrice(id, price - step); Again(); }, 22, 12);
                    ScreenKit.Txt(row, ScreenKit.Cash(price), -c.Wide / 2 + 170, -28, 80, 32, 21, k > 1.3f ? red : k > 1.05f ? amber : k < .95f ? green : Color.white, heavy: true);
                    ScreenKit.Btn(row, -c.Wide / 2 + 235, -28, 42, 34, "+", ScreenKit.Hex("2A3354"), () => { v.SetPrice(id, price + step); Again(); }, 22, 12);
                    ScreenKit.Btn(row, c.Wide / 2 - 54, 0, 88, 42, on ? "Satılıyor" : "Kapalı", on ? leaf : dull, () => { v.Offer(id, !on); Again(); }, 16, 14);
                }
                c.Scroll.verticalNormalizedPosition = at;
                keep = c.Scroll;
            }
        }
        static int Round(float price) => Mathf.RoundToInt(price / 5) * 5;

        // ---------- İşçiler ----------

        void StaffPage(Venue v, Action back, bool seek)
        {
            var c = App("İşçiler", "C2557A", back, note: $"{v.D.staff.Count} / {v.MaxStaff} kişi, günlük {ScreenKit.Cash(v.DailyWages)}");
            var tabs = c.Empty(48);
            ScreenKit.Btn(tabs, -c.Wide / 4, 0, c.Wide / 2 - 6, 42, "Kadron", seek ? card : ScreenKit.Hex("C2557A"), () => StaffPage(v, back, false), 18, 16);
            ScreenKit.Btn(tabs, c.Wide / 4, 0, c.Wide / 2 - 6, 42, "İş arayanlar", seek ? ScreenKit.Hex("C2557A") : card, () => StaffPage(v, back, true), 18, 16);
            if (!v.RunsAlone) c.Line(v.IsHouse ? "Sen yokken salonun dönmesi için en az bir krupiye ve bir veznedar gerekir." : "Sen yokken dükkânın dönmesi için en az bir ocakçı ve bir garson gerekir.", 46, 16, amber, TextAnchor.MiddleCenter);
            void Person(WorkerData w, bool hired)
            {
                int level = VenueStaff.LevelOf(w.work);
                bool away = hired && w.backDay > S.Data.day, sad = hired && w.trouble >= 0;
                var row = c.Card(hired ? sad ? 190 : 176 : 146, card);
                if (hired)
                {
                    // Alt satır: bağlılık ve varsa derdi.
                    Bond(row, w, sad ? -54 : -30, sad ? -70 : -72, c.Wide - (sad ? 140 : 90));
                    if (sad) ScreenKit.Btn(row, c.Wide / 2 - 58, -70, 96, 32, "Dinle", ScreenKit.Hex("B8641A"), () => CrewPage(v, w, () => StaffPage(v, back, false)), 16, 12);
                    row = ScreenKit.Node(row, 0, sad ? 22 : 15, c.Wide, 146, "Üst");
                }
                Face(row, w.name, Hue(VenueStaff.JobNames[w.job]), -c.Wide / 2 + 46, 28, 60);
                ScreenKit.Txt(row, w.name, 38, 48, c.Wide - 130, 30, 21, Color.white, TextAnchor.MiddleLeft, true);
                if (away || sad) ScreenKit.Txt(row, away ? w.backDay - S.Data.day == 1 ? "yarın dönüyor" : $"izinli, {w.backDay - S.Data.day} gün" : "derdi var", c.Wide / 2 - 86, 21, 140, 24, 15, amber, TextAnchor.MiddleRight);
                ScreenKit.Txt(row, hired ? $"{VenueStaff.JobNames[w.job]}, {VenueStaff.LevelNames[level].ToLower(ScreenKit.Turkish)}" : VenueStaff.JobNames[w.job], 38, 21, c.Wide - 130, 24, 17, amber, TextAnchor.MiddleLeft, true);
                void Skill(string name, int n, float x)
                {
                    ScreenKit.Txt(row, name, x, -10, 74, 22, 15, soft, TextAnchor.MiddleLeft);
                    for (int i = 0; i < VenueStaff.MaxSkill; i++) ScreenKit.Plate(row, x + 44 + i * 15, -10, 11, 11, i < n ? green : new Color(1, 1, 1, .15f), 5);
                }
                Skill("Hız", w.speed, -c.Wide / 2 + 56);
                Skill("Güler yüz", w.smile, 34);
                ScreenKit.Txt(row, $"Günlük {ScreenKit.Cash(w.wage)}", -c.Wide / 4 + 12, -48, c.Wide / 2 - 16, 28, 18, Color.white, TextAnchor.MiddleLeft, true);
                if (hired)
                {
                    if (level + 1 < VenueStaff.LevelWork.Length)
                    {
                        float from = VenueStaff.LevelWork[level], part = (w.work - from) / (VenueStaff.LevelWork[level + 1] - from);
                        ScreenKit.Plate(row, 24, -48, 84, 7, new Color(1, 1, 1, .15f), 3);
                        if (part > .02f) ScreenKit.Plate(row, 24 - 42 * (1 - part), -48, 84 * part, 7, amber, 3);
                    }
                    ScreenKit.Btn(row, c.Wide / 2 - 58, -46, 96, 40, "Çıkar", wine, () => { v.Fire(w); Runner.Touched(); StaffPage(v, back, false); Snack($"{w.name} işten ayrıldı."); }, 17, 14);
                }
                else ScreenKit.Btn(row, c.Wide / 2 - 58, -46, 96, 40, "İşe al", leaf, () =>
                {
                    if (!v.Hire(w, out var why)) { Snack(why, true); return; }
                    Runner.Touched();
                    ScreenSound.Play("kazan0", .5f);
                    StaffPage(v, back, false);
                    Snack($"{w.name} işe başladı. Yevmiyesi yarın sabahtan itibaren.");
                }, 17, 14);
            }
            if (!seek)
            {
                foreach (var w in v.D.staff) Person(w, true);
                if (v.D.staff.Count == 0) c.Line(v.IsHouse ? "Kimse çalışmıyor. Krupiyesiz masalar boş kalır." : "Kimse çalışmıyor. Çayı da sen demliyorsun, tepsiyi de sen taşıyorsun.", 60, 17, soft, TextAnchor.MiddleCenter);
                c.Title("Kim ne iş yapar");
                foreach (var job in VenueStaff.JobsAt(v))
                {
                    int i = (int)job;
                    var row = c.Card(58, ScreenKit.Hex("161B2F"), null, 6);
                    ScreenKit.Txt(row, VenueStaff.JobNames[i], 0, 12, c.Wide - 36, 24, 17, v.HasJob((StaffJob)i) ? green : Color.white, TextAnchor.MiddleLeft, true);
                    ScreenKit.Txt(row, VenueStaff.NoteFor(job, v), 0, -12, c.Wide - 36, 22, 15, soft, TextAnchor.MiddleLeft);
                }
                return;
            }
            foreach (var w in v.Seekers()) Person(w, false);
            c.Line("Her sabah yeni insanlar iş arar.", 40, 16, soft, TextAnchor.MiddleCenter);
        }

        // ---------- Donanım ve büyütme ----------

        void GearPage(Venue v, Action back)
        {
            var c = App("Donanım ve Büyütme", "5A6A8A", back, note: $"Hesabında {ScreenKit.Cash(S.Money)}");
            void Good(string name, string note, long price, bool own, Func<string> buy)
            {
                var row = c.Card(104, card);
                ScreenKit.Txt(row, name, -46, 28, c.Wide - 130, 30, 20, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, note, -46, -4, c.Wide - 130, 40, 15, soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(row, own ? "Senin" : ScreenKit.Cash(price), -46, -36, c.Wide - 130, 26, 18, own ? green : S.Money >= price ? amber : red, TextAnchor.MiddleLeft, true);
                if (own) { ScreenKit.Txt(row, "✓", c.Wide / 2 - 48, 0, 60, 50, 34, green, heavy: true); return; }
                ScreenKit.Btn(row, c.Wide / 2 - 58, 0, 94, 48, "Al", S.Money >= price ? leaf : dull, () =>
                {
                    string why = buy();
                    if (why != null) { Snack(why, true); return; }
                    Spent();
                    ScreenSound.Play("para");
                    Runner.Venues.Rebuilt(v);
                    GearPage(v, back);
                    Snack(name + " yerine kuruldu.");
                }, 19, 16);
            }
            c.Title("Büyüt");
            for (int i = 0; i < v.Spec.Grow.Length; i++)
            {
                int id = i;
                var g = v.Spec.Grow[i];
                Good(g.name, g.note, g.price, v.Grown(i), () => v.Grow(id, out var why) ? null : why);
            }
            c.Title("Donanım");
            for (int i = 0; i < VenueGear.All.Length; i++)
            {
                if (!VenueGear.For(i, v.D.kind)) continue;
                int id = i;
                var g = VenueGear.All[i];
                Good(g.Name, g.Note, g.Price, v.HasGear(i), () => v.BuyGear(id, out var why) ? null : why);
            }
        }

        // ---------- Rapor ----------

        void ReportPage(Venue v, Action back)
        {
            var c = App("Rapor", "B8641A", back, note: $"Bugüne dek {ScreenKit.Cash(v.D.earned)} kazandırdı");
            void Book(string title, DayBook b, bool wages)
            {
                c.Title(title);
                int lines = 6 + (b.fines > 0 ? 1 : 0) + (b.den != 0 ? 1 : 0);
                var row = c.Card(34 + lines * 28, card);
                float y = (lines - 1) * 14 + 5;
                void Line(string name, string value, Color col, bool heavy = false)
                {
                    ScreenKit.Txt(row, name, -c.Wide / 4 + 14, y, c.Wide / 2 - 12, 26, 18, heavy ? Color.white : soft, TextAnchor.MiddleLeft, heavy);
                    ScreenKit.Txt(row, value, c.Wide / 4 - 14, y, c.Wide / 2 - 12, 26, 18, col, TextAnchor.MiddleRight, true);
                    y -= 28;
                }
                Line("Müşteri", $"{b.guests}" + (b.lost > 0 ? $", {b.lost} kişi küstü" : ""), b.lost > 0 ? amber : Color.white);
                Line("Çıkan sipariş", b.served.ToString(), Color.white);
                Line("Ciro", ScreenKit.Cash(b.sales), green);
                if (b.den != 0) Line("Gizli kat", (b.den < 0 ? "-" : "+") + ScreenKit.Cash(Math.Abs(b.den)), b.den < 0 ? red : green);
                string Out(long n) => n == 0 ? ScreenKit.Cash(0) : "-" + ScreenKit.Cash(n);
                Line("Mal", Out(b.spent), Color.white);
                Line("Yevmiye", wages ? Out(b.wages) : "sabah kesilir", Color.white);
                if (b.fines > 0) Line("Ceza ve haraç", "-" + ScreenKit.Cash(b.fines), red);
                long net = b.sales + b.den - b.spent - b.wages - b.fines;
                y -= 10;
                ScreenKit.Plate(row, 0, y + 19, c.Wide - 40, 1.5f, new Color(1, 1, 1, .2f), 0);
                Line("Kalan", (net < 0 ? "-" : net > 0 ? "+" : "") + ScreenKit.Cash(Math.Abs(net)), net < 0 ? red : green, true);
                foreach (var n in b.notes) c.Line(n, 24 + 22 * (n.Length / 46), 16, soft);
            }
            Book("Bugün", v.D.today, false);
            Book("Dün", v.D.last, true);
            c.Title("Veresiye defteri");
            foreach (var t in v.D.tabs)
            {
                var row = c.Card(58, ScreenKit.Hex("161B2F"), null, 6);
                Face(row, t.who, Hue(t.who), -c.Wide / 2 + 34, 0, 40);
                int left = t.due - S.Data.day;
                ScreenKit.Txt(row, t.who, 0, 11, c.Wide - 140, 24, 18, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, left <= 0 ? "Bugün getirecekti" : $"{left} güne getirir", 0, -12, c.Wide - 140, 20, 14, soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(row, ScreenKit.Cash(t.amount), c.Wide / 2 - 62, 0, 100, 28, 19, amber, TextAnchor.MiddleRight, true);
            }
            if (v.D.tabs.Count == 0) c.Line("Kimsenin borcu yok.", 34, 17, soft, TextAnchor.MiddleCenter);
            c.Line($"Haftalık kira ve faturalar {ScreenKit.Cash(v.Shop.Rent + v.Spec.Bills)}, pazartesi sabahı kesilir. Mekânın değeri {ScreenKit.Cash(v.Worth)}.", 50, 16, soft, TextAnchor.MiddleCenter);
        }
    }
}
