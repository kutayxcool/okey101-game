using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    public enum DropStep { Asked, Packing, Road, Held }

    /// <summary>Eve istenen bir sipariş.</summary>
    [Serializable]
    public sealed class DropData
    {
        public int id, door, face, step;                   // step: DropStep
        public int[] items = new int[0];
        public float since, until;                         // arandığı an; kapıda beklemekten vazgeçeceği an
        public float at;                                   // kuryenin kapıda olacağı an
        public int bill;
    }

    /// <summary>Bir mekânın paket servisi.</summary>
    [Serializable]
    public sealed class PostData
    {
        public bool off;                                   // telefon kapalı, sipariş alınmıyor
        public List<DropData> drops = new List<DropData>();
        public int next, day = -1, done, late, lost;       // bugünün sayıları
        public long sales, tips;
        public int total;                                  // açıldığından beri götürülen
    }

    /// <summary>Paketin gideceği kapı: adı ve scooterla kaç dakika sürdüğü.</summary>
    public readonly struct PostDoor
    {
        public readonly string Name;
        public readonly float Ride;
        public PostDoor(string name, float ride) { Name = name; Ride = ride; }
    }

    // Paket servis: mahalle arar, kurye paketler ve götürür; paketi oyuncu kendi de taşıyabilir. Şansı ayrı bir zardan gelir,
    // içerideki akışın sırası bozulmaz.
    public sealed partial class Venue
    {
        public const int DeliveryFee = 25;                 // her paketin yol ücreti
        public const float DropPatience = 34;              // sipariş verenin beklemeye razı olduğu dakika
        const float DropEvery = 17;                        // alışılmış bir saatte iki sipariş arası

        /// <summary>Kapıların sırası kayıt biçimidir; oyundaki yerleri Post.cs içindedir.</summary>
        public static readonly PostDoor[][] PostDoors =
        {
            new[]
            {
                new PostDoor("Bizim apartman, Nermin Abla", 5), new PostDoor("Bahçeli ev", 4), new PostDoor("Sarı ev", 4), new PostDoor("Köşe apartman, 2 numara", 6),
                new PostDoor("Karşı apartman, 5 numara", 5), new PostDoor("Ara sokak, 4 numara", 7), new PostDoor("Sokak sonu, 12 numara", 7)
            },
            new[]
            {
                new PostDoor("Kitapçı", 4), new PostDoor("Eczane", 5), new PostDoor("Berber", 4), new PostDoor("Sahaf", 5),
                new PostDoor("Terzi", 6), new PostDoor("Manav", 6), new PostDoor("Saatçi", 6), new PostDoor("Çiçekçi", 6)
            }
        };

        public PostData Post => D.post;
        public bool HasPost => !IsHouse && HasGear(VenueGear.Courier);
        /// <summary>Şu an sipariş alıyor mu: götürecek biri olmalı.</summary>
        public bool PostOpen => HasPost && !D.post.off && D.open && (Couriers > 0 || Present) && Minute < CloseAt - 50;
        public PostDoor[] Doors => PostDoors[Math.Min(D.kind, PostDoors.Length - 1)];
        public int Couriers => Hands(StaffJob.Courier);
        /// <summary>Aynı anda beklenebilecek sipariş; fazlası için telefon meşgul çalar.</summary>
        public int PostRoom => 2 + 2 * Couriers;

        Random postLuck;
        Random PostLuck => postLuck ??= new Random(D.shop * 131 + S.Data.day * 977 + 5);

        // Sıcak yemek için ya aşçı gerekir ya da oyuncunun kendisi.
        bool Packable(int item) => VenueMenu.All[item].At != Station.Hookah && (!VenueMenu.All[item].NeedsCook || HasJob(StaffJob.Cook) || Present) && Has(item);

        void PostStep(float dt)
        {
            var post = D.post;
            if (post.day != S.Data.day) { post.day = S.Data.day; post.done = post.late = post.lost = 0; post.sales = post.tips = 0; }
            if (PostOpen && post.drops.Count < PostRoom && PostLuck.NextDouble() < PostTraffic * dt) Ring();
            for (int i = post.drops.Count - 1; i >= 0; i--)
            {
                var d = post.drops[i];
                switch ((DropStep)d.step)
                {
                    case DropStep.Asked when D.clock > d.until: Lose(d); break;
                    case DropStep.Held when D.clock > d.until + 20: Lose(d); break;
                    case DropStep.Road when D.clock >= d.at: Handed(d, false); break;
                }
            }
        }

        /// <summary>Dakikada gelen sipariş: puan, fiyat ve saat belirler; yorumlar burada da konuşur.</summary>
        public float PostTraffic => Crowd(Minute / 60) * (.4f + .9f * D.rating / 100) * PriceDraw(PriceLevel) * Variety * ReviewDraw * (Kind == VenueKind.Kahvehane ? 1.25f : 1) / DropEvery;

        /// <summary>Yeni sipariş. Kapıların hepsi beklemedeyse ya da verilecek bir şey yoksa null.</summary>
        public DropData Ring()
        {
            var post = D.post;
            var free = new List<int>();
            for (int i = 0; i < Doors.Length; i++) if (!post.drops.Exists(d => d.door == i)) free.Add(i);
            if (free.Count == 0) return null;
            int count = PostLuck.Next(10) switch { < 3 => 1, < 7 => 2, < 9 => 3, _ => 4 };
            var items = new List<int>();
            for (int n = 0; n < count; n++) { int pick = PostPick(items); if (pick >= 0) items.Add(pick); }
            if (items.Count == 0) return null;
            int bill = DeliveryFee;
            foreach (int i in items) bill += D.price[i];
            var drop = new DropData { id = ++post.next, door = free[PostLuck.Next(free.Count)], face = PostLuck.Next(1000), items = items.ToArray(), since = D.clock, until = D.clock + DropPatience + PostLuck.Next(9), bill = bill };
            post.drops.Add(drop);
            Tell(VenueNews.Post, null, 0, $"Paket istiyorlar: {Doors[drop.door].Name}, {DropText(drop)}.");
            return drop;
        }

        int PostPick(List<int> had)
        {
            float total = 0;
            // Aynı pakete ikinci kez aynı yemek daha az girer, çay ve simit birlikte istenir.
            float W(int i) => Packable(i) ? Wish(i, true) * (VenueMenu.All[i].NeedsCook ? 1.7f : 1) * (had.Contains(i) && VenueMenu.All[i].NeedsCook ? .3f : 1) : 0;
            for (int i = 0; i < VenueMenu.Count; i++) total += W(i);
            if (total <= 0) return -1;
            double at = PostLuck.NextDouble() * total;
            for (int i = 0; i < VenueMenu.Count; i++) { at -= W(i); if (at < 0) return i; }
            return -1;
        }

        /// <summary>“2 çay, tost” gibi.</summary>
        public static string DropText(DropData d)
        {
            var parts = new List<string>();
            var seen = new HashSet<int>();
            foreach (int i in d.items)
            {
                if (!seen.Add(i)) continue;
                int n = 0;
                foreach (int o in d.items) if (o == i) n++;
                string name = VenueMenu.All[i].Name.ToLower(new System.Globalization.CultureInfo("tr-TR"));
                parts.Add(n > 1 ? $"{n} {name}" : name);
            }
            return string.Join(", ", parts);
        }

        /// <summary>Pakete girecek her şey var mı?</summary>
        public bool CanPack(DropData d, out string reason)
        {
            reason = null;
            var need = new int[VenueMenu.Count];
            foreach (int i in d.items) need[i]++;
            for (int i = 0; i < need.Length && reason == null; i++)
            {
                if (need[i] == 0) continue;
                reason = Dark && VenueMenu.All[i].NeedsPower ? "Elektrik yokken olmaz."
                    : i == VenueMenu.Tea ? D.pot + Ready[i] >= need[i] ? null : Brewing ? "Çay demleniyor, az kaldı." : "Önce çay demle."
                    : D.stock[i] + Ready[i] >= need[i] ? null : $"{VenueMenu.All[i].Name} bitti. Toptancıya sipariş ver.";
            }
            return reason == null;
        }

        void Box(DropData d)
        {
            foreach (int i in d.items)
                if (i == VenueMenu.Tea ? D.pot > 0 : D.stock[i] > 0) { if (i == VenueMenu.Tea) D.pot--; else D.stock[i]--; }
                else Ready[i]--;
        }

        /// <summary>Paketlemenin süresi: işçi için dakika.</summary>
        public static float PackMinutes(DropData d)
        {
            float n = .8f;
            foreach (int i in d.items) n += VenueMenu.All[i].Minutes * .55f;
            return n;
        }

        // ---------- Kurye ----------

        bool PackNext(Worker w)
        {
            DropData first = null;
            foreach (var d in D.post.drops)
                if (d.step == (int)DropStep.Asked && (first == null || d.since < first.since) && CanPack(d, out _)) first = d;
            if (first == null) return false;
            Box(first);
            first.step = (int)DropStep.Packing;
            w.Drop = first;
            Start(w, StaffTask.Pack, PackMinutes(first));
            return true;
        }

        void RideOut(Worker w)
        {
            var d = w.Drop;
            float ride = Doors[d.door].Ride;
            d.step = (int)DropStep.Road;
            Start(w, StaffTask.Ride, ride * 2 + .6f);
            d.at = D.clock + (w.Until - D.clock) / 2;
        }

        // Yarım kalan yol: paketi hazırlayan işten çıkarsa sipariş baştan beklenir.
        void DropPost(Worker w)
        {
            if (w.Drop != null && w.Drop.step is (int)DropStep.Packing or (int)DropStep.Road && D.post.drops.Contains(w.Drop)) w.Drop.step = (int)DropStep.Asked;
            w.Drop = null;
        }

        // ---------- Oyuncunun eli ----------

        /// <summary>Oyuncunun elindeki paket.</summary>
        public DropData Parcel { get { foreach (var d in D.post.drops) if (d.step == (int)DropStep.Held) return d; return null; } }
        /// <summary>Rafta sırası gelen sipariş.</summary>
        public DropData NextDrop { get { DropData first = null; foreach (var d in D.post.drops) if (d.step == (int)DropStep.Asked && (first == null || d.since < first.since)) first = d; return first; } }

        /// <summary>Oyuncu paketi elleriyle hazırlar ve yola çıkar.</summary>
        public bool TakeParcel(DropData d, out string reason)
        {
            reason = d == null || d.step != (int)DropStep.Asked || !D.post.drops.Contains(d) ? "Bekleyen paket yok." : Parcel != null ? "Önce elindeki paketi götür." : null;
            if (reason != null || !CanPack(d, out reason)) return false;
            Box(d);
            d.step = (int)DropStep.Held;
            return true;
        }

        /// <summary>Oyuncu paketi kapıda verdi: hesap kasaya, bahşiş cebine girer. Bahşişi döndürür.</summary>
        public int HandOver(DropData d) => d != null && d.step == (int)DropStep.Held && D.post.drops.Contains(d) ? Handed(d, true) : 0;

        int Handed(DropData d, bool self)
        {
            var post = D.post;
            post.drops.Remove(d);
            float wait = (D.clock - d.since) / Math.Max(1, d.until - d.since);
            bool late = wait > 1;
            // Erken gelen pakete bahşiş çıkar; kurye bahşişini kendi alır, bağlılığı artar.
            int tip = late ? 0 : (int)Math.Round(d.bill * (.06 + .16 * Math.Max(0, 1 - wait)) / 5) * 5;
            int bill = S.Billed(late ? d.bill - DeliveryFee : d.bill);
            D.till += bill;
            D.today.sales += bill;
            D.today.served += d.items.Length;
            foreach (int i in d.items) D.today.sold[i]++;
            D.today.posts++;
            post.sales += bill;
            post.done++;
            post.total++;
            if (late) post.late++;
            Rate(late ? 38 : 100 - 30 * wait, 1);
            if (Gossip.Next(100) < 12) Review(late ? 2 : wait < .6f ? 5 : 4, late ? ReviewCause.PostLate : ReviewCause.PostQuick);
            if (self && tip > 0)
            {
                S.Note("Nakit");
                S.Data.money += tip;
                S.Note("Bahşiş");
                post.tips += tip;
            }
            Tell(VenueNews.Post, null, 1, late ? $"Paket geç gitti: {Doors[d.door].Name}." : null);
            return self ? tip : 0;
        }

        // Kimse götürmedi: arayan başka yere sipariş verir.
        void Lose(DropData d)
        {
            D.post.drops.Remove(d);
            D.post.lost++;
            D.today.lost++;
            Rate(12, 1.4f);
            foreach (var w in crew) if (w.Drop == d) w.Drop = null;
            Tell(VenueNews.Post, null, 2, $"{Doors[d.door].Name} beklemekten vazgeçti, siparişi iptal etti.");
        }

        // Gün bitti: yoldaki paketler yerine ulaşmış sayılır, bekleyenler silinir.
        void PostOver()
        {
            for (int i = D.post.drops.Count - 1; i >= 0; i--)
            {
                var d = D.post.drops[i];
                if (d.step == (int)DropStep.Road) Handed(d, false); else D.post.drops.Remove(d);
            }
            foreach (var w in crew) w.Drop = null;
        }
    }
}
