using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    public enum ReviewCause { Left, Fight, Slow, Dirty, Pricey, Missing, Stale, Fine, Quick, Smile, Cheap, Tea, Cosy, HouseFair, HouseRigged, HouseService, HouseTreat, HouseShow, PostLate, PostQuick }
    public enum ReviewReply { None, Thank, Sorry, Treat, Scold }

    [Serializable]
    public sealed class ReviewData
    {
        public string who, reply;
        public int stars, first, cause, item = -1, line;   // first: yazıldığı andaki yıldız
        public int day, minute, answer;
        public bool seen;
    }

    // Müşteri yorumları: kalkan masadan biri gördüğünü yazar. Yorumların ortalaması gelen kalabalığı etkiler; her birine bir kez cevap verilir.
    public sealed partial class Venue
    {
        public const int MaxReviews = 40, ReviewTreat = 150, ReviewWindow = 20;
        const int ReviewOdds = 14;
        const float ReviewNeutral = 4, ReviewWeight = 6;

        public IReadOnlyList<ReviewData> Reviews => D.reviews;
        public int FreshReviews { get { int n = 0; foreach (var r in D.reviews) if (!r.seen) n++; return n; } }

        /// <summary>Son yorumların ortalaması; az yorum varken ortaya yakın durur.</summary>
        public float ReviewScore
        {
            get
            {
                float sum = ReviewNeutral * ReviewWeight;
                int n = Math.Min(ReviewWindow, D.reviews.Count);
                for (int i = 0; i < n; i++) sum += D.reviews[i].stars;
                return sum / (n + ReviewWeight);
            }
        }

        /// <summary>Yorumların kalabalığa etkisi: yorumsuz yerde 1. Kötü yorum, iyi yorumun getirdiğinden fazlasını götürür.</summary>
        public float ReviewDraw => 1 + (ReviewScore - ReviewNeutral) * (ReviewScore > ReviewNeutral ? .04f : .10f);

        static readonly string[] people =
        {
            "Ayşe K.", "Mehmet T.", "Elif S.", "Burak A.", "Zeynep D.", "Ali Rıza Y.", "Fatma Ö.", "Emre Ç.", "Gülay B.", "Serkan U.", "Melis A.", "Hüseyin G.", "Sevgi N.", "Onur P.",
            "Nazlı E.", "Tolga K.", "Hatice M.", "Barış İ.", "Derya T.", "Kadir Ş.", "Pınar L.", "Yavuz H.", "Esra C.", "Murat D.", "Sultan A.", "Cem Y.", "Filiz O.", "Uğur B.", "Aslı R.", "Mustafa Z."
        };

        static readonly string[][] reviewLines =
        {
            new[] { "Oturduk, bekledik, bekledik… Kimse yüzümüze bakmadı. Kalktık gittik.", "Garsonla göz göze gelmek için el salladım, ayağa kalktım, sonunda gittim." },
            new[] { "Yan masada kavga çıktı, çayım devrildi. Çocukla gidilecek yer değil.", "Sandalyeler havada uçuştu. Hesabı ödeyip kaçtık." },
            new[] { "Lezzet iyi ama siparişin gelmesi bir okey eli sürüyor.", "{0} istedim, gelene kadar gazeteyi bitirdim." },
            new[] { "Masa yapış yapıştı. Bir bez vurmak bu kadar zor mu?", "Yerler kırıntı içinde. Çay güzel ama ortam temizlik ister." },
            new[] { "{0} için bu fiyat biraz abartı. Semtte yarısına içiyorum.", "Hesap gelince iki kere baktım. Altın mı koydunuz içine?" },
            new[] { "{0} istedim, bitmiş. Başka bir şey söyledim, tadı kaçtı.", "Menüde yazıyor ama yok. Yazmayın o zaman." },
            new[] { "Çay bayattı, belli ki sabahtan kalma. İkinci bardağı içemedim.", "Demlik çoktan ömrünü doldurmuş. Taze demleyin, valla geleceğim." },
            new[] { "Fena değil. Arada uğranır.", "Beklediğimi buldum, ne eksik ne fazla." },
            new[] { "Daha oturmadan sipariş geldi! Böyle hız görmedim.", "İşleri saat gibi. Söyledim, döndüm, masada." },
            new[] { "Garson hem güler yüzlü hem hatırlı. İkinci gelişimde adımı biliyordu.", "Kapıdan girerken “hoş geldin abla” dediler, içim ısındı." },
            new[] { "Bu fiyata bu {0} kalmadı artık. Cebimizi düşünen bir yer.", "Dört kişi oturduk, hesap gülümsetti. Bozmayın." },
            new[] { "Tavşan kanı çay, ince belli bardak. Daha ne olsun?", "Çayın demi yerinde, kokusu sokağa taşıyor." },
            new[] { "İçerisi pırıl pırıl, eşyalar özenle seçilmiş. Fotoğraf çekmeden duramadım.", "Oturduğum en güzel köşe. Kalkmak istemedim." },
            new[] { "Kaybettim ama hakkıyla kaybettim. Masalar dürüst, krupiyeler nazik.", "Kazandığımı kuruşu kuruşuna ödediler. Güvenilir yer." },
            new[] { "Makineler hiç mi vermez? Bu oranlarla bir daha gelmem.", "Bütün gece bir kere bile gülmedi masa. Tadım kaçtı." },
            new[] { "İçecek için yarım saat bekledim. Salon büyük, garson az.", "Fiş bozdurmak için sıra bekledim durdum." },
            new[] { "İkramlar on numara. Kaybederken bile kendimi kral gibi hissettim.", "Bardağım boş kalmadı. Ağırlamayı biliyorlar." },
            new[] { "Sahne muhteşemdi! Kumar oynamasam da gösteri için gelirim.", "Işıklar, orkestra, perde… Şehrin en güzel gecesi burada." },
            new[] { "Paket gelene kadar çay buz oldu. Arasam ben gidip alırdım.", "Kapıda bekledim, bekledim. Kurye mahalleyi turlamış herhalde." },
            new[] { "Telefonu kapattım, kapı çaldı. Çay hâlâ dumanı üstünde!", "Paket sımsıkı, kurye güler yüzlü. Evden çıkmadan kıraathane keyfi." }
        };

        public string ReviewText(ReviewData r)
        {
            var lines = reviewLines[Math.Max(0, Math.Min(reviewLines.Length - 1, r.cause))];
            string text = lines[r.line % lines.Length];
            if (!text.Contains("{0}")) return text;
            // Kalemi bilinmeyen yorum öbür cümleyi söyler.
            return r.item < 0 ? lines[lines.Length - 1].Contains("{0}") ? lines[0].Replace("{0}", "çay") : lines[lines.Length - 1] : text.StartsWith("{0}") ? text.Replace("{0}", VenueMenu.All[r.item].Name) : text.Replace("{0}", VenueMenu.All[r.item].Name.ToLowerInvariant());
        }

        void Review(int stars, ReviewCause cause, int item = -1)
        {
            stars = Math.Max(1, Math.Min(5, stars));
            var r = new ReviewData { who = people[Gossip.Next(people.Length)], stars = stars, first = stars, cause = (int)cause, item = item, line = Gossip.Next(1000), day = S.Data.day, minute = (int)Math.Max(0, Minute) };
            D.reviews.Insert(0, r);
            if (D.reviews.Count > MaxReviews) D.reviews.RemoveAt(MaxReviews);
            // En çok bir mesaj: günün ilk çok iyi ya da çok kötü yorumu haber verilir.
            if (stars is 1 or 5 && D.reviewDay != S.Data.day)
            {
                D.reviewDay = S.Data.day;
                S.Receive(Name, $"Yeni yorum, {stars} yıldız. {r.who}: “{ReviewText(r)}”");
            }
        }

        // Rakibin yazdırdığı düzmece yorumlar. İşareti satır numarasındadır: gerçek yorum 1000'in altında kalır.
        const int Smeared = 1000;
        internal void Smear(int count)
        {
            for (int i = 0; i < count; i++)
            {
                D.reviews.Insert(0, new ReviewData { who = people[Gossip.Next(people.Length)], stars = 1, first = 1, cause = (int)(i % 2 == 0 ? ReviewCause.Dirty : ReviewCause.Stale), line = Smeared + Gossip.Next(1000), day = S.Data.day, minute = (int)Math.Max(0, Minute) });
                if (D.reviews.Count > MaxReviews) D.reviews.RemoveAt(MaxReviews);
            }
        }
        internal void Unsmear() => D.reviews.RemoveAll(r => r.line >= Smeared);

        // Kalkan masadan biri, en çok aklında kalanı yazar.
        void PartyReview(Party p)
        {
            if (p.Guests.Count == 0 || Gossip.Next(100) >= ReviewOdds) return;
            var g = p.Guests[Gossip.Next(p.Guests.Count)];
            foreach (var o in p.Guests) if (o.Step == GuestStep.Angry) g = o;
            if (g.Step == GuestStep.Angry) { Review(1, ReviewCause.Left); return; }
            if (p.Fought) { Review(1 + Gossip.Next(2), ReviewCause.Fight); return; }
            float dirt = Math.Max(0, D.dirt - 20) * .5f, mood = g.Mood - dirt;
            int stars = mood >= 84 ? 5 : mood >= 70 ? 4 : mood >= 52 ? 3 : mood >= 30 ? 2 : 1;
            float price = g.Item >= 0 ? Math.Max(0, (float)D.price[g.Item] / VenueMenu.All[g.Item].Price - 1) * 60 : 0, slow = Math.Max(0, g.Wait - .4f) * 70;
            if (stars <= 3)
            {
                var worst = ReviewCause.Fine;
                float most = 6;
                void Blame(ReviewCause c, float much) { if (much > most) { most = much; worst = c; } }
                Blame(ReviewCause.Slow, slow);
                Blame(ReviewCause.Pricey, price);
                Blame(ReviewCause.Dirty, dirt);
                Blame(ReviewCause.Stale, g.Stale ? 18 : 0);
                Blame(ReviewCause.Missing, g.Missed >= 0 ? 14 : 0);
                Review(stars, worst, worst == ReviewCause.Missing ? g.Missed : g.Item);
                return;
            }
            var liked = new List<ReviewCause> { ReviewCause.Fine };
            if (stars == 5) liked.Clear();
            if (g.Wait < .3f) liked.Add(ReviewCause.Quick);
            if (g.Smiled >= 10) liked.Add(ReviewCause.Smile);
            if (PriceLevel < .95f) liked.Add(ReviewCause.Cheap);
            if (g.Item == VenueMenu.Tea && !g.Stale) liked.Add(ReviewCause.Tea);
            if (D.dirt < 12 && D.decor.items.Count >= 14) liked.Add(ReviewCause.Cosy);
            Review(stars, liked.Count == 0 ? ReviewCause.Smile : liked[Gossip.Next(liked.Count)], g.Item);
        }

        // Kumarhanenin yorumları sabah gelir: geceyi güven, hizmet, ikram ve sahne anlatır.
        void HouseReviews(int guests)
        {
            for (int n = guests == 0 ? 0 : 1 + Math.Min(2, guests / 90); n > 0; n--)
            {
                float mood = HouseMood + Gossip.Next(-14, 15);
                int stars = mood >= 78 ? 5 : mood >= 62 ? 4 : mood >= 46 ? 3 : mood >= 32 ? 2 : 1;
                if (stars <= 3) Review(stars, H.trust < 45 ? ReviewCause.HouseRigged : ReviewCause.HouseService);
                else Review(stars, Gossip.Next(3) switch { 0 when H.comps > 0 => ReviewCause.HouseTreat, 1 when ShowOn => ReviewCause.HouseShow, _ => ReviewCause.HouseFair });
            }
        }

        /// <summary>
        /// Yoruma cevap. Teşekkür iyi yoruma verilir; özür yarı yarıya bir yıldız kazandırır; ikram her zaman yumuşatır ama para
        /// ister; terslemek arada bir güldürür, çoğunlukla kızdırır.
        /// </summary>
        public bool AnswerReview(ReviewData r, ReviewReply how, out string reason)
        {
            reason = r.answer != 0 ? "Buna zaten cevap verdin." : how == ReviewReply.Thank && r.stars < 4 ? "Kötü yoruma teşekkür tuhaf kaçar." : how == ReviewReply.Sorry && r.stars > 3 ? "Özür dileyecek bir şey yok." : null;
            if (reason != null || how == ReviewReply.None) return false;
            if (how == ReviewReply.Treat && !Pay(ReviewTreat, "Müşteriye ikram", out reason)) return false;
            r.answer = (int)how;
            r.seen = true;
            float gain;
            switch (how)
            {
                case ReviewReply.Thank:
                    gain = .4f;
                    r.reply = "Rica ederim, yine geleceğim!";
                    break;
                case ReviewReply.Sorry:
                    bool soft = Gossip.Next(100) < 55;
                    if (soft && r.stars < 5) r.stars++;
                    gain = soft ? .8f : .1f;
                    r.reply = soft ? "Özrünüz yeter, bir yıldız ekledim." : "Özür güzel de, bir dahaki sefere bakarız.";
                    break;
                case ReviewReply.Treat:
                    r.stars = Math.Min(5, r.stars + 2);
                    gain = 1.4f;
                    r.reply = "Çayınızı içtim, içimdeki kırgınlık geçti. Yıldızı düzelttim.";
                    break;
                default:
                    bool funny = Gossip.Next(100) < 30;
                    if (funny) S.AddFame(4); else { r.stars = Math.Max(1, r.stars - 1); S.AddFame(-1); }
                    gain = funny ? .3f : -1;
                    r.reply = funny ? "Cevabınıza kahkaha attım, herkese gösterdim." : "Bir de laf yetiştiriyorlar! Yıldızı da kestim.";
                    break;
            }
            D.rating = Math.Max(0, Math.Min(100, D.rating + gain));
            return true;
        }
    }
}
