using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    public enum JobKind { Courier, Taxi, Fishing }

    /// <summary>İşlerin kaydı: ustalık, kazanç, bugün geçilenler ve balık kovası.</summary>
    [Serializable]
    public sealed class JobsData
    {
        public int[] done;                                 // JobKind sırasıyla bitirilen iş
        public long[] earned;
        public int day = -1, skipped;                      // bugün başkasına yaptırılan iş
        public List<int> creel = new List<int>();          // kovadaki balık: tür * 100000 + gram
        public int[] album;                                // tür başına tutulan en ağır, gram
    }

    // Yan işler: paket servis, taksicilik, balıkçılık. Kendin yaparsan tam para, "geç" dersen yarısı.
    public sealed partial class CareerState
    {
        public const int SkipsPerDay = 5;
        public const float SkipShare = .5f;                // başkasına yaptırılan işin payı
        public const float CabCut = .35f;                  // durağın arabasıyla çalışandan kesilen pay
        public static readonly string[] JobRanks = { "Çırak", "Kalfa", "Usta", "Usta başı", "Efsane" };
        public static readonly int[] JobSteps = { 5, 15, 35, 70 };

        public JobsData Jobs
        {
            get
            {
                var j = Data.jobs ??= new JobsData();
                Fill(ref j.done, 3);
                Fill(ref j.earned, 3);
                Fill(ref j.album, FishBook.All.Length);
                j.creel ??= new List<int>();
                return j;
            }
        }

        static void Fill<T>(ref T[] a, int n)
        {
            if (a == null) a = new T[n];
            else if (a.Length < n) Array.Resize(ref a, n);
        }

        /// <summary>İşin ustalığı, 0–4: bitirdikçe yükselir, her basamak yüzde sekiz fazla kazandırır.</summary>
        public int JobRank(JobKind kind)
        {
            int n = Jobs.done[(int)kind], rank = 0;
            while (rank < JobSteps.Length && n >= JobSteps[rank]) rank++;
            return rank;
        }
        /// <summary>Sonraki basamağa kalan iş; en üstteyse 0.</summary>
        public int JobsToRank(JobKind kind) { int r = JobRank(kind); return r == JobSteps.Length ? 0 : JobSteps[r] - Jobs.done[(int)kind]; }

        /// <summary>Ustalık payıyla ücret; beşin katına yuvarlanır.</summary>
        public int JobPay(JobKind kind, double raw) => Math.Max(5, (int)Math.Round(raw * (1 + .08 * JobRank(kind) + (HasBook(BookWork) ? .10 : 0)) / 5) * 5);

        /// <summary>Biten işin parası. Dönen: yeni basamağa çıkıldıysa adı, yoksa null.</summary>
        public string EarnJob(JobKind kind, int pay, int count = 1)
        {
            if (!Running) return null;
            int was = JobRank(kind);
            Note("Nakit");
            Data.money += Math.Max(0, pay);
            Note(kind == JobKind.Courier ? "Paket servis" : kind == JobKind.Taxi ? "Taksicilik" : "Balıkçılık");
            Jobs.done[(int)kind] += count;
            Jobs.earned[(int)kind] += Math.Max(0, pay);
            int now = JobRank(kind);
            return now > was ? JobRanks[now] : null;
        }

        /// <summary>Durağın arabasına verilen hasar kazançtan kesilir.</summary>
        public void PayJobDamage(int cost)
        {
            if (!Running || cost <= 0) return;
            Note("Nakit");
            Data.money -= cost;
            Note("Taksicilik");
        }

        // ---------- Geç tuşu ----------

        public int SkipsLeft => Jobs.day == Data.day ? Math.Max(0, SkipsPerDay - Jobs.skipped) : SkipsPerDay;
        public static int SkipMinutes(JobKind kind) => kind == JobKind.Fishing ? 60 : 45;

        public bool CanSkip(out string why)
        {
            why = !Running ? "Kariyer bitti." : SkipsLeft == 0 ? "Bugünlük bu kadar, çırak da yoruldu. Yarın yine yollarsın." : null;
            return why == null;
        }

        /// <summary>İşi başkasına yaptırır: saat ilerler, paranın yarısı gelir; ustalık kazandırmaz.</summary>
        public int SkipJob(JobKind kind, int full)
        {
            if (!CanSkip(out _)) return 0;
            if (Jobs.day != Data.day) (Jobs.day, Jobs.skipped) = (Data.day, 0);
            Jobs.skipped++;
            int pay = Math.Max(5, (int)(full * SkipShare) / 5 * 5);
            EarnJob(kind, pay, 0);
            Spent(SkipMinutes(kind));
            return pay;
        }

        // ---------- Balık ----------

        /// <summary>Bir atışın aldığı zaman.</summary>
        public void FishingTime(float minutes) { if (Running) Spent(minutes); }

        public const int CreelLimit = 15;

        /// <summary>Tutulan balık kovaya girer. Dönen: bu türün rekoru mu.</summary>
        public bool Land(int fish, int grams)
        {
            if (!Running || Jobs.creel.Count >= CreelLimit || (uint)fish >= FishBook.All.Length) return false;
            Jobs.creel.Add(fish * 100000 + Math.Min(99999, Math.Max(1, grams)));
            if (FishBook.All[fish].Junk || grams <= Jobs.album[fish]) return false;
            Jobs.album[fish] = grams;
            return true;
        }

        public static (int fish, int grams) Creel(int packed) => (packed / 100000, packed % 100000);

        /// <summary>Kovanın Balıkçı Hacer'deki değeri.</summary>
        public int CreelWorth
        {
            get
            {
                double sum = 0;
                foreach (int p in Jobs.creel) { var (f, g) = Creel(p); sum += FishBook.Price(f, g); }
                return sum == 0 ? 0 : JobPay(JobKind.Fishing, sum);
            }
        }

        /// <summary>Kovayı satar. Dönen: ödenen ve varsa yeni ustalık.</summary>
        public (int paid, string rank) SellFish()
        {
            int worth = CreelWorth, count = 0;
            if (!Running || worth == 0) return (0, null);
            foreach (int p in Jobs.creel) if (!FishBook.All[Creel(p).fish].Junk) count++;
            Jobs.creel.Clear();
            return (worth, EarnJob(JobKind.Fishing, worth, count));
        }

        /// <summary>Tutulan tür sayısı.</summary>
        public int AlbumCount { get { int n = 0; foreach (int g in Jobs.album) if (g > 0) n++; return n; } }
    }

    // ---------- Paket servis ----------

    public sealed class CargoType
    {
        public readonly string Name, Line;
        public readonly RichCity.Place From;
        public readonly float Frail;                       // sarsıntıya duyarlık: 0 kâğıt, 1.3 porselen
        public CargoType(string name, RichCity.Place from, float frail, string line) => (Name, From, Frail, Line) = (name, from, frail, line);
    }

    /// <summary>Bir paket servis işi: paket nereden alınır, hangi kapılara, kaç para. Aynı tohumdan aynı iş çıkar.</summary>
    public sealed class CourierJob
    {
        public static readonly CargoType[] Cargos =
        {
            new CargoType("Eczane poşeti", RichCity.Place.Clinic, .5f, "Hasta bekliyor, oyalanma."),
            new CargoType("Buzlu balık kasası", RichCity.Place.Harbour, .3f, "Buzu erimeden yetişsin."),
            new CargoType("Tavla takımı", RichCity.Place.Cicek, .5f, "Pulları dağılmasın."),
            new CargoType("Yedek parça kolisi", RichCity.Place.Dealer, .15f, "Ağırdır ama kırılmaz."),
            new CargoType("Market siparişi", RichCity.Place.Station, .8f, "İçinde yumurta var, kasislere dikkat."),
            new CargoType("Baklava tepsisi", RichCity.Place.Square, 1, "Şerbeti kenara akarsa almazlar."),
            new CargoType("Noter evrakı", RichCity.Place.Gallery, 0, "Bir imza alacaksın, o kadar."),
            new CargoType("Porselen çay takımı", RichCity.Place.Beylerbeyi, 1.3f, "Kırarsan ikimiz de yanarız."),
        };

        public CargoType Cargo;
        public (float x, float z)[] Doors;                 // kapıların önündeki noktalar, uğranacak sırayla
        public string[] Names;                             // zildeki soyadları
        public float Metres;
        public int Pay;                                    // ustalık payı katılmamış ücret, bahşişsiz
        public float Seconds;                              // tanınan süre, gerçek saniye

        public static readonly string[] Surnames =
        {
            "Yılmaz", "Demir", "Çelik", "Şahin", "Aydın", "Arslan", "Doğan", "Kılıç", "Çetin", "Koç", "Kurt", "Özkan",
            "Şimşek", "Polat", "Erdem", "Güneş", "Bulut", "Toprak", "Tekin", "Uysal", "Karaca", "Sönmez", "Akın", "Yalçın"
        };

        /// <param name="size">0 yakın tek kapı, 1 iki kapı, 2 üç kapı.</param>
        public static CourierJob Make(int seed, int size, IReadOnlyList<(float x, float z)> doors)
        {
            var r = new Random(seed * 7919 + size * 104729 + 17);
            for (int guard = 0; ; guard++)
            {
                var job = new CourierJob { Cargo = Cargos[r.Next(Cargos.Length)] };
                int n = size + 1;
                var from = RichCity.Spots[(int)job.Cargo.From];
                var left = new List<(float x, float z)>(doors);
                job.Doors = new (float, float)[n];
                job.Names = new string[n];
                (float x, float z) at = (from.X, from.Z);
                float reach = size == 0 ? 260 : 420;
                for (int i = 0; i < n; i++)
                {
                    // Uzak düşmeyen, birbirine yapışık da olmayan kapılar.
                    var fit = left.FindAll(d => RichCity.Along(at.x, at.z, d.x, d.z) is var m && m > 60 && m < reach);
                    var pick = (fit.Count > 0 ? fit : left)[r.Next(fit.Count > 0 ? fit.Count : left.Count)];
                    job.Metres += RichCity.Along(at.x, at.z, pick.x, pick.z);
                    job.Doors[i] = at = pick;
                    left.Remove(pick);
                    string name;
                    do name = Surnames[r.Next(Surnames.Length)]; while (Array.IndexOf(job.Names, name) >= 0);
                    job.Names[i] = name;
                }
                if (guard < 12 && job.Metres > 700 + 300 * size) continue;
                job.Pay = (int)Math.Round((30 + job.Metres * .30 + 30 * n) / 5) * 5;
                job.Seconds = 30 + job.Metres / 6.5f + 24 * n;
                return job;
            }
        }

        /// <summary>Çarpmanın ya da sert frenin pakete verdiği zarar, puan.</summary>
        public float Shake(float impact) => impact < 2.2f ? 0 : Cargo.Frail * (impact - 1.5f) * 4.5f;

        /// <summary>Kapıda ödenen. share: kapının payı; state: paketin sağlamlığı 0–100; late: süre doldu; miss: yanlış basılan zil.</summary>
        public static (int pay, int tip) Settle(int share, float state, bool late, int miss)
        {
            if (state < 15) return (0, 0);
            float pay = share * (state < 50 ? .5f : 1) * (late ? .7f : 1);
            float tip = late || state < 80 ? 0 : share * .35f * Math.Max(0, 1 - .5f * miss) * (state - 60) / 40;
            return ((int)Math.Round(pay / 5) * 5, (int)Math.Round(tip / 5) * 5);
        }

        /// <summary>Zil panosu: sekiz soyadı, karışık sırada; aranan bunlardan biridir.</summary>
        public static string[] Bells(string name, int seed)
        {
            var r = new Random(seed);
            var list = new List<string> { name };
            while (list.Count < 8) { string s = Surnames[r.Next(Surnames.Length)]; if (!list.Contains(s)) list.Add(s); }
            for (int i = list.Count - 1; i > 0; i--) { int j = r.Next(i + 1); (list[i], list[j]) = (list[j], list[i]); }
            return list.ToArray();
        }
    }

    // ---------- Taksicilik ----------

    public enum RiderKind { Hurry, Queasy, Talker, Gambler, Tourist }

    public readonly struct CabTalk
    {
        public readonly RiderKind Kind;
        public readonly string Line;
        public readonly string[] Answers;
        public readonly int[] Joy;                         // cevap başına memnuniyet
        public CabTalk(RiderKind kind, string line, params (string text, int joy)[] answers)
        {
            (Kind, Line) = (kind, line);
            Answers = Array.ConvertAll(answers, a => a.text);
            Joy = Array.ConvertAll(answers, a => a.joy);
        }
    }

    /// <summary>Bir taksi yolcusu: nereden nereye, huyu ne, ne konuşur. Memnuniyet sürüşe ve sohbete bağlıdır.</summary>
    public sealed class CabRide
    {
        public static readonly string[] Kinds = { "Acelesi var", "Midesi hassas", "Sohbet sever", "Kumara gidiyor", "Şehre yeni gelmiş" };
        public static readonly string[] Hellos =
        {
            "“Yetişmem lazım, bas gaza!”", "“Yavaş gidelim olur mu, midem kalkıyor.”", "“Selamün aleyküm kaptan, nasıl gidiyor işler?”",
            "“Bu gece uğurlu gecem, hissediyorum.”", "“Merhaba! Buralar ne güzelmiş, ilk gelişim.”"
        };

        public static readonly CabTalk[] Talks =
        {
            new CabTalk(RiderKind.Hurry, "“Daha hızlı gidemez miyiz?”", ("Hallederiz, tutun", 10), ("Kural kuraldır", -8), ("Kestirme biliyorum", 6)),
            new CabTalk(RiderKind.Hurry, "“Toplantı başladı bile, ne desem?”", ("Trafik de, inanırlar", 9), ("Doğruyu söyle", 4), ("Erken çıksaydın", -12)),
            new CabTalk(RiderKind.Hurry, "“Şu telefon da susmuyor!”", ("Kapat gitsin", 5), ("Aç, ben susarım", 9), ("Radyoyu açayım mı", -5)),
            new CabTalk(RiderKind.Queasy, "“Cam açılıyor mu, bir hava alayım?”", ("Açtım bile", 10), ("Klima var", 3), ("Üşütürsün", -8)),
            new CabTalk(RiderKind.Queasy, "“Viraj çok mu ileride?”", ("Yavaş alırım", 10), ("Az kaldı, dayan", 4), ("Poşet arkada", -10)),
            new CabTalk(RiderKind.Queasy, "“Sabah ağır yemişim galiba.”", ("Nane şekeri vereyim", 10), ("Ben de işkembe içtim", -12), ("Geçmiş olsun", 6)),
            new CabTalk(RiderKind.Talker, "“Bu mahalle eskiden bambaşkaydı.”", ("Anlat hele", 12), ("Öyle mi", 2), ("Ben yeni taşındım", -4)),
            new CabTalk(RiderKind.Talker, "“Çay mı kahve mi kaptan?”", ("Çay, demli olsun", 9), ("Kahve, orta şekerli", 9), ("Su içerim", -5)),
            new CabTalk(RiderKind.Talker, "“Okeyde çifte gitmek mi, seri mi?”", ("Taşına bakar", 12), ("Hep çift", 5), ("Okey bilmem", -9)),
            new CabTalk(RiderKind.Talker, "“Bizim oğlan da ehliyet alacak.”", ("Allah kaza vermesin", 11), ("Trafiğe bir kişi daha", -7), ("Hayırlı olsun", 8)),
            new CabTalk(RiderKind.Gambler, "“Kırmızı mı siyah mı, sen söyle?”", ("Kırmızı", 6), ("Siyah", 6), ("Eve dönelim abi", -9)),
            new CabTalk(RiderKind.Gambler, "“Dün gece hepsini kaybettim.”", ("Bugün başka gün", 9), ("Keşke hiç oynamasan", 3), ("Belliydi", -12)),
            new CabTalk(RiderKind.Gambler, "“Uğurun var mı kaptan?”", ("Aynadaki boncuk", 10), ("Uğura inanmam", -5), ("Uğurum sensin", 7)),
            new CabTalk(RiderKind.Tourist, "“Denizin üstündeki şu ışıklı şey ne?”", ("Köprü, karşıya gider", 11), ("Bilmem", -9), ("Vapur iskelesi", -5)),
            new CabTalk(RiderKind.Tourist, "“İyi bir balık nerede yenir?”", ("Limandan al, evde pişir", 11), ("Benzinlikte simit var", -8), ("Beylerbeyi'nde yalılar", 5)),
            new CabTalk(RiderKind.Tourist, "“Çınaraltı ne demek?”", ("Çınar ağacının altı", 11), ("Bir çay markası", -7), ("Eski bir pehlivan", -4)),
        };

        public RiderKind Kind;
        public (float x, float z) From, To;
        public string Where;                               // hedefin adı
        public float Metres, Seconds;
        public int Fare;                                   // ustalık payı katılmamış ücret, bahşişsiz
        public CabTalk[] Asks;
        public float Joy = 70;                             // memnuniyet 0–100

        public static CabRide Make(int seed, (float x, float z) near, IReadOnlyList<(float x, float z)> doors)
        {
            var r = new Random(seed * 6151 + 29);
            var ride = new CabRide { Kind = (RiderKind)r.Next(5) };
            var fit = new List<(float x, float z)>();
            foreach (var d in doors) { float m = RichCity.Along(near.x, near.z, d.x, d.z); if (m > 40 && m < 230) fit.Add(d); }
            ride.From = fit.Count > 0 ? fit[r.Next(fit.Count)] : doors[r.Next(doors.Count)];
            // Kumarhanenin dibinden binen kumara gitmez.
            if (ride.Kind == RiderKind.Gambler) { ride.Aim(RichCity.Place.Rich); if (ride.Metres < 160) ride.Kind = RiderKind.Talker; }
            if (ride.Kind != RiderKind.Gambler)
            {
                // Bildik bir yere gider; çok yakınsa başka yer seçilir.
                var spots = new[] { RichCity.Place.Salon, RichCity.Place.Cicek, RichCity.Place.Square, RichCity.Place.Beylerbeyi, RichCity.Place.Fener, RichCity.Place.Clinic, RichCity.Place.Gallery, RichCity.Place.Harbour, RichCity.Place.Station };
                for (int i = 0; i < 30; i++) { ride.Aim(spots[r.Next(spots.Length)]); if (ride.Metres is > 220 and < 760) break; }
            }
            if (ride.Metres < 160 && ride.Kind != RiderKind.Gambler) ride.Aim(ride.To.x > 40 ? RichCity.Place.Cicek : RichCity.Place.Clinic);
            ride.Fare = (int)Math.Round((50 + ride.Metres * .34) / 5) * 5;
            ride.Seconds = ride.Kind == RiderKind.Hurry ? 12 + ride.Metres / 9.5f : 25 + ride.Metres / 5.5f;
            var own = Array.FindAll(Talks, t => t.Kind == ride.Kind);
            int a = r.Next(own.Length), b = (a + 1 + r.Next(own.Length - 1)) % own.Length;
            ride.Asks = new[] { own[a], own[b] };
            return ride;
        }

        void Aim(RichCity.Place place)
        {
            var s = RichCity.Spots[(int)place];
            (To, Where) = ((s.X, s.Z), s.Name);
            Metres = RichCity.Along(From.x, From.z, s.X, s.Z);
        }

        /// <summary>Sürüşün bir anı. jolt: hızın bu andaki değişimi (m/sn²), side: savrulma (m/sn²), kmh: hız.</summary>
        public void Feel(float dt, float jolt, float side, float kmh)
        {
            float soft = Kind == RiderKind.Queasy ? 1.7f : Kind == RiderKind.Hurry ? .45f : 1;
            float bad = Math.Max(0, Math.Abs(jolt) - 7.0f) * .9f + Math.Max(0, Math.Abs(side) - 6.5f) * .9f;
            Joy -= bad * soft * dt;
            if (Kind == RiderKind.Hurry) Joy += kmh > 55 ? 1.1f * dt : kmh < 15 ? -1.4f * dt : 0;
            else if (Kind == RiderKind.Queasy && kmh > 62) Joy -= 1.8f * dt;
            else if (bad == 0 && kmh > 8) Joy += .35f * dt;
            Clamp();
        }
        public void Bump(float hit) { Joy -= hit < 2.2f ? 0 : 5 + hit * (Kind == RiderKind.Queasy ? 2.2f : 1.4f); Clamp(); }
        public int Answer(int ask, int choice) { int joy = Asks[ask].Joy[choice]; Joy += joy; Clamp(); return joy; }
        void Clamp() => Joy = Math.Max(0, Math.Min(100, Joy));

        public int Stars => Math.Max(1, Math.Min(5, (int)(Joy / 20) + 1));

        /// <summary>İnerken ödenen: ücret, bahşiş. Kumarcı yazı tura atar: ya iki kat bahşiş ya hiç.</summary>
        public (int fare, int tip) Settle(bool late, bool lucky)
        {
            float tip = Joy < 45 ? 0 : Fare * .6f * (Joy - 45) / 55;
            if (late) tip *= Kind == RiderKind.Hurry ? 0 : .6f;
            if (Kind == RiderKind.Gambler) tip = lucky ? tip * 2 : 0;
            return (Joy < 12 ? Fare / 2 : Fare, (int)Math.Round(tip / 5) * 5);
        }
    }

    // ---------- Balıkçılık ----------

    public sealed class FishType
    {
        public readonly string Name;
        public readonly int Least, Most, PerKilo, Weight;  // gram, gram, kilo fiyatı, sıklık
        public readonly float Fight;                       // 0–1: ne kadar asılır
        public readonly int From, To;                      // en çok vurduğu saatler
        public readonly bool Rain, Junk;                   // yağmurda bollaşır; çöp
        public readonly int Color;
        public FishType(string name, int least, int most, int perKilo, int weight, float fight, int from, int to, int color, bool rain = false, bool junk = false) =>
            (Name, Least, Most, PerKilo, Weight, Fight, From, To, Color, Rain, Junk) = (name, least, most, perKilo, weight, fight, from, to, color, rain, junk);
    }

    public static class FishBook
    {
        /// <summary>Sıra kayıt biçimidir: yenisi sona eklenir.</summary>
        public static readonly FishType[] All =
        {
            new FishType("İstavrit", 40, 120, 260, 30, .10f, 5, 21, 0x8FA8B8),
            new FishType("Sardalya", 35, 90, 280, 20, .08f, 18, 6, 0x7C9CB4),
            new FishType("Mezgit", 90, 380, 150, 18, .18f, 6, 18, 0xC2B49A),
            new FishType("İzmarit", 60, 180, 190, 14, .14f, 8, 19, 0xA8A4B0),
            new FishType("Barbun", 60, 220, 380, 10, .16f, 6, 12, 0xD8705A),
            new FishType("Kefal", 300, 1700, 46, 13, .38f, 10, 20, 0x8C98A0),
            new FishType("Çinekop", 90, 260, 290, 12, .30f, 16, 23, 0x5E86A4, rain: true),
            new FishType("Lüfer", 400, 1600, 105, 6, .58f, 17, 2, 0x466E90, rain: true),
            new FishType("Palamut", 500, 1900, 70, 8, .55f, 5, 11, 0x3A5E88),
            new FishType("Karagöz", 200, 900, 110, 7, .42f, 19, 5, 0x787C84),
            new FishType("Çipura", 300, 1300, 95, 6, .48f, 7, 17, 0xB8B49C),
            new FishType("Levrek", 500, 3600, 62, 5, .66f, 20, 7, 0x98A4A0, rain: true),
            new FishType("Kalkan", 1500, 6000, 48, 2, .78f, 9, 16, 0x8A6E4C),
            new FishType("Orkinos", 9000, 32000, 14, 1, .97f, 5, 9, 0x24446E),
            new FishType("Eski çizme", 600, 1100, 5, 5, .05f, 0, 24, 0x5A4632, junk: true),
            new FishType("Paslı teneke", 80, 200, 20, 5, .03f, 0, 24, 0x9A5A3A, junk: true),
        };

        public static int Price(int fish, int grams)
        {
            var f = All[fish];
            return f.Junk ? 2 : Math.Max(6, (int)Math.Round(f.PerKilo * grams / 1000.0));
        }

        public static bool Awake(FishType f, float hour) => f.From <= f.To ? hour >= f.From && hour < f.To : hour >= f.From || hour < f.To;

        /// <summary>Oltaya kim vurur: saate, yağmura ve atılan mesafeye (0–1) bağlıdır. İyi atılan oltaya iri balık gelir.</summary>
        public static (int fish, int grams) Bite(Random r, float hour, float rain, float cast)
        {
            var odds = new float[All.Length];
            float sum = 0;
            for (int i = 0; i < All.Length; i++)
            {
                var f = All[i];
                float w = f.Weight * (Awake(f, hour) ? 1 : .25f) * (f.Rain ? 1 + 1.4f * rain : 1);
                w *= f.Junk ? 1.4f - cast : f.Fight > .4f ? .5f + 1.3f * cast : 1.15f - .3f * cast;
                sum += odds[i] = w;
            }
            float at = (float)r.NextDouble() * sum;
            int pick = 0;
            while (pick < All.Length - 1 && (at -= odds[pick]) > 0) pick++;
            var got = All[pick];
            double big = Math.Pow(r.NextDouble(), 1.9 - .6 * cast);
            return (pick, (int)(got.Least + (got.Most - got.Least) * big));
        }
    }

    /// <summary>
    /// Balığı çekme: sarınca misina gerilir ve balık yaklaşır, bırakınca gevşer ve balık uzaklaşır.
    /// Gerginlik tepede kalırsa misina kopar, dipte kalırsa iğne çıkar. Balık arada bir asılır.
    /// </summary>
    public sealed class FishFight
    {
        public readonly float Strength;
        public float Tension { get; private set; } = .35f;
        public float Near { get; private set; } = .12f;    // 1: ele geldi
        public float Pull { get; private set; }            // balığın o anki asılması 0–1
        public bool Landed => Near >= 1;
        public bool Snapped { get; private set; }
        public bool Slipped { get; private set; }
        public bool Over => Landed || Snapped || Slipped;
        readonly Random luck;
        float surge, until, clock, high, slack;

        public FishFight(int fish, int grams, Random luck)
        {
            var f = FishBook.All[fish];
            Strength = Math.Min(1, f.Fight * (.75f + .35f * (grams - f.Least) / Math.Max(1f, f.Most - f.Least)));
            this.luck = luck;
        }

        public void Tick(float dt, bool reel)
        {
            if (Over) return;
            clock += dt;
            if (clock >= until)
            {
                bool rush = surge < .3f;
                surge = rush ? .45f + .55f * (float)luck.NextDouble() : .10f * (float)luck.NextDouble();
                until = clock + (rush ? .5f + .9f * (float)luck.NextDouble() : .8f + 1.2f * (float)luck.NextDouble());
            }
            Pull += (surge * Strength - Pull) * Math.Min(1, dt * 6);
            float rate = reel ? .42f + 1.05f * Pull : -.62f + .75f * Pull;
            Tension = Math.Max(0, Math.Min(1.05f, Tension + rate * dt));
            float gain = reel ? (.30f - .19f * Strength) * (1 - .75f * Pull) : -.05f * (.2f + Pull);
            Near = Math.Max(0, Math.Min(1, Near + gain * dt));
            high = Tension >= 1 ? high + dt : 0;
            slack = Tension <= .04f ? slack + dt : 0;
            Snapped = high > .18f;
            Slipped = slack > 1.1f;
        }
    }
}
