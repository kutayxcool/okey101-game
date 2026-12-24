using System;
using System.Collections.Generic;
using System.Linq;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Game
{
    // Ortaklık teklifleri ve mahalledeki mekânlar.
    internal sealed partial class TownLife
    {
        internal TownBid[] Bids { get; private set; } = new TownBid[0];
        internal TownShop[] Shops { get; private set; } = new TownShop[0];
        readonly Queue<TownBid> done = new();      // sonuçlanan teklifler; oyuncu masadaysa kalkınca işlenir
        float shopsAt;
        string shopsSent = "";

        /// <summary>Bana gelen ve cevap bekleyen teklif.</summary>
        internal TownBid Asked => Bids.FirstOrDefault(b => Array.IndexOf(b.partners, Me) is var i && i >= 0 && !b.paid[i]);
        internal TownBid Mine => Bids.FirstOrDefault(b => b.founder == Me);
        /// <summary>Dükkânı bir arkadaş almışsa onun kaydı.</summary>
        internal TownShop Taken(VenueKind kind, int shop) => Shops.FirstOrDefault(s => s.kind == (int)kind && s.shop == shop && s.owner != Me);
        internal bool Partner(TownShop s) => s.partners.Contains(Me);

        internal static string TitleOf(int venue, int title) => VenueSpec.All[venue].Titles[Mathf.Clamp(title, 0, VenueSpec.All[venue].Titles.Length - 1)];

        void BidsChanged(TownBid[] now)
        {
            var before = Asked;
            Bids = now;
            if (Asked is { } b && b.id != before?.id)
            {
                ScreenSound.Play("bildirim", .7f);
                Ui?.Toast(b.sale ? $"{b.name}, {TitleOf(b.venue, b.title)} için sana hisse satıyor. Y ile bak."
                    : $"{b.name} seninle {TitleOf(b.venue, b.title)} için ortak olmak istiyor. Y ile bak.");
            }
            Ui?.TownChanged();
        }

        /// <summary>Mekânı arkadaşlarla birlikte almayı önerir. Kendi payımız cevaplar gelene kadar kenara konur.</summary>
        internal bool Propose(VenueKind kind, int shop, int title, int[] partners, out string why)
        {
            long price = VenueSpec.All[(int)kind].Price, cut = price / (partners.Length + 1), own = price - cut * partners.Length;
            if (!S.CanShareVenue(kind, own, out why)) return false;
            if (Lost || partners.Any(p => !Here(p))) { why = "Ortakların hepsi oyunda olmalı."; return false; }
            if (Mine != null || !S.Escrow(own)) { why = "Bekleyen bir teklifin var."; return false; }
            Runner.MoneyChanged();
            Send(TownTag.Bid, new TownBid { venue = (int)kind, shop = shop, title = title, price = price, partners = partners });
            Debug.Log($"OKEY mahalle teklif {TitleOf((int)kind, title)} ortak={partners.Length} pay={own}");
            return true;
        }

        /// <summary>Açık mekânımızdan bir hisse satmayı önerir.</summary>
        internal bool Sell(Venue v, int to, out string why)
        {
            why = Mine != null ? "Bekleyen bir teklifin var." : v.Partners >= Town.Crew - 1 ? "Bir mekânın en çok dört ortağı olur." : v.D.partners.Contains(to) ? "Zaten ortağın." : Lost || !Here(to) ? "Arkadaşın oyunda olmalı." : null;
            if (why != null) return false;
            Send(TownTag.Bid, new TownBid { venue = v.D.kind, shop = v.D.shop, title = v.D.title, price = v.SharePrice, partners = new[] { to }, sale = true });
            return true;
        }

        internal bool Reply(TownBid b, bool yes, out string why)
        {
            why = null;
            if (yes && !S.Give(b.cut, b.sale ? b.name + ", hisse" : TitleOf(b.venue, b.title) + " ortaklığı")) { why = S.Seated ? "Önce masadan kalk." : $"Payın {Interface.Cash(b.cut)}, paran yetmiyor."; return false; }
            Send(TownTag.Answer, new TownAnswer { id = b.id, yes = yes, amount = yes ? b.cut : 0 });
            Runner.MoneyChanged();
            return true;
        }

        internal void Withdraw() => Send(TownTag.CancelBid);

        void BidDone(TownBid b) => done.Enqueue(b);

        // Sonuçlanan teklif: kurucu mekânı alır (ya da hissenin parasını), bozulduysa kenardaki payını geri alır.
        void Deals()
        {
            if (done.Count == 0 || CareerMode.AtTable || S.Seated || !Runner || Runner.Busy) return;
            var b = done.Dequeue();
            if (b.id < 0)
            {
                S.Release();
                Runner.MoneyChanged();
                Ui.Toast("Ortaklık olmadı: " + b.name + ".");
                return;
            }
            if (b.founder != Me)
            {
                if (Array.IndexOf(b.partners, Me) < 0) return;
                ScreenSound.Play("kazan1", .7f);
                Ui.Toast(b.sale ? $"{TitleOf(b.venue, b.title)} hissesi senin. Kazançtan payın her sabah hesabına yatar."
                    : $"{TitleOf(b.venue, b.title)} artık ortak mekânınız! Payın her sabah hesabına yatar.");
                return;
            }
            long paid = b.cut * b.partners.Length;
            if (b.sale)
            {
                var v = S.VenueOf((VenueKind)b.venue);
                if (!S.SellShare(v, b.partners[0], NameOf(b.partners[0]), paid)) { Return(b, "hisse satılamadı"); return; }
                Runner.MoneyChanged();
                ScreenSound.Play("para", .8f);
                Ui.Toast($"{NameOf(b.partners[0])} artık {v.Name} ortağı, {Interface.Cash(paid)} hesabında.");
                PublishShops(true);
                return;
            }
            S.Release();
            Runner.Venues.BuyShared((VenueKind)b.venue, b.shop, b.title, b.partners, b.partners.Select(NameOf).ToArray(), paid, () => Return(b, "mekân alınamadı"));
        }

        // Paylar yattı ama iş olmadı: herkesinki geri gider.
        void Return(TownBid b, string why)
        {
            foreach (int p in b.partners) Send(TownTag.Money, new TownPay { to = p, amount = b.cut, kind = (int)MailKind.Refund, note = why });
        }

        /// <summary>Sabah hesabından ortaklara düşen paylar.</summary>
        internal void SendShares()
        {
            foreach (var (venue, to, amount) in S.SharesDue)
                Send(TownTag.Money, new TownPay { to = to, amount = amount, kind = (int)MailKind.Share, note = venue });
            S.SharesDue.Clear();
        }

        // ---------- Mekânların görüntüsü ----------

        void WatchShops()
        {
            Deals();
            if (Time.unscaledTime < shopsAt) return;
            shopsAt = Time.unscaledTime + 12;
            PublishShops(false);
        }

        /// <summary>Kendi mekânlarımızın görünüşünü mahalleye bildirir; değişmediyse gönderilmez.</summary>
        internal void PublishShops(bool now)
        {
            if (S == null || Lost || Me < 0) return;
            string key = "";
            foreach (var v in S.Venues) key += $"{v.D.kind}.{v.D.shop}.{v.D.gear}.{v.D.grown}.{v.D.staff.Count}.{v.D.open}.{v.D.partners.Count}.{JsonUtility.ToJson(v.D.decor).GetHashCode()};";
            if (!now && key == shopsSent) return;
            shopsSent = key;
            foreach (var v in S.Venues)
                Send(TownTag.Shop, new TownShop { kind = v.D.kind, shop = v.D.shop, partners = new List<int>(v.D.partners), data = JsonUtility.ToJson(v.D) });
        }

        /// <summary>Kariyer (yeniden) başladı: mekânlar baştan duyurulur ve kurulur.</summary>
        internal void ShopsAgain()
        {
            PublishShops(true);
            ShopsChanged(Shops);
        }

        void ShopsChanged(TownShop[] now)
        {
            Shops = now;
            if (S != null)
            {
                S.PartnerIn = 0;
                foreach (var s in now) if (Partner(s)) S.PartnerIn |= 1 << s.kind;
            }
            if (Runner && Runner.Venues) Runner.Venues.Mirror(now);
            Ui?.TownChanged();
        }
    }
}
