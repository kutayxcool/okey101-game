using System;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Mekânlarım'ın kumarhane sayfaları: oranlar, sahne, hatırlı misafirler, rakip, ruhsat ve gecenin raporu.
    internal sealed partial class Phone
    {
        static readonly Color rose = ScreenKit.Hex("4A2030"), glow = ScreenKit.Hex("FFD98A");

        static string Signed(long n) => (n < 0 ? "-" : n > 0 ? "+" : "") + ScreenKit.Cash(Math.Abs(n));
        static string Percent(int perMille) => "%" + (perMille / 10f).ToString("0.0", ScreenKit.Turkish);

        void HousePage(Venue v, Action back)
        {
            Action again = () => HousePage(v, back);
            var (d, h) = (v.D, v.H);
            var c = App(v.Name, "8A5A2A", back, note: v.Present ? "Şu an içeridesin" : v.RunsAlone ? "Sen yokken kadron bakıyor" : "Krupiye ve veznedar olmadan sen yokken açılmaz");
            var top = c.Card(204, rose);
            ScreenKit.Rim(top, new Color(1, .84f, .55f, .4f), 18);
            var state = ScreenKit.Txt(top, "", -c.Wide / 4 + 8, 70, c.Wide / 2 - 30, 34, 25, Color.white, TextAnchor.MiddleLeft, true);
            StarLine(top, v.Stars, c.Wide / 2 - 128, 70, 24);
            var till = BigNumber.On(top, -c.Wide / 2 + 22, 24, 40, align: -1, room: c.Wide - 190);
            var today = ScreenKit.Txt(top, "", -c.Wide / 4 + 8, -14, c.Wide / 2 - 30, 24, 16, soft, TextAnchor.MiddleLeft);
            var crowd = ScreenKit.Txt(top, "", c.Wide / 4 + 6, 10, c.Wide / 2 - 40, 78, 17, Color.white, TextAnchor.MiddleRight);
            bool can = d.open || v.Present || v.RunsAlone;
            ScreenKit.Btn(top, -c.Wide / 4 + 4, -68, c.Wide / 2 - 24, 46, d.open ? "Salonu kapat" : "Salonu aç", d.open ? wine : can && !v.Sealed && !v.ShutToday ? leaf : dull, () =>
            {
                if (!v.Flip(out var why)) { Snack(why, true); return; }
                Runner.Touched();
                again();
            }, 19, 16);
            ScreenKit.Btn(top, c.Wide / 4 - 4, -68, c.Wide / 2 - 24, 46, "Vezneyi al", d.till > 0 ? ScreenKit.Hex("2A5FD0") : dull, () =>
            {
                if (d.till == 0) { Snack("Vezne boş.", true); return; }
                if (!v.Present && !v.HasJob(StaffJob.Manager)) { Snack("Parayı müdür yatırır. Müdürün yoksa sabah hesabına geçer.", true); return; }
                long got = v.EmptyTill();
                Spent();
                ScreenSound.Play("para");
                again();
                Snack($"{ScreenKit.Cash(got)} hesabına geçti.");
            }, 19, 16);
            var changed = Watch(() => (d.open, v.CheatNoticed, v.VipSays != null, v.VipInside, v.Audited, v.RobberyComing || v.Robbed, h.broken, v.ShowOn), again);
            tick = () =>
            {
                state.text = v.ShutToday || v.Sealed ? "Mühürlü" : d.open ? "Açık" : "Kapalı";
                state.color = d.open ? green : red;
                till.Value = ScreenKit.Cash(d.till);
                today.text = $"veznede  ·  bugün {Signed(v.HouseToday)}";
                crowd.text = $"{v.Guests} misafir\n{v.ServedTables} / {v.GameTables} masa\n{v.WorkingMachines} makine";
                changed();
            };
            tick();

            void Alert(string title, string note, string verb, Action go, bool bad = true)
            {
                var row = c.Card(94, ScreenKit.Hex(bad ? "4A1E26" : "4A3410"));
                ScreenKit.Rim(row, bad ? new Color(1, .5f, .45f, .5f) : new Color(1, .84f, .4f, .5f), 18);
                ScreenKit.Txt(row, title, -48, 20, c.Wide - 150, 28, 19, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, note, -48, -14, c.Wide - 150, 40, 15, new Color(1, 1, 1, .8f), TextAnchor.MiddleLeft);
                if (verb != null) ScreenKit.Btn(row, c.Wide / 2 - 62, 0, 104, 46, verb, bad ? wine : ScreenKit.Hex("A87A20"), go, 17, 15);
            }
            void Try(Func<string> act, string done)
            {
                string why = act();
                if (why != null) { Snack(why, true); return; }
                Spent();
                ScreenSound.Play("para");
                again();
                Snack(done);
            }
            if (S.FinaleReady) Alert("Üç mekân da senin!", "Sahilde büyük bir kutlama seni bekliyor.", "Kutla", () => { Close(true); Runner.Finale(); }, false);
            if (d.rentDue > 0) Alert("Faturalar gecikti", $"{ScreenKit.Cash(d.rentDue)} borç var.", "Öde", () => Try(() => v.PayRent() ? null : "Paran yetmiyor.", "Borç kapandı."));
            if (v.Robbed || v.RobberyComing) Alert(v.Robbed ? "Soygun!" : "Kapıda şüpheli bir araç var", v.Present ? "Veznede kasayı kilitle, tezgâhın altındaki alarma bas." : "Güvenliğin uğraşıyor.", null, null);
            if (v.CheatNoticed) Alert("Kameraman hileci sezdi", v.Present ? "Kamera odasına git, ellerine bak." : "Salona gelirsen yakalayabilirsin.", null, null);
            if (v.LuredDealer is { } lured) Alert($"{lured.name} gitmek istiyor", $"{Venue.RivalName} daha çok veriyor. Yevmiyesini {ScreenKit.Cash(Venue.KeepWage(lured))} yaparsan kalır.", "Zam yap", () => Try(() => v.KeepDealer() ? null : "Artık geç.", $"{lured.name} seninle kalıyor."));
            if (h.broken > 0) Alert($"{h.broken} makine bozuk", $"Tamiri {ScreenKit.Cash(h.broken * Venue.RepairPrice)}.", "Tamir", () => Try(() => v.Repair(out var why) ? null : why, "Makineler yeniden çalışıyor."));
            if (!v.Licensed || v.LicenceLeft <= 2) Alert(v.Licensed ? $"Ruhsat {v.LicenceLeft} gün sonra bitiyor" : "Ruhsatın süresi doldu", v.Licensed ? "Bitmeden yenilemek iyi olur." : "Denetçi gelirse ceza yazar.", "Yenile", () => LicencePage(v, again), !v.Licensed);
            if (v.Audited) Alert("Denetçi salonda", "Neye baktığını gör, eksiği kapat.", "Liste", () => LicencePage(v, again), false);
            if (v.Worried() is { } sad) Alert($"{sad.name} konuşmak istiyor", "Bir derdi var, dinlersen sana bağlanır.", "Dinle", () => CrewPage(v, sad, again), false);
            if (v.VipSays != null) Alert($"{v.Vip.Name} bir şey istiyor", $"“{v.VipSays}”", "İlgilen", () => VipPage(v, again), false);
            if (v.CanBuyRival) Alert($"{Venue.RivalName} pes etti", $"Anahtarlar {ScreenKit.Cash(Venue.RivalPrice)}.", "Bak", () => RivalPage(v, again), false);

            void Row(string glyph, string hue, string name, string note, Action open, Color? mark = null)
            {
                var row = c.Card(72, card, open, 8);
                var chip = ScreenKit.Plate(row, -c.Wide / 2 + 38, 0, 48, 48, ScreenKit.Hex(hue), 15, .25f);
                ScreenKit.Txt(chip.transform, glyph, 0, 0, 46, 46, 26, Color.white, heavy: true);
                ScreenKit.Txt(row, name, 24, 13, c.Wide - 130, 28, 19, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, note, 24, -14, c.Wide - 130, 24, 15, mark ?? soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(row, "›", c.Wide / 2 - 18, 1, 20, 34, 26, soft);
            }
            Row("%", "2F7A9A", "Oranlar ve bahis boyu", $"Masa {Percent(h.edge)}, makine {Percent(h.slotEdge)}. Namın: {v.TrustName.ToLower(ScreenKit.Turkish)}", () => OddsPage(v, again), h.trust < 42 ? red : h.trust < 60 ? amber : null);
            Row("♫", "A02A5A", "Sahne", !v.HasStage ? "Büyük sahne henüz yapılmadı" : v.ShowOn ? $"Sahnede {HouseAct.All[h.act].Name}" : v.ShowBooked ? $"Bu akşam 21:00 {HouseAct.All[h.act].Name}" : "Bu akşam sahne boş", () => StagePage(v, again), v.ShowOn ? green : null);
            Row("♛", "B8892E", "Hatırlı misafirler", !v.Grown(Venue.VipGrow) ? "Önce VIP salon gerekir" : v.VipInside ? $"{v.Vip.Name} içeride" : v.Vip != null ? $"Bu akşam {v.Vip.Name}" : $"{Bits(h.vipSeen)} / {HouseVip.All.Length} misafir mutlu ayrıldı", () => VipPage(v, again), v.Vip != null ? glow : null);
            Row("♠", "2A2A3A", "Rakip ve tanıtım", h.bought ? $"{Venue.RivalName} artık senin" : $"{Venue.RivalName} sahilin %{h.rival:0} payını tutuyor", () => RivalPage(v, again), h.bought ? green : h.rival > 60 ? red : null);
            Row("§", "3A6A4A", "Ruhsat ve denetim", v.Licensed ? $"{v.LicenceLeft} gün geçerli" + (h.stars > 0 ? $", {h.stars} altın yıldız" : "") : "Süresi dolmuş", () => LicencePage(v, again), v.Licensed ? null : red);
            Row("◉", "7A3A8A", "Çip, kart ve logo", StyleNote(v), () => StylePage(v, again), v.Branded ? null : amber);
            Row("✉", "D89A1E", "Yorumlar", ReviewNote(v), () => ReviewsPage(v, again), v.FreshReviews > 0 ? amber : null);
            Row("☺", "C2557A", "İşçiler", d.staff.Count == 0 ? "Kimse çalışmıyor" : $"{d.staff.Count} / {v.MaxStaff} kişi, günlük {ScreenKit.Cash(v.DailyWages)}", () => StaffPage(v, again, false), !v.HasJob(StaffJob.Dealer) ? red : null);
            Row("⚙", "5A6A8A", "Donanım ve büyütme", $"{Gears(v)} / {VenueGear.CountFor(d.kind)} donanım, {v.GameTables} / {v.MaxGameTables} masa, {v.Machines} / {v.MaxMachines} makine", () => GearPage(v, again));
            Row("✿", "7A4AE0", "Düzenle", v.Present ? "Eşya, renk, tabela, müzik" : "Salonun içindeyken açılır", () =>
            {
                if (!v.Present) { Snack("Düzenlemek için salonun içinde olmalısın.", true); return; }
                Close(true);
                Runner.Venues.Decorate();
            });
            if (CareerMode.InTown && !S.InWorld || v.Partners > 0) Row("⚭", "3A7AC8", "Ortaklar", ShareNote(v), () => SharesPage(v, again), v.Partners > 0 ? green : null);
            Row("✎", "B8641A", "Rapor", d.earned == 0 ? "Hesabı ilk sabah çıkar" : $"Bugüne dek {ScreenKit.Cash(d.earned)} kazandırdı", () => HouseReport(v, again));
        }

        static int Bits(int n) { int k = 0; while (n != 0) { k += n & 1; n >>= 1; } return k; }
        static int Gears(Venue v) { int n = 0; for (int i = 0; i < VenueGear.All.Length; i++) if (VenueGear.For(i, v.D.kind) && v.HasGear(i)) n++; return n; }

        // ---------- Oranlar ----------

        void OddsPage(Venue v, Action back)
        {
            Action again = () => OddsPage(v, back);
            var h = v.H;
            var c = App("Oranlar", "2F7A9A", back, note: "Salonun payı ne kadar küçükse namın o kadar büyür");
            // Nam ibresi: şimdiki yer ve bu oranlarla varılacak yer.
            var fame = c.Card(132, card);
            ScreenKit.Txt(fame, "Cömertlik namın", -c.Wide / 4 + 12, 42, c.Wide / 2 - 20, 26, 18, Color.white, TextAnchor.MiddleLeft, true);
            var name = ScreenKit.Txt(fame, "", c.Wide / 4 - 12, 42, c.Wide / 2 - 20, 26, 18, amber, TextAnchor.MiddleRight, true);
            float full = c.Wide - 40;
            foreach (var (from, to, hue) in new[] { (0f, .2f, "B83A3A"), (.2f, .42f, "C8803A"), (.42f, .66f, "B8A83A"), (.66f, .86f, "5AA84A"), (.86f, 1f, "2FA88A") })
                ScreenKit.Plate(fame, -full / 2 + full * (from + to) / 2, 8, full * (to - from) - 3, 14, ScreenKit.Hex(hue), 4);
            var pin = ScreenKit.Plate(fame, 0, 8, 10, 30, Color.white, 5).rectTransform;
            var aim = ScreenKit.Txt(fame, "▲", 0, -12, 30, 20, 14, soft).rectTransform;
            var says = ScreenKit.Txt(fame, "", 0, -40, c.Wide - 36, 26, 15, soft);

            void Edge(string title, string note, int min, int max, int legal, Func<int> read, Action<int> write)
            {
                var box = c.Card(156, card);
                ScreenKit.Txt(box, title, -c.Wide / 4 + 12, 54, c.Wide / 2 - 20, 28, 20, Color.white, TextAnchor.MiddleLeft, true);
                var big = ScreenKit.Txt(box, "", c.Wide / 4 - 12, 52, c.Wide / 2 - 20, 38, 29, glow, TextAnchor.MiddleRight, true);
                ScreenKit.Txt(box, note, 0, 24, c.Wide - 40, 24, 15, soft, TextAnchor.MiddleLeft);
                float w = c.Wide - 150;
                var track = ScreenKit.Plate(box, 0, -14, w, 44, new Color(1, 1, 1, .001f), 0);
                track.raycastTarget = true;
                ScreenKit.Plate(track.transform, 0, 0, w, 12, new Color(1, 1, 1, .14f), 6);
                float At(int n) => -w / 2 + w * (n - min) / (max - min);
                var fill = ScreenKit.Plate(track.transform, 0, 0, 12, 12, green, 6);
                ScreenKit.Plate(track.transform, At(legal), 0, 3, 26, red, 1);
                ScreenKit.Txt(track.transform, "yasal sınır", At(legal), -26, 110, 20, 13, red);
                var knob = ScreenKit.Plate(track.transform, 0, 0, 30, 30, Color.white, 15);
                void Paint()
                {
                    int n = read();
                    big.text = Percent(n);
                    float x = At(n), wide = Mathf.Max(12, x + w / 2);
                    knob.rectTransform.anchoredPosition = new Vector2(x, 0);
                    fill.rectTransform.sizeDelta = new Vector2(wide, 12);
                    fill.rectTransform.anchoredPosition = new Vector2(-w / 2 + wide / 2, 0);
                    fill.color = n > legal ? red : n > legal * .7f ? amber : green;
                    big.color = n > legal ? red : glow;
                }
                void Set(int n) { write(n); Runner.Touched(); Paint(); Name(); }
                track.gameObject.AddComponent<DragBar>().Moved = p => Set(Mathf.RoundToInt((min + (max - min) * Mathf.Clamp01(p.x / w + .5f)) / 5) * 5);
                ScreenKit.Btn(box, -c.Wide / 2 + 38, -14, 46, 44, "−", ScreenKit.Hex("2A3354"), () => Set(read() - 5), 26, 14);
                ScreenKit.Btn(box, c.Wide / 2 - 38, -14, 46, 44, "+", ScreenKit.Hex("2A3354"), () => Set(read() + 5), 26, 14);
                Paint();
            }
            void Name()
            {
                name.text = v.TrustName;
                pin.anchoredPosition = new Vector2(-full / 2 + full * h.trust / 100, 8);
                aim.anchoredPosition = new Vector2(-full / 2 + full * v.FairName / 100, -12);
                says.text = v.FairName > h.trust + 3 ? "Bu oranlarla namın yavaş yavaş artar." : v.FairName < h.trust - 3 ? "Bu oranlarla misafirler başka yere kayar." : "Namın bu oranlara oturmuş.";
                says.color = v.FairName > h.trust + 3 ? green : v.FairName < h.trust - 3 ? red : soft;
            }
            Edge("Masaların payı", "Yüz liralık bahisten salona kalan", Venue.EdgeMin, Venue.EdgeMax, Venue.LegalEdge, () => h.edge, v.SetEdge);
            Edge("Makinelerin payı", "Yüz liralık çevirmeden salona kalan", Venue.SlotEdgeMin, Venue.SlotEdgeMax, Venue.LegalSlotEdge, () => h.slotEdge, v.SetSlotEdge);
            Name();
            c.Title("Bahis boyu");
            Choices(c, Venue.HouseTiers, h.tier, "2F7A9A", i => { if (!v.SetTier(i, out var why)) { Snack(why, true); return; } Runner.Touched(); again(); }, 2);
            c.Line("Bahis büyüdükçe masada dönen para artar, ama daha az kişi oturur ve şans daha sert savurur.", 50, 16, soft, TextAnchor.MiddleCenter);
            c.Title("İkram");
            Choices(c, Venue.CompNames, h.comps, "2F7A9A", i => { if (!v.SetComps(i, out var why)) { Snack(why, true); return; } Runner.Touched(); again(); }, 1);
            c.Line("İkram misafiri mutlu eder, bedeli geceden düşer.", 34, 16, soft, TextAnchor.MiddleCenter);
        }

        // ---------- Sahne ----------

        void StagePage(Venue v, Action back)
        {
            var h = v.H;
            var c = App("Sahne", "A02A5A", back, note: v.ShowOn ? "Gösteri sürüyor" : v.ShowBooked ? $"Bu akşam 21:00 {HouseAct.All[h.act].Name}" : "Gösteriler 21:00 ile 23:30 arasında");
            if (!v.HasStage)
            {
                var need = c.Card(92, ScreenKit.Hex("4A1E26"));
                ScreenKit.Txt(need, "Salonun arkasına kadife perdeli büyük sahne yapılmalı.", -54, 0, c.Wide - 160, 60, 17, Color.white, TextAnchor.MiddleLeft);
                ScreenKit.Btn(need, c.Wide / 2 - 66, 0, 108, 46, "Büyüt", ScreenKit.Hex("5A6A8A"), () => GearPage(v, () => StagePage(v, back)), 17, 15);
            }
            for (int i = 0; i < HouseAct.All.Length; i++)
            {
                int id = i;
                var a = HouseAct.All[i];
                bool on = v.ShowBooked && h.act == i, able = S.Title >= a.Title;
                int seen = i < h.acts.Length ? h.acts[i] : 0;
                var row = c.Card(122, on ? ScreenKit.Hex("5A1A3A") : card);
                if (on) ScreenKit.Rim(row, new Color(1, .7f, .85f, .5f), 18);
                ScreenKit.Txt(row, a.Name, -46, 38, c.Wide - 130, 30, 20, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, a.Note, -46, 10, c.Wide - 130, 26, 15, soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(row, $"Kalabalık %{Mathf.RoundToInt((v.ActPull(i) - 1) * 100)} artar" + (seen > 0 ? $", {seen} kez çıktı" : ""), -46, -15, c.Wide - 130, 24, 15, green, TextAnchor.MiddleLeft);
                ScreenKit.Txt(row, able ? ScreenKit.Cash(a.Price) : $"“{CareerState.Titles[a.Title]}” ünü gerekir", -46, -41, c.Wide - 130, 26, 17, able ? S.Money >= a.Price ? amber : red : red, TextAnchor.MiddleLeft, true);
                if (on) { ScreenKit.Txt(row, "✓", c.Wide / 2 - 48, 0, 60, 50, 34, green, heavy: true); continue; }
                ScreenKit.Btn(row, c.Wide / 2 - 58, 0, 94, 48, "Anlaş", v.HasStage && able && !v.ShowBooked && S.Money >= a.Price ? leaf : dull, () =>
                {
                    if (!v.Book(id, out var why)) { Snack(why, true); return; }
                    Spent();
                    ScreenSound.Play("kazan1", .6f);
                    StagePage(v, back);
                    Snack($"{a.Name} bu akşam senin sahnende.");
                }, 18, 16);
            }
            c.Line("Aynı isim sık çıkarsa ilgisi azalır. Biten her gösteri biraz ün getirir.", 48, 16, soft, TextAnchor.MiddleCenter);
        }

        // ---------- Hatırlı misafirler ----------

        void VipPage(Venue v, Action back)
        {
            Action again = () => VipPage(v, back);
            var h = v.H;
            var c = App("Hatırlı Misafirler", "B8892E", back, note: $"{Bits(h.vipSeen)} / {HouseVip.All.Length} misafir mutlu ayrıldı");
            tick = Watch(() => (h.vipStep, h.vipWish), again);
            if (v.VipInside)
            {
                var now = c.Card(v.VipSays != null ? 118 : 100, ScreenKit.Hex("4A3410"));
                ScreenKit.Rim(now, new Color(1, .84f, .4f, .5f), 18);
                ScreenKit.Txt(now, v.Vip.Name, 0, v.VipSays != null ? 36 : 26, c.Wide - 40, 32, 22, Color.white, heavy: true);
                float mood = h.vipMood / 100f, w = c.Wide - 60, my = v.VipSays != null ? 10 : -2;
                ScreenKit.Plate(now, 0, my, w, 10, new Color(1, 1, 1, .15f), 5);
                ScreenKit.Plate(now, -w / 2 + w * mood / 2, my, Mathf.Max(10, w * mood), 10, mood > .6f ? green : mood > .4f ? amber : red, 5);
                ScreenKit.Txt(now, v.VipSays != null ? $"“{v.VipSays}”" : $"Şu ana kadar kasaya {Signed(h.vipNet)}", 0, v.VipSays != null ? -26 : -28, c.Wide - 40, 44, 18, v.VipSays != null ? glow : soft, heavy: v.VipSays != null);
                if (v.VipSays != null)
                    Choices(c, HouseVip.Offers, -1, "B8892E", i =>
                    {
                        bool good = v.Offer(i);
                        ScreenSound.Play(good ? "kazan1" : "hata", .6f);
                        Runner.Touched();
                        again();
                        Snack(good ? "Yüzü güldü, isabet!" : "Bunu istememişti.", !good);
                    });
            }
            for (int i = 0; i < HouseVip.All.Length; i++)
            {
                var g = HouseVip.All[i];
                bool met = (h.vipSeen >> i & 1) != 0, due = v.Vip == g;
                var row = c.Card(110, due ? ScreenKit.Hex("4A3410") : card);
                if (due) ScreenKit.Rim(row, new Color(1, .84f, .4f, .5f), 18);
                bool known = met || due;
                if (known) Face(row, g.Name, Hue(g.Name), -c.Wide / 2 + 46, 0, 62);
                else ScreenKit.Txt(ScreenKit.Plate(row, -c.Wide / 2 + 46, 0, 62, 62, night, 31).transform, "?", 0, 0, 60, 60, 32, soft, heavy: true);
                ScreenKit.Txt(row, known ? g.Name : "Henüz gelmedi", 40, 30, c.Wide - 126, 30, 20, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, g.Job, 40, 4, c.Wide - 126, 24, 16, soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(row, due ? v.VipInside ? "Şu an içeride!" : "Bu akşam gelecek" : $"{DecorShop.Items[g.Game].Name}, el başına {ScreenKit.Cash(g.Stake)}", 40, -26, c.Wide - 126, 30, 16, due ? glow : met ? green : soft, TextAnchor.MiddleLeft, due);
            }
            c.Line(v.Grown(Venue.VipGrow) ? "Misafirin sözünden ne istediğini tahmin et. Mutlu ayrılırsa ünün ve namın artar. Ağırlayan işe alırsan sen yokken o ilgilenir." : "VIP salon yapılmadan hatırlı misafir gelmez.", 70, 16, v.Grown(Venue.VipGrow) ? soft : amber, TextAnchor.MiddleCenter);
        }

        // ---------- Rakip ----------

        static readonly string[] rivalMoves =
        {
            "Bu gece bedava içki dağıtıyor.", "Krupiyelerinden birini ayartmaya çalışıyor.", "Hakkında dedikodu çıkardı.", "Dün gece makinelerine el attılar.", "Seni kumar kuruluna şikâyet etti."
        };

        void RivalPage(Venue v, Action back)
        {
            Action again = () => RivalPage(v, back);
            var h = v.H;
            var c = App("Rakip ve Tanıtım", "2A2A3A", back, note: h.bought ? "Sahilde rakibin kalmadı" : $"{Venue.RivalName}, koyun öbür ucunda");
            var top = c.Card(150, ScreenKit.Hex("14141E"));
            ScreenKit.Rim(top, new Color(1, 1, 1, .22f), 18);
            float w = c.Wide - 44, mine = h.bought ? 1 : 1 - h.rival / 100;
            ScreenKit.Txt(top, v.Name, -c.Wide / 4 + 10, 46, c.Wide / 2 - 24, 28, 18, glow, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(top, h.bought ? "" : Venue.RivalName, c.Wide / 4 - 10, 46, c.Wide / 2 - 24, 28, 18, ScreenKit.Hex("B8C0D8"), TextAnchor.MiddleRight, true);
            ScreenKit.Plate(top, 0, 14, w, 26, ScreenKit.Hex("3A4058"), 13);
            ScreenKit.Plate(top, -w / 2 + w * mine / 2, 14, Mathf.Max(26, w * mine), 26, ScreenKit.Hex("C8942E"), 13);
            ScreenKit.Txt(top, $"%{mine * 100:0}", -c.Wide / 4 + 10, 14, c.Wide / 2 - 44, 26, 17, Color.white, TextAnchor.MiddleLeft, true);
            ScreenKit.Txt(top, h.bought ? "Işıkları artık senin için yanıyor." : h.rivalDay == S.Data.day && h.rivalMove >= 0 ? rivalMoves[h.rivalMove] : "Bugün sessiz.", 0, -34, c.Wide - 40, 46, 17, h.rivalDay == S.Data.day && !h.bought ? amber : soft);
            if (v.CanBuyRival)
                ScreenKit.Btn(c.Empty(70), 0, 0, c.Wide, 60, $"{Venue.RivalName}'yi satın al   {ScreenKit.Cash(Venue.RivalPrice)}", S.Money >= Venue.RivalPrice ? ScreenKit.Hex("B8892E") : dull, () =>
                {
                    if (!v.BuyRival(out var why)) { Snack(why, true); return; }
                    Spent();
                    ScreenSound.Play("kazan2");
                    again();
                    Snack($"{Venue.RivalName} artık senin.");
                }, 20, 18);
            else if (!h.bought) c.Line($"Payını %{Venue.RivalWeak:0} altına indirirsen pes eder ve satışa çıkar.", 34, 16, soft, TextAnchor.MiddleCenter);
            c.Title("Tanıtım");
            bool used = h.adDay == S.Data.day;
            for (int i = 0; i < HouseAd.All.Length; i++)
            {
                int id = i;
                var a = HouseAd.All[i];
                bool on = used && h.ad == i;
                var row = c.Card(104, on ? ScreenKit.Hex("1E4A2E") : card);
                ScreenKit.Txt(row, a.Name, -46, 28, c.Wide - 130, 30, 20, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, a.Note, -46, 2, c.Wide - 130, 24, 15, soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(row, $"{ScreenKit.Cash(a.Price)}  ·  bugün kalabalık %{Mathf.RoundToInt((a.Pull - 1) * 100)} artar", -46, -28, c.Wide - 130, 26, 15, S.Money >= a.Price ? amber : red, TextAnchor.MiddleLeft, true);
                if (on) { ScreenKit.Txt(row, "✓", c.Wide / 2 - 48, 0, 60, 50, 34, green, heavy: true); continue; }
                ScreenKit.Btn(row, c.Wide / 2 - 58, 0, 94, 48, "Yap", used || S.Money < a.Price ? dull : leaf, () =>
                {
                    if (!v.Advertise(id, out var why)) { Snack(why, true); return; }
                    Spent();
                    ScreenSound.Play("para");
                    again();
                    Snack(a.Name + " başladı.");
                }, 18, 16);
            }
        }

        // ---------- Ruhsat ----------

        void LicencePage(Venue v, Action back)
        {
            Action again = () => LicencePage(v, back);
            var h = v.H;
            var c = App("Ruhsat ve Denetim", "3A6A4A", back, note: v.Audited ? "Denetçi şu an salonda" : "Denetçi haber vermeden gelir");
            var top = c.Card(150, ScreenKit.Hex("F2E8D0"));
            var ink = ScreenKit.Hex("2A3A2E");
            ScreenKit.Rim(top, ScreenKit.Hex("8A6A2A"), 18, 3);
            ScreenKit.Txt(top, "KUMARHANE RUHSATI", 0, 46, c.Wide - 40, 30, 21, ink, heavy: true);
            ScreenKit.Txt(top, v.Name, 0, 18, c.Wide - 40, 28, 18, ScreenKit.Hex("5A4A2A"), heavy: true);
            ScreenKit.Txt(top, v.Licensed ? $"{v.LicenceLeft} gün geçerli" : "SÜRESİ DOLDU", -c.Wide / 4 + 16, -36, c.Wide / 2 - 30, 30, 19, v.Licensed ? ink : ScreenKit.Hex("A82A2A"), TextAnchor.MiddleLeft, true);
            ScreenKit.Btn(top, c.Wide / 4 - 8, -36, c.Wide / 2 - 30, 46, $"Yenile {ScreenKit.Cash(Venue.LicencePrice)}", v.LicenceLeft <= Venue.LicenceDays / 2 && S.Money >= Venue.LicencePrice ? leaf : dull, () =>
            {
                if (!v.RenewLicence(out var why)) { Snack(why, true); return; }
                Spent();
                ScreenSound.Play("para");
                again();
                Snack($"Ruhsat {Venue.LicenceDays} gün uzadı.");
            }, 17, 15);
            c.Title("Denetçi neye bakar");
            foreach (var (what, ok, how) in v.AuditList())
            {
                var row = c.Card(58, night, null, 6);
                ScreenKit.Txt(row, ok ? "✓" : "✗", -c.Wide / 2 + 30, 0, 40, 40, 24, ok ? green : red, heavy: true);
                ScreenKit.Txt(row, what, -c.Wide / 4 + 34, 0, c.Wide / 2 - 60, 28, 18, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row, how, c.Wide / 4 - 24, 0, c.Wide / 2 + 10, 28, 16, ok ? soft : red, TextAnchor.MiddleRight);
            }
            c.Line($"Her eksik {ScreenKit.Cash(Venue.AuditFine)} ceza. Üç eksikte kapın ertesi sabaha kadar mühürlenir. Tam not alırsan kapına altın yıldız asılır.", 70, 16, soft, TextAnchor.MiddleCenter);
            c.Line(h.stars > 0 ? $"Altın yıldızların: {new string('★', Mathf.Min(12, h.stars))}" : "Henüz altın yıldızın yok.", 34, 19, h.stars > 0 ? glow : soft, TextAnchor.MiddleCenter, true);
        }

        // ---------- Rapor ----------

        void HouseReport(Venue v, Action back)
        {
            var h = v.H;
            var c = App("Rapor", "B8641A", back, note: $"{h.nights} gecede {Signed(h.total)}");
            void Book(string title, DayBook b, long tables, long slots, bool wages)
            {
                c.Title(title);
                int lines = 6 + (b.fines > 0 ? 1 : 0);
                var row = c.Card(34 + lines * 28, card);
                float y = (lines - 1) * 14 + 5;
                void Line(string name, string value, Color col, bool heavy = false)
                {
                    ScreenKit.Txt(row, name, -c.Wide / 4 + 14, y, c.Wide / 2 - 12, 26, 18, heavy ? Color.white : soft, TextAnchor.MiddleLeft, heavy);
                    ScreenKit.Txt(row, value, c.Wide / 4 - 14, y, c.Wide / 2 - 12, 26, 18, col, TextAnchor.MiddleRight, true);
                    y -= 28;
                }
                string Out(long n) => n == 0 ? ScreenKit.Cash(0) : "-" + ScreenKit.Cash(n);
                Line("Misafir", b.guests.ToString("N0", ScreenKit.Turkish), Color.white);
                Line("Masalar", Signed(tables), tables < 0 ? red : green);
                Line("Makineler", Signed(slots), slots < 0 ? red : green);
                Line("Gösteri, tanıtım, ruhsat", Out(b.spent), Color.white);
                Line("Yevmiye", wages ? Out(b.wages) : "sabah kesilir", Color.white);
                if (b.fines > 0) Line("Ceza ve zarar", Out(b.fines), red);
                long net = tables + slots - b.spent - b.wages - b.fines;
                y -= 10;
                ScreenKit.Plate(row, 0, y + 19, c.Wide - 40, 1.5f, new Color(1, 1, 1, .2f), 0);
                Line("Kalan", Signed(net), net < 0 ? red : green, true);
                foreach (var n in b.notes) c.Line(n, 24 + 22 * (n.Length / 46), 16, soft);
            }
            Book("Bugün", v.D.today, h.tables, h.slots, false);
            Book("Dün", v.D.last, v.D.last.house, v.D.last.slots, true);
            c.Title("Salonun geçmişi");
            foreach (var (name, value) in new[]
            {
                ("En iyi gece", ScreenKit.Cash(h.best)), ("Yakalanan hileci", $"{h.caught}" + (h.missed > 0 ? $", kaçan {h.missed}" : "")), ("Krupiyelik vardiyan", h.shifts.ToString()),
                ("Altın yıldız", h.stars.ToString()), ("Mekânın değeri", ScreenKit.Cash(v.Worth))
            })
            {
                var row = c.Card(48, night, null, 6);
                ScreenKit.Txt(row, name, -c.Wide / 4 + 14, 0, c.Wide / 2 - 12, 26, 17, soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(row, value, c.Wide / 4 - 14, 0, c.Wide / 2 - 12, 26, 18, Color.white, TextAnchor.MiddleRight, true);
            }
            c.Line($"Haftalık faturalar {ScreenKit.Cash(v.Shop.Rent + v.Spec.Bills)}, pazartesi sabahı kesilir.", 34, 16, soft, TextAnchor.MiddleCenter);
        }
    }
}
