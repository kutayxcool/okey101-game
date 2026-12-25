using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    /// <summary>
    /// Yayın takvimindeki bir maç. Takvim güne bağlı hesaplanır, kayda yalnız alınan yayınlar yazılır. Takımlar uydurmadır.
    /// </summary>
    public readonly struct MatchDay
    {
        public readonly int Id, Day, Grade, Home, Away, Minute; // Grade 0 lig, 1 haftanın maçı, 2 derbi
        public const int Length = 110;
        public static readonly string[] Teams = { "Kıyıspor", "Limanspor", "Dağ Gücü", "Ova Birliği", "Kale Gençlik", "Nehirspor", "Yayla İdman", "Tersane" };
        public static readonly string[] GradeNames = { "Lig maçı", "Haftanın maçı", "Derbi" };
        static readonly int[] prices = { 2500, 6000, 14000 };
        static readonly float[] pulls = { 1.3f, 1.6f, 2.1f };

        public MatchDay(int id)
        {
            Id = id;
            Day = id / 2;
            uint h = (uint)id * 2654435761u + 977;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
            bool late = id % 2 == 1, weekend = Day % 7 >= 5;
            int roll = (int)(h % 10);
            Grade = !late ? weekend && roll < 5 ? 1 : 0 : roll < (weekend ? 3 : 5) ? 0 : roll < (weekend ? 7 : 8) ? 1 : 2;
            Home = (int)(h / 10 % (uint)Teams.Length);
            Away = (Home + 1 + (int)(h / 97 % (uint)(Teams.Length - 1))) % Teams.Length;
            Minute = late ? 20 * 60 + 30 : 17 * 60;
        }

        public int Price => prices[Grade];
        public float Pull => pulls[Grade];
        public string Title => $"{Teams[Home]} - {Teams[Away]}";
        public float Starts => Day * 1440f + Minute;

        /// <summary>Başlangıçtan verilen dakikaya kadar atılan goller. Maçın numarasından hesaplanır: evdeki televizyon ile kahvehanenin ekranı aynı maçı gösterir.</summary>
        public (int home, int away) GoalsAt(float minute)
        {
            var r = new Random(Id * 7919 + 13);
            int home = 0, away = 0;
            for (int at = 5 + r.Next(30); at < Length - 1; at += 14 + r.Next(44))
            {
                if (at is >= 46 and < 63) at += 17; // devre arasında gol olmaz
                if (at > minute || at >= Length - 1) break;
                if (r.Next(100) < 54) home++; else away++;
            }
            return (home, away);
        }

        /// <summary>Verilen günden başlayarak maçlar, sırayla.</summary>
        public static IEnumerable<MatchDay> From(int day, int days)
        {
            for (int id = day * 2; id < (day + days) * 2; id++) yield return new MatchDay(id);
        }
    }

    /// <summary>Kahvehaneye uğrayan ünlü. Hepsi uydurmadır.</summary>
    public readonly struct Star
    {
        public readonly string Name, Job, Hello, Thanks;
        public readonly int Wish, Face;
        public readonly bool Woman;
        public Star(string name, string job, int wish, int face, bool woman, string hello, string thanks) { Name = name; Job = job; Wish = wish; Face = face; Woman = woman; Hello = hello; Thanks = thanks; }
    }

    public static class VenueStars
    {
        public static readonly Star[] All =
        {
            new Star("Nermin Saygılı", "sanat müziği sanatçısı", VenueMenu.Coffee, 98, true, "Sade kahveniz meşhurmuş, sesim açılsın.", "Bu kahvenin hatırı kırk yıl sürer."),
            new Star("Golcü Cevdet", "eski santrfor", VenueMenu.Kunefe, 11, false, "Antrenör duymasın, bir künefe alırım.", "Bu künefe doksandan girdi, eline sağlık."),
            new Star("Tuğra Kandemir", "dizi oyuncusu", VenueMenu.Filter, 37, false, "Sete dönmeden bir filtre kahve içeyim.", "Bu köşeyi bizim yönetmene göstereceğim."),
            new Star("Şair Rüstem", "şair", VenueMenu.Tea, 20, false, "Çay varsa şiir de vardır.", "Peçeteye iki dize bıraktım, saklayın."),
            new Star("Selma Ergüven", "televizyoncu tarihçi", VenueMenu.Sutlac, 50, true, "Meydanın tarihini anlatırım ama önce sütlaç.", "Sütlacınız da tarihe geçer."),
            new Star("Haydar Kaptan", "dünyayı dolaşmış denizci", VenueMenu.Pide, 30, false, "Yedi deniz gezdim, pidenizi duydum da demirledim.", "Böylesini Lizbon'da bile yemedim."),
        };
    }

    // Kahvehanenin geceleri: maç yayını, turnuva ve ünlü müdavimler.
    public sealed partial class Venue
    {
        /// <summary>Bahçe ve terasın kalabalığa katkısı.</summary>
        float RoomPull { get { float k = 1; for (int i = 0; i < Spec.Pull.Length; i++) if (Grown(i)) k += Spec.Pull[i]; return k; } }

        /// <summary>O gece olanların kalabalığa etkisi: yayın, turnuva, duyulan ünlü.</summary>
        public float NightPull
        {
            get
            {
                if (D.kind != (int)VenueKind.Kahvehane) return 1;
                float k = MatchPull;
                if (CupPlanned && Cup.day == S.Data.day && Minute > CupStart - 40) k *= 1.5f;
                if (D.clock < D.starGlow) k *= 1.35f;
                return k;
            }
        }

        // ---------- Maç yayını ----------

        public bool HasScreen => HasGear(VenueGear.Screen) || HasGear(VenueGear.Curtain);
        public bool HasRight(int match) => D.rights.Contains(match);

        public bool BuyRight(int match, out string reason)
        {
            var m = new MatchDay(match);
            reason = D.kind != (int)VenueKind.Kahvehane ? "Burada yayın olmaz." : HasRight(match) ? "Bu maçın yayını zaten senin."
                : !HasScreen ? "Önce dev ekran ya da dev perde al." : D.clock > m.Starts + MatchDay.Length - 20 ? "Bu maç oynandı." : null;
            if (reason != null || !Pay(m.Price, "Maç yayını", out reason)) return false;
            D.today.spent += m.Price;
            D.rights.Add(match);
            return true;
        }

        /// <summary>Şu an oynanan maç; bizde yayınlanmıyor olabilir. Yoksa null.</summary>
        public MatchDay? Playing
        {
            get
            {
                foreach (var m in MatchDay.From(S.Data.day, 1)) if (D.clock >= m.Starts && D.clock < m.Starts + MatchDay.Length) return m;
                return null;
            }
        }

        /// <summary>Ekranda oynayan maç.</summary>
        public MatchDay? Airing => D.kind == (int)VenueKind.Kahvehane && Playing is { } m && HasRight(m.Id) && HasScreen && !Dark ? m : null;

        float MatchPull => Airing is { } on ? on.Pull * (HasGear(VenueGear.Curtain) ? 1.15f : 1) : Playing is { } other ? other.Grade switch { 0 => 1, 1 => .85f, _ => .6f } : 1;

        public int GoalsHome { get; private set; }
        public int GoalsAway { get; private set; }
        int airing = -1;

        void MatchStep()
        {
            var on = Airing;
            if (on is { } m)
            {
                if (airing != m.Id)
                {
                    airing = m.Id;
                    (GoalsHome, GoalsAway) = m.GoalsAt(D.clock - m.Starts); // yayın sonradan açıldıysa kaçan goller sayılıdır
                    Tell(VenueNews.Match, null, m.Id, $"{m.Title} başladı, bütün gözler ekranda.");
                }
                var (scored, conceded) = m.GoalsAt(D.clock - m.Starts);
                if (scored == GoalsHome && conceded == GoalsAway) return;
                bool home = scored > GoalsHome;
                (GoalsHome, GoalsAway) = (scored, conceded);
                foreach (var p in parties) if (!p.Leaving) foreach (var g in p.Guests) g.Mood = Math.Min(100, g.Mood + 6);
                Tell(VenueNews.Goal, null, home ? 0 : 1, $"GOL! {MatchDay.Teams[m.Home]} {GoalsHome} - {GoalsAway} {MatchDay.Teams[m.Away]}");
                return;
            }
            if (airing < 0) return;
            var over = new MatchDay(airing);
            airing = -1;
            if (D.clock >= over.Starts + MatchDay.Length)
            {
                D.today.notes.Add($"{over.Title} yayınlandı: {GoalsHome} - {GoalsAway}.");
                Tell(VenueNews.Match, null, over.Id, $"Maç bitti: {MatchDay.Teams[over.Home]} {GoalsHome} - {GoalsAway} {MatchDay.Teams[over.Away]}");
            }
            D.rights.RemoveAll(id => new MatchDay(id).Day < S.Data.day);
        }

        // ---------- Turnuva ----------

        public const int CupSize = 8, CupStart = 20 * 60, CupRound = 40, CupWait = 150, CupRest = 2, CupHold = 75;
        public static readonly int[] CupGames = { RoomRules.Okey, RoomRules.Pisti, RoomRules.Batak, RoomRules.Tavla, RoomRules.Satranc, RoomRules.Dama };
        public static readonly int[] CupFees = { 250, 1000, 5000 }, CupExtras = { 0, 5000, 25000 };
        public static readonly string[] CupRounds = { "Çeyrek final", "Yarı final", "Final" };

        public CupData Cup => D.cup;
        /// <summary>Duyurulmuş ya da oynanan turnuva var.</summary>
        public bool CupPlanned => Cup.day >= S.Data.day && !Cup.over;
        public bool CupOn => CupPlanned && Cup.started;
        public long CupPot => Cup.fee * (long)CupSize + Cup.extra;
        public static (long first, long second, long house) CupShares(long pot) => (pot * 60 / 100, pot * 20 / 100, pot - pot * 60 / 100 - pot * 20 / 100);

        /// <summary>Turnuva duyurur: akşam altıdan önceyse bu akşama, sonraysa yarına. Katılım parası ve ödüle eklenen hemen çıkar.</summary>
        public bool PlanCup(int game, int fee, int extra, bool join, out string reason)
        {
            reason = D.kind != (int)VenueKind.Kahvehane ? "Burada turnuva olmaz." : Array.IndexOf(CupGames, game) < 0 ? "Bu oyunun turnuvası olmaz."
                : CupPlanned ? "Zaten duyurulmuş bir turnuva var." : S.Data.day < Cup.last + CupRest ? "Millet yoruldu. İki turnuva arasında iki gün geçsin." : null;
            if (reason != null) return false;
            int day = Minute < 18 * 60 ? S.Data.day : S.Data.day + 1;
            if (extra + (join ? fee : 0) > 0 && !Pay(extra + (join ? fee : 0), "Turnuva", out reason)) return false;
            var c = D.cup = new CupData { day = day, game = game, fee = fee, extra = extra, joined = join, last = Cup.last, names = new string[CupSize], skill = new int[CupSize], wins = new[] { -1, -1, -1, -1, -1, -1, -1 } };
            var used = new HashSet<string>();
            for (int i = 0; i < CupSize; i++)
            {
                string name;
                // Bir iki müdavim de duyup gelir; onlar güçlüdür.
                bool known = i is 3 or 6;
                do name = known ? CareerRegulars.All[luck.Next(CareerRegulars.All.Length)].Name : VenueStaff.Names[luck.Next(VenueStaff.Names.Length)] + " " + VenueStaff.Surnames[luck.Next(VenueStaff.Surnames.Length)];
                while (!used.Add(name));
                c.names[i] = name;
                c.skill[i] = known ? 5 : 1 + luck.Next(4);
            }
            if (join) c.names[0] = "Sen";
            return true;
        }

        /// <summary>Verilen turdaki maçın oyuncuları (sıra numaraları, belli değilse -1).</summary>
        public (int a, int b) CupPair(int match)
        {
            var w = Cup.wins;
            return match < 4 ? (match * 2, match * 2 + 1) : match == 4 ? (w[0], w[1]) : match == 5 ? (w[2], w[3]) : (w[4], w[5]);
        }
        static int FirstMatch(int round) => round == 0 ? 0 : round == 1 ? 4 : 6;

        /// <summary>Oyuncu hâlâ turnuvada.</summary>
        public bool CupAlive => CupOn && Cup.joined && Cup.mine >= 0 && (Cup.round == 0 || Cup.wins[FirstMatch(Cup.round - 1)] == 0);
        // Turnuva gecesi salon dolar; oyuncu kendi maçına oturacak yer bulsun diye bir masa ona ayrılır.
        bool CupHolds => CupAlive || CupPlanned && !Cup.started && Cup.joined && Cup.day == S.Data.day && Minute > CupStart - CupHold;
        /// <summary>Oyuncunun bu turda oynayacağı maç var mı?</summary>
        public bool CupReady => CupAlive && Cup.mine == 0;
        public string CupRival { get { int b = CupPair(FirstMatch(Cup.round)).b; return b < 0 ? "" : Cup.names[b]; } }

        internal void CupResult(bool won)
        {
            if (!CupReady) return;
            Cup.playing = false;
            Cup.mine = won ? 1 : -1;
            Tell(VenueNews.Cup, null, Cup.round, won ? $"{CupRival} elendi, tur senin." : $"{CupRival} seni eledi.");
        }

        internal void CupSit(bool on) => Cup.playing = on;

        void CupStep()
        {
            var c = Cup;
            if (c.day != S.Data.day || c.over) return;
            if (!c.started)
            {
                if (Minute < CupStart) return;
                if (!D.open) { if (Minute > CupStart + 90) CancelCup("Kepenk kapalı kalınca turnuva iptal oldu."); return; }
                c.started = true;
                c.roundAt = D.clock;
                string game = RoomRules.GameNames[c.game];
                Tell(VenueNews.Cup, null, 0, c.joined ? $"{game} turnuvası başladı. İlk rakibin {CupRival}." : $"{game} turnuvası başladı. Kupa {CupPot:N0}.");
                if (!Present) S.Receive(Name, $"{game} turnuvası başladı, içerisi doldu.");
                return;
            }
            if (D.clock < c.roundAt + CupRound || CupReady && D.clock < c.roundAt + CupWait) return;
            if (CupReady) CupResult(false); // masaya gelmedi, hükmen
            int from = FirstMatch(c.round), count = 4 >> c.round;
            for (int m = from; m < from + count; m++)
            {
                var (a, b) = CupPair(m);
                c.wins[m] = c.joined && a == 0 ? c.mine > 0 ? 0 : b : luck.Next(c.skill[a] + c.skill[b]) < c.skill[a] ? a : b;
            }
            if (c.round < 2)
            {
                bool still = c.joined && c.wins[from] == 0;
                c.round++;
                c.roundAt = D.clock;
                c.mine = still ? 0 : -1;
                Tell(VenueNews.Cup, null, c.round, still ? $"{CupRounds[c.round]}: rakibin {CupRival}." : $"{CupRounds[c.round]} başlıyor.");
                return;
            }
            // Ödül töreni.
            c.over = true;
            c.last = c.day;
            var (first, second, house) = CupShares(CupPot);
            int champion = c.wins[6], runner = CupPair(6).a == champion ? CupPair(6).b : CupPair(6).a;
            D.till += house;
            D.today.sales += house;
            long mine = c.joined && champion == 0 ? first : c.joined && runner == 0 ? second : 0;
            if (mine > 0)
            {
                S.Note("Nakit");
                S.Data.money += mine;
                S.Note("Turnuva ödülü");
            }
            D.rating = Math.Min(100, D.rating + 2);
            S.AddFame(champion == 0 && c.joined ? 25 : 6);
            if (champion == 0 && c.joined) S.Do(Deed.CupsWon);
            string text = champion == 0 && c.joined ? $"Turnuvayı kazandın! Ödülün {first:N0}." : $"Turnuvayı {c.names[champion]} kazandı, {first:N0} aldı." + (mine > 0 ? $" İkincilik ödülün {second:N0}." : "");
            D.today.notes.Add($"{RoomRules.GameNames[c.game]} turnuvası: birinci {c.names[champion]}.");
            Tell(VenueNews.Cup, null, 3, text);
            if (!Present) S.Receive(Name, text);
        }

        void CancelCup(string why)
        {
            long back = Cup.extra + (Cup.joined ? Cup.fee : 0);
            Cup.over = true;
            Cup.last = S.Data.day - 1;
            D.rating = Math.Max(0, D.rating - 3);
            if (back > 0)
            {
                S.Note("Nakit");
                S.Data.money += back;
                S.Note("Turnuva iadesi");
            }
            D.today.notes.Add(why);
            Tell(VenueNews.Cup, null, -1, why);
            if (!Present) S.Receive(Name, why);
        }

        // ---------- Ünlü müdavimler ----------

        const int StarTold = 1, StarHere = 2, StarGone = 3;
        public const int StarRating = 55, StarOdds = 40, StarGap = 2;

        public bool Signed(int star) => (D.stars >> star & 1) != 0;
        /// <summary>Bu akşam beklenen ya da içeride olan ünlü; yoksa -1.</summary>
        public int StarTonight => D.starStep is StarTold or StarHere ? D.starWho : -1;
        public bool StarInside => D.starStep == StarHere;

        void PlanStar()
        {
            D.starWho = -1;
            D.starStep = 0;
            if (D.kind != (int)VenueKind.Kahvehane || D.rating < StarRating || S.Data.day < D.starDay + StarGap || luck.Next(100) >= StarOdds) return;
            // Henüz imza vermemiş olanlar önce gelir.
            int who = luck.Next(VenueStars.All.Length);
            for (int i = 0; i < VenueStars.All.Length && Signed(who); i++) who = (who + 1) % VenueStars.All.Length;
            ExpectStar(who);
        }

        /// <summary>Ünlünün bu akşam geleceği duyulur (sabah kendiliğinden seçilir).</summary>
        public void ExpectStar(int who)
        {
            D.starWho = who;
            D.starStep = StarTold;
            D.starAt = S.Data.day * 1440f + 18 * 60 + 30 + luck.Next(210);
            var s = VenueStars.All[who];
            S.Receive(Name, $"Kulağıma geldi: {s.Job} {s.Name} bu akşam uğrayacakmış. En sevdiği şey {VenueMenu.All[s.Wish].Name.ToLowerInvariant()}. Hazır olsun; gelmesine yakın bir masa ona ayrılır.");
        }

        const float StarHold = 75; // ünlüye masanın ayrıldığı süre (dk)

        void StarStep()
        {
            if (D.starStep != StarTold || D.clock < D.starAt) return;
            var s = VenueStars.All[D.starWho];
            var table = D.open ? FreeTable() : null;
            if (table == null)
            {
                if (D.clock < D.starAt + 45 && Minute < CloseAt - 40) return;
                D.starStep = StarGone;
                D.starDay = S.Data.day;
                Tell(VenueNews.Star, null, D.starWho, D.open ? $"{s.Name} boş masa bulamadı, geri döndü." : $"{s.Name} geldi ama kepenk kapalıydı.");
                return;
            }
            var p = Seat(table, 1);
            p.Star = D.starWho;
            p.Guests[0].Face = s.Face;
            D.starStep = StarHere;
            D.starDay = S.Data.day;
            Tell(VenueNews.Star, table, D.starWho, $"{s.Name} kapıdan girdi! “{s.Hello}”");
            if (!Present) S.Receive(Name, $"{s.Name} geldi, herkes ayağa kalktı.");
        }

        // İlk istediği hep en sevdiği şeydir; yoksa yüzü düşer.
        int StarPick(Party p, Guest g)
        {
            int wish = VenueStars.All[p.Star].Wish;
            if (g.Rounds > 0) return Choose(true);
            if (OnMenu(wish) && Has(wish)) return wish;
            g.Mood -= 40;
            return Choose(true);
        }

        void StarLeaves(Party p)
        {
            var s = VenueStars.All[p.Star];
            var g = p.Guests[0];
            D.starStep = StarGone;
            if (g.Step == GuestStep.Angry || g.Mood < 50)
            {
                D.rating = Math.Max(0, D.rating - 3);
                Tell(VenueNews.Star, p.Table, p.Star, $"{s.Name} memnun kalmadı, gazeteye yazacakmış.");
                D.today.notes.Add($"{s.Name} geldi ama memnun ayrılmadı.");
                return;
            }
            bool first = !Signed(p.Star);
            D.stars |= 1 << p.Star;
            D.rating = Math.Min(100, D.rating + 3);
            D.starGlow = D.clock + 120;
            S.AddFame(first ? 12 : 4);
            // İmzalı fotoğraf boş bir duvara asılır; yer yoksa sonra asılabilsin diye bahşiş gibi masada kalmaz.
            if (first)
            {
                var plan = DecorPlan.Of(D);
                var photo = plan.Place(DecorShop.Signed, Shop.Left, -4, 0, D.decor.items) ?? plan.Place(DecorShop.Signed, Shop.Left, -4, 1, D.decor.items);
                if (photo != null) { photo.style = p.Star; D.decor.items.Add(photo); }
            }
            Tell(VenueNews.Star, p.Table, p.Star, $"{s.Name}: “{s.Thanks}”" + (first ? " İmzalı fotoğrafı duvarda. (+12 ün)" : " (+4 ün)"));
            D.today.notes.Add($"{s.Name} uğradı, memnun ayrıldı.");
            if (!Present) S.Receive(Name, $"{s.Name} çok memnun kaldı" + (first ? ", imzalı fotoğraf bıraktı." : "."));
        }

        // Gün biterken: başlamamış turnuva iade edilir, gizli kat toparlanır.
        void NightOver()
        {
            if (D.kind != (int)VenueKind.Kahvehane) return;
            // Morning gün döndükten sonra çağrılır: dünkü turnuva hâlâ açıksa iptaldir.
            if (Cup.day >= 0 && Cup.day < S.Data.day && !Cup.over) CancelCup(Cup.started ? "Turnuva gece yarım kaldı, paralar geri verildi." : "Turnuva hiç başlayamadı, paralar geri verildi.");
            D.rights.RemoveAll(id => new MatchDay(id).Day < S.Data.day);
            airing = -1;
            DenMorning();
        }
    }
}
