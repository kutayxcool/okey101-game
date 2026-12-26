using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    /// <summary>Malın satıldığı beş semt. Sırası kayıttaki sıradır.</summary>
    public enum Quarter { Ev, Yokus, Carsi, Altin, Sahil }

    /// <summary>Bir semtte malını satan adam ya da şekercinin tezgâhtarı.</summary>
    public readonly struct SellerKind
    {
        public readonly string Name, Line;
        public readonly Quarter Area;
        public readonly float X, Z, Yaw;
        public readonly int Fame, Fee, Cut, Room, From, To, Style, Outfit, Hair;   // Cut: satıştan aldığı yüzde
        public SellerKind(string name, Quarter area, float x, float z, float yaw, int fame, int fee, int cut, int room, int from, int to, (int style, int outfit, int hair) look, string line)
        {
            (Name, Area, X, Z, Yaw, Fame, Fee, Cut, Room, From, To, Line) = (name, area, x, z, yaw, fame, fee, cut, room, from, to, line);
            (Style, Outfit, Hair) = look;
        }
    }

    [Serializable]
    public sealed class SellerData
    {
        public bool hired, told;                           // told: malın bittiği haber verildi
        public List<Packs> goods = new List<Packs>();
        public long owed, under;                           // elindeki, senin payın; under kaçak maldan gelen
        public int day = -1, minute, today, sold;          // satışın vardığı an; bugün ve toplam satılan
        public float part;                                 // satılmakta olan paketin tamamlanan kısmı
    }

    [Serializable]
    public sealed class QuarterData
    {
        public int[] sway = new int[0], busy = new int[0]; // semtte adının ağırlığı, 0–100; son iş yapılan gün
        public int crowned;                                // sözün geçtiği ilk kez kutlanan semtler (bit)
        public List<SellerData> sellers = new List<SellerData>();
    }

    // Semtlerde nüfuz ve senin adına satan adamlar. Nüfuz elden satışla büyür, boş bırakılınca erir.
    public sealed partial class CareerState
    {
        public const int QuarterCount = 5, SellerSway = 15, SwayFame = 3, Counter = 5;

        public static readonly string[] QuarterNames = { "Bizim Mahalle", "Çınaraltı ve Eski Yokuş", "Çarşı ve Depolar", "Altın Cadde", "Sahil Kordonu" };
        static readonly string[] SwayTitles = { "Yeni yüz", "Tanınıyorsun", "Sözün geçiyor", "Semt senin" };

        /// <summary>İlk beşi Quarter sırasıyla semtlerin adamları, altıncısı Eski Şekerci'nin tezgâhtarıdır.</summary>
        public static readonly SellerKind[] Sellers =
        {
            new SellerKind("Çevik Sadık", Quarter.Ev, RichCity.Home + 5.3f, 8, 270, 4, 1500, 20, 24, 10, 23, (7, 1, 0), "Bu sokakta kim ne içer, hepsini bilirim. Malı ver, gerisini bana bırak."),
            new SellerKind("Merdiven Rıfat", Quarter.Yokus, RichCity.HillX + 14, RichCity.HillZ + 5.6f, 180, 14, 3000, 20, 24, 10, 23, (5, 4, 0), "Yokuşu günde kırk kere iner çıkarım. Tablayı boynuma astım mı satılmayan mal kalmaz."),
            new SellerKind("Tezgâhtar Orçun", Quarter.Carsi, RichCity.BazaarX - 2.2f, -31, 90, 20, 5000, 20, 24, 9, 21, (0, 2, 0), "Çarşıda bağırmadan mal satılmaz abi. Benim ses de maşallah."),
            new SellerKind("Şık Volkan", Quarter.Altin, 54, RichCity.South + 5.3f, 180, 32, 9000, 25, 24, 14, 27, (4, 3, 0), "Altın Cadde'de malı kâğıda değil, havaya sararsın. O hava bende var."),
            new SellerKind("Martı Engin", Quarter.Sahil, 62, RichCity.Coast - 4.9f, 0, 24, 7000, 20, 24, 9, 23, (6, 5, 0), "Sahilde yürüyen acıkır, oturan susar. İkisine de satarım."),
            new SellerKind("Tezgâhtar Zehra", Quarter.Altin, 0, 0, 90, 0, 0, 10, 40, 10, 21, (2, 3, 2), "Hoş geldin patron. Vitrini doldur, kapıdan boş çıkan olmaz."),
        };

        /// <summary>Müşterinin semti; defterdeki sıraya göre.</summary>
        public static Quarter QuarterOf(int buyer) => buyer < 8 ? Quarter.Ev : buyer < 15 ? Quarter.Yokus : buyer < 20 ? Quarter.Carsi : buyer < 25 ? Quarter.Altin : Quarter.Sahil;

        QuarterData Turf
        {
            get
            {
                var q = Data.quarters ??= new QuarterData();
                Fill(ref q.sway, QuarterCount);
                Fill(ref q.busy, QuarterCount);
                q.sellers ??= new List<SellerData>();
                while (q.sellers.Count < Sellers.Length) q.sellers.Add(new SellerData());
                return q;
            }
        }

        // ---------- Nüfuz ----------

        public int Sway(Quarter q) => Turf.sway[(int)q];
        public string SwayTitle(Quarter q) => SwayTitles[Math.Min(3, Sway(q) / 25)];
        /// <summary>Semtte adın ağırlaştıkça mal da pahalıya gider: en çok yüzde 12.</summary>
        public float SwayWorth(Quarter q) => (1 + Sway(q) * .0012f) * PearlWorth(q);

        // Semtte iş yapıldı. Yetmiş beşe ilk varış şehirde duyulur.
        void Spread(Quarter area, int by)
        {
            var t = Turf;
            int q = (int)area;
            t.busy[q] = Data.day;
            t.sway[q] = Math.Max(0, Math.Min(100, t.sway[q] + by));
            Squeeze(area, by);
            if (t.sway[q] < 75 || (t.crowned >> q & 1) == 1) return;
            t.crowned |= 1 << q;
            AddFame(SwayFame);
        }
        /// <summary>Semtin sana geçtiği kutlandı mı?</summary>
        public bool Crowned(Quarter q) => (Turf.crowned >> (int)q & 1) == 1;

        // ---------- Adamlar ----------

        public SellerData Seller(int i) => Turf.sellers[i];
        public bool SellerOpen(int i) => i == Counter ? HasSite(CraftPlace.Sweet) : Data.fame >= Sellers[i].Fame;
        /// <summary>Senin için çalışıyor mu? Tezgâhtar dükkânla birlikte gelir.</summary>
        public bool Works(int i) => i == Counter ? HasSite(CraftPlace.Sweet) : Turf.sellers[i].hired;
        public bool CanHire(int i) => Running && i != Counter && !Works(i) && SellerOpen(i) && Sway(Sellers[i].Area) >= SellerSway && Data.money >= Sellers[i].Fee;
        public int SellerCount { get { int n = 0; for (int i = 0; i < Sellers.Length; i++) if (Works(i)) n++; return n; } }

        public bool Hire(int i)
        {
            if (!CanHire(i)) return false;
            Note("Nakit");
            Data.money -= Sellers[i].Fee;
            Note("Satıcılar");
            var o = Turf.sellers[i];
            (o.hired, o.day, o.minute) = (true, Data.day, (int)Data.minute);
            return true;
        }

        public int SellerStock(int i) { int n = 0; foreach (var p in Turf.sellers[i].goods) n += p.count; return n; }
        /// <summary>Saatte sattığı paket: semtte sözün geçtikçe hızlanır.</summary>
        public float SellerPace(int i) => i == Counter ? 1.4f : (.35f + Sway(Sellers[i].Area) * .011f) * PearlPace(Sellers[i].Area);
        /// <summary>Müşteriden aldığı fiyat; payı bundan düşülür.</summary>
        public int SellerPrice(int i, Packs p) => Math.Max(5, (int)Math.Round(PackPrice(p) * SwayWorth(Sellers[i].Area) * (i == Counter ? 1.1f : .95f) / 5) * 5);
        public int SellerShare(int i, Packs p) => SellerPrice(i, p) * (100 - Sellers[i].Cut) / 100;

        /// <summary>Çantadan satıcıya mal; yer kadar. Dönen: geçen paket.</summary>
        public int Supply(int i, int recipe, int grade, int count)
        {
            if (!Works(i) || i == Counter && recipe < Craft.book.Count && IsHot(recipe)) return 0; // dükkânın tezgâhına kaçak mal konmaz
            SellersRun();
            count = Shelve(Turf.sellers[i].goods, Sellers[i].Room - SellerStock(i), recipe, grade, count);
            if (count > 0) Turf.sellers[i].told = false;
            return count;
        }

        /// <summary>Satıcıdaki malı geri alır; çantadaki yer kadar.</summary>
        public int TakeBack(int i, int recipe, int grade, int count)
        {
            SellersRun();
            return Unshelve(Turf.sellers[i].goods, recipe, grade, count);
        }

        /// <summary>Satıcının elindeki hesap; kaçak malın payı kayıt dışına geçer.</summary>
        public long Collect(int i)
        {
            var o = Turf.sellers[i];
            long got = o.owed;
            if (!Running || got + o.under <= 0) return 0;
            long under = DealShare(o.under);
            got = DealShare(got);
            Hot.dirty += under;
            (o.owed, o.under) = (0, 0);
            if (got > 0)
            {
                Note("Nakit");
                Data.money += got;
                Note("Satıcılar");
                Pool(got);
            }
            return got + under;
        }

        /// <summary>Satıcıları şimdiye kadar yürütür: çalışma saatlerinde hızınca satarlar. Mal bitince bir kez haber verirler.</summary>
        public void SellersRun()
        {
            if (!Running || Follows) return;
            Ours(() => { for (int i = 0; i < Sellers.Length; i++) if (Works(i)) SellerRun(i, (int)Data.minute); });
        }

        void SellerRun(int i, int now)
        {
            var o = Turf.sellers[i];
            var k = Sellers[i];
            if (o.day != Data.day) (o.day, o.minute, o.today) = (Data.day, 0, 0);
            int from = Math.Max(o.minute, k.From * 60), to = Math.Min(now, k.To * 60);
            o.minute = Math.Max(o.minute, now);
            if (to <= from || o.goods.Count == 0) return;
            o.part += (to - from) / 60f * SellerPace(i);
            int sold = 0;
            while (o.part >= 1 && o.goods.Count > 0)
            {
                o.part--;
                var p = o.goods[0];
                if (IsHot(p.recipe)) o.under += SellerShare(i, p); else o.owed += SellerShare(i, p);
                Move(o.goods, p.recipe, p.grade, -1);
                sold++;
            }
            if (sold > 0)
            {
                // Her dört pakette bir puan nüfuz.
                int was = o.sold / 4;
                (o.sold, o.today) = (o.sold + sold, o.today + sold);
                Shoppers.sold += sold;
                if (i != Counter && o.sold / 4 > was) Spread(k.Area, o.sold / 4 - was);
            }
            if (o.goods.Count > 0) return;
            o.part = 0;
            if (o.told) return;
            o.told = true;
            Receive(k.Name, $"Mal bitti patron. Hesabın hazır: {o.owed + o.under:N0} dolar. Uğra, bir şeyler bırak.");
        }

        // Gece: dünün satışı biter, iş yapılmayan semtte adın unutulur. Morning gün sayısını artırmadan önce çağırır.
        void SellersNight() { for (int i = 0; i < Sellers.Length; i++) if (Works(i)) SellerRun(i, Sellers[i].To * 60); }

        void QuarterMorning()
        {
            var t = Turf;
            for (int q = 0; q < QuarterCount; q++) if (t.sway[q] > 0 && t.busy[q] < Data.day - 1) t.sway[q] = Math.Max(0, t.sway[q] - 2);
        }
    }
}
