using System;

namespace Okey.Core.Career
{
    public enum RivalMove { None, Discount, Poach, FakeReviews, Report, Music, Challenge }

    [Serializable]
    public sealed class RivalData
    {
        public int day = -1, lot;                  // mahalleye geldiği gün (-1: daha gelmedi) ve tuttuğu dükkân
        public float share = 50;                   // semtin yüzde kaçı oyuncudan yana
        public int move, moveDay = -1, nextDay;    // cevap bekleyen hamlesi, yapıldığı gün, sıradakinin günü
        public int lastMove, saleDay = -1;         // indirim bu güne kadar sürer
        public string who = "";                    // aklını çelmeye çalıştığı işçi
        public int stake;                          // ortadaki tavla bahsi (0: yok)
        public int won, lost, flyerDay = -1, duelDay = -1;
        public bool ready, beaten, partner;        // pes etti, defter kapandı, ortak oldu
    }

    /// <summary>Rakibin hamlesine verilebilecek karşılık.</summary>
    public readonly struct RivalAnswer
    {
        public readonly string Label, Reply;
        public readonly int Cost, Share;
        public RivalAnswer(string label, int cost, int share, string reply) { Label = label; Cost = cost; Share = share; Reply = reply; }
    }

    // Rakip patron: oyuncu mahallede kıraathane açınca birkaç gün sonra karşısına Parlak Kâzım gelir. İki dükkân semtin
    // müşterisini paylaşır; iyi işletmek payı artırır, Kâzım'ın hamleleri düşürür. Payı yüzde 85'e çıkaran onu pes ettirir.
    public sealed partial class CareerState
    {
        public const string RivalName = "Parlak Kâzım", RivalShop = "Parlak Kıraathanesi";
        public const int RivalAfter = 4, RivalGivesUp = 85, RivalFloor = 10, RivalPayoff = 30000, RivalIncome = 1500, RivalFameWon = 40;
        public const int FlyerPrice = 1500, FlyerShare = 4, DuelWin = 8, DuelLoss = 6;
        public static readonly int[] DuelStakes = { 1000, 2500, 5000, 10000, 25000 };

        Random rivalLuck;
        Random RivalLuck => rivalLuck ??= new Random(Rival.day * 397 + Data.day * 7919 + 5);
        public void SeedRival(int seed) => rivalLuck = new Random(seed);

        public RivalData Rival => Data.rival ??= new RivalData();
        public bool RivalHere => Rival.day >= 0 && !Rival.beaten;
        public int RivalShare => (int)Math.Round(Rival.share);
        public RivalMove RivalPending => RivalHere ? (RivalMove)Rival.move : RivalMove.None;

        /// <summary>Kâzım'ın payı oyuncunun kapısından eksilir. Rakip yokken ya da semtin yarısı oyuncudayken 1.</summary>
        public float RivalDraw => RivalHere ? 1 - Math.Max(0, 50 - Rival.share) * .004f : 1;

        void ShiftShare(float by)
        {
            var r = Rival;
            r.share = Math.Max(RivalFloor, Math.Min(100, r.share + by));
            if (r.share < RivalGivesUp || r.ready || !RivalHere) return;
            r.ready = true;
            r.move = r.stake = 0;
            Receive(RivalName, "Tamam, pes. Bu mahallede bana ekmek yok. Uğra da şu işi adam gibi bağlayalım.");
        }

        // Sabah: ortağın payı, Kâzım'ın gelişi, payın kayması ve yeni hamle.
        void RivalMorning()
        {
            var r = Rival;
            var v = VenueOf(VenueKind.Kiraathane);
            if (r.beaten)
            {
                if (!r.partner) return;
                Note("Nakit");
                Data.money += RivalIncome;
                Note("Kâzım'ın ortaklık payı");
                return;
            }
            if (v == null) return;
            if (r.day < 0)
            {
                if (Data.day < v.D.boughtDay + RivalAfter) return;
                r.day = Data.day;
                r.lot = v.D.shop == 1 ? 0 : 1; // sokağın boş duran öbür dükkânı
                r.nextDay = Data.day + 2;
                Receive(RivalName, $"Selam komşu! Sokağın karşı köşesini ben tuttum. {RivalShop} bu akşam açılıyor. Bakalım mahalle kimin çayını sevecek.");
                return;
            }
            if (r.ready) return;
            // Kapalı duran dükkânın müşterisi karşıya alışır.
            ShiftShare(v.D.last.guests == 0 ? -3 : Math.Max(-3, Math.Min(3, (v.D.rating - 58) / 10)));
            if (r.saleDay >= Data.day) ShiftShare(-2);
            if (r.ready) return;
            if (r.move != 0 && Data.day > r.moveDay + 1) Unanswered(v);
            if (r.move == 0 && Data.day >= r.nextDay && !r.ready) MakeMove(v);
        }

        void MakeMove(Venue v)
        {
            var r = Rival;
            var kind = (RivalMove)(1 + RivalLuck.Next(6));
            if ((int)kind == r.lastMove) kind = (RivalMove)(1 + (int)kind % 6);
            if (kind == RivalMove.Poach && v.D.staff.Count == 0) kind = RivalMove.Music;
            StartMove(kind, v);
        }

        public void StartMove(RivalMove kind, Venue v)
        {
            var r = Rival;
            r.move = r.lastMove = (int)kind;
            r.moveDay = Data.day;
            r.nextDay = Data.day + 2 + RivalLuck.Next(2);
            switch (kind)
            {
                case RivalMove.Discount:
                    r.saleDay = Data.day + 2;
                    Receive(RivalName, "Bu üç gün çaylar yarı fiyatına! Afişleri gördün mü? Senin kapına da bir tane yapıştırdım.");
                    break;
                case RivalMove.Poach:
                    var w = v.D.staff[RivalLuck.Next(v.D.staff.Count)];
                    r.who = w.name;
                    if (w.bond >= Venue.LoyalBond)
                    {
                        // Bağlı işçi kapıdan çevirir; cevap beklemez.
                        r.move = 0;
                        ShiftShare(3);
                        Receive(w.name, "Patron, karşıdaki Kâzım iki katı para önerdi. “Benim patronum belli” dedim, kapıyı gösterdim.");
                        break;
                    }
                    Receive(w.name, "Patron, sana karşı dürüst olayım: Parlak'tan iş teklifi aldım. Yevmiye bizden iyi… Ne dersin?");
                    break;
                case RivalMove.FakeReviews:
                    v.Smear(2);
                    Receive("Cemal Dayı", "Evladım, telefonda sizin dükkâna atıp tutuyorlar. İki yorum da aynı ağızdan çıkmış, Kâzım'ın işi bu.");
                    break;
                case RivalMove.Report:
                    // Zabıta gelir bakar: temiz dükkân şikâyetten kârlı çıkar, hamle orada biter.
                    r.move = 0;
                    if (v.D.dirt > 45)
                    {
                        Note("Nakit");
                        int fine = (int)Math.Min(Data.money, 2500);
                        Data.money -= fine;
                        Note("Zabıta cezası");
                        ShiftShare(-4);
                        Receive("Zabıta", $"Bir şikâyet üzerine geldik. Yerler kirliydi, {fine:N0} ceza yazıldı.");
                    }
                    else
                    {
                        ShiftShare(5);
                        Receive("Zabıta", "Bir şikâyet üzerine geldik, dükkânı tertemiz bulduk. Kapıya “örnek işletme” yazısı astık.");
                    }
                    break;
                case RivalMove.Music:
                    Receive(RivalName, "Bu akşam bizde canlı fasıl var. Klarnetçi Tokat'tan geldi. Senin radyo hâlâ cızırdıyor mu?");
                    break;
                case RivalMove.Challenge:
                    r.stake = DuelStakes[Math.Min(DuelStakes.Length - 1, Title)];
                    Receive(RivalName, $"Lafı uzatmayalım. Kapımın önünde tavla hazır, ortada {r.stake:N0}. Gelmezsen bütün mahalle duyar.");
                    break;
            }
        }

        /// <summary>Bekleyen hamleye verilebilecek cevaplar.</summary>
        public RivalAnswer[] RivalAnswers() => RivalPending switch
        {
            RivalMove.Discount => new[]
            {
                new RivalAnswer("İlk çaylar bizden", 1800, 7, "Kapıya “ilk bardak ikram” yazdın. Öğlene kadar masalar doldu."),
                new RivalAnswer("Fiyatım bu, çayım belli", 0, -2, "Müdavimler kaldı, meraklılar karşıya geçti.")
            },
            RivalMove.Poach => new[]
            {
                new RivalAnswer("Zam yerine geçsin, al şunu", 1200, 3, "Yüzü güldü. “Karşıya selam söylerim patron.”"),
                new RivalAnswer("Burada senin yerin ayrı", 0, 0, ""),
                new RivalAnswer("Yolun açık olsun", 0, -4, "Önlüğünü katlayıp tezgâha bıraktı.")
            },
            RivalMove.FakeReviews => new[]
            {
                new RivalAnswer("Yazanı bul, sildir", 800, 5, "Kâzım'ın yeğeni çıktı. Yorumlar silindi, herkes duydu."),
                new RivalAnswer("Müşteri bilir doğrusunu", 0, -2, "Bilen biliyor ama yeni gelen okuyup geçiyor.")
            },
            RivalMove.Music => new[]
            {
                new RivalAnswer("Bizde de sazlar çalsın", 3000, 9, "Udi ile darbukacı kapının önüne kuruldu. Sokak sana aktı."),
                new RivalAnswer("Semaveri köpürt, yeter", 500, 1, "Klarneti dinleyen çayını yine sende içti."),
                new RivalAnswer("Bu akşam onun olsun", 0, -5, "Karşıdan gelen alkışı dinledin.")
            },
            RivalMove.Challenge => new[]
            {
                new RivalAnswer("Geliyorum, tavlayı aç", 0, 0, "Kapısının önündeki masada bekliyor."),
                new RivalAnswer("Senin gibilerle oynamam", 0, -4, "“Korktu!” diye bağırdı. Birkaç kişi güldü.")
            },
            _ => Array.Empty<RivalAnswer>()
        };

        public bool AnswerRival(int choice, out string reply)
        {
            var all = RivalAnswers();
            reply = "";
            if ((uint)choice >= all.Length) return false;
            var a = all[choice];
            if (Data.money < a.Cost) { reply = "Paran yetmiyor."; return false; }
            var r = Rival;
            var v = VenueOf(VenueKind.Kiraathane);
            var move = RivalPending;
            Note("Nakit");
            Data.money -= a.Cost;
            Note("Rakibe cevap");
            reply = a.Reply;
            r.move = 0;
            if (move == RivalMove.Challenge && choice == 0) return true; // bahis ortada durur, masada görülür
            if (move == RivalMove.Challenge) r.stake = 0;
            if (move == RivalMove.Discount && choice == 0) r.saleDay = -1;
            if (move == RivalMove.FakeReviews && choice == 0) v?.Unsmear();
            var w = move == RivalMove.Poach ? v?.D.staff.Find(s => s.name == r.who) : null;
            if (w != null)
            {
                // Lafla tutmak bağlılığa bakar: 50'nin altındaki pek inanmaz.
                bool stays = choice == 0 || choice == 1 && RivalLuck.Next(100) < w.bond + 15;
                if (choice == 1) reply = stays ? "Gözleri doldu. “Kalıyorum patron.”" : "“Kusura bakma patron, ev kirası lafla ödenmiyor.” Karşıya geçti.";
                if (stays) w.bond = Math.Min(100, w.bond + (choice == 0 ? 14 : 6));
                else v.Fire(w);
                ShiftShare(choice == 1 ? stays ? 2 : -4 : a.Share);
                return true;
            }
            ShiftShare(a.Share);
            return true;
        }

        // Cevapsız kalan hamle işler: meydan okumadan kaçılmış, müşteri karşıya bakmış olur.
        void Unanswered(Venue v)
        {
            var r = Rival;
            var move = (RivalMove)r.move;
            r.move = 0;
            if (move == RivalMove.Challenge) r.stake = 0;
            if (move == RivalMove.Poach && v.D.staff.Find(s => s.name == r.who) is { } w && w.bond < 45)
            {
                v.Fire(w);
                Receive(w.name, "Patron, cevap alamayınca karşıya geçtim. Hakkını helal et.");
            }
            ShiftShare(-3);
        }

        // ---------- Oyuncunun hamleleri ----------

        public bool CanFlyer(out string reason)
        {
            reason = !RivalHere || Rival.ready ? "Buna gerek kalmadı." : Rival.flyerDay == Data.day ? "Bugün afiş astın, yarın yine as." : Data.money < FlyerPrice ? $"Afiş ve çocuklar {FlyerPrice:N0} tutar." : null;
            return reason == null;
        }

        /// <summary>Mahalleye afiş astırır: günde bir kez, payı biraz artırır.</summary>
        public bool Flyer()
        {
            if (!CanFlyer(out _)) return false;
            Note("Nakit");
            Data.money -= FlyerPrice;
            Note("Afiş");
            Rival.flyerDay = Data.day;
            ShiftShare(FlyerShare);
            return true;
        }

        public bool CanDare(int stake, out string reason)
        {
            reason = !RivalHere || Rival.ready ? "Onunla hesabın kapandı." : Rival.stake > 0 ? $"Ortada zaten {Rival.stake:N0} var." : Rival.duelDay == Data.day ? "Bugün oynadınız. Yarına kadar soğusun."
                : Array.IndexOf(DuelStakes, stake) < 0 ? "Bu bahis olmaz." : Data.money < stake ? "Ortaya koyacak paran yok." : null;
            return reason == null;
        }

        /// <summary>Kâzım'a tavlada meydan okur; bahis masada görülür.</summary>
        public bool Dare(int stake)
        {
            if (!CanDare(stake, out _)) return false;
            Rival.stake = stake;
            return true;
        }

        void DuelResult(bool won, int stake)
        {
            var r = Rival;
            r.stake = 0;
            r.duelDay = Data.day;
            if (r.move == (int)RivalMove.Challenge) r.move = 0;
            if (won) r.won++; else r.lost++;
            if (won) AddFame(FameFor(stake)); else BreakStreak();
            // Büyük bahis büyük konuşulur.
            int weight = stake >= 10000 ? 2 : 0;
            ShiftShare(won ? DuelWin + weight : -DuelLoss - weight);
        }

        /// <summary>Pes eden Kâzım'la el sıkışılır: ya devir parasını verip gider ya da ortak olur, her sabah pay gönderir.</summary>
        public bool SettleRival(bool partner)
        {
            var r = Rival;
            if (!RivalHere || !r.ready) return false;
            r.beaten = true;
            r.partner = partner;
            AddFame(RivalFameWon);
            if (partner) return true;
            Note("Nakit");
            Data.money += RivalPayoff;
            Note("Kâzım'ın devir parası");
            return true;
        }
    }
}
