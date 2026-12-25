using System;
using System.Collections.Generic;

namespace Okey.Core.Career
{
    /// <summary>Kumarhane haberlerinin türü (VenueNews.House ile gelen sayı).</summary>
    public static class HouseNews
    {
        public const int Jackpot = 0, Cheat = 1, Vip = 2, Robbery = 3, Audit = 4, Show = 5, Rival = 6;
    }

    // Kumarhanenin geceleri: hileciler, hatırlı misafirler, soygun, denetim, sahne ve rakip kumarhane.
    public sealed partial class Venue
    {
        // ---------- Hileci ----------

        public const int CheatNone = 0, CheatPlanned = 1, CheatOn = 2;
        const float CheatStay = 55;

        public bool Cheating => H.cheatStep == CheatOn;
        /// <summary>Hilecinin oturduğu yer: masa ve koltuk. Kimse yoksa null.</summary>
        public DecorItem CheatTable { get { var s = HouseSeats(); return Cheating && H.cheatSeat < s.Count ? s[H.cheatSeat].table : null; } }
        public int CheatSeat { get { var s = HouseSeats(); return Cheating && H.cheatSeat < s.Count ? s[H.cheatSeat].seat : -1; } }
        /// <summary>Kameraman hangi masada gariplik olduğunu söyler.</summary>
        public bool CheatNoticed => Cheating && HasJob(StaffJob.Eye) && D.clock > H.cheatAt + 6;

        /// <summary>Verilen dakika sonra masalardan birine bir hileci oturur.</summary>
        public void PlanCheat(float after) { H.cheatStep = CheatPlanned; H.cheatAt = D.clock + after; }

        void CheatStep(float dt)
        {
            if (H.cheatStep == CheatPlanned && D.clock >= H.cheatAt)
            {
                int n = Math.Min(TablePlayers, HouseSeats().Count);
                if (n < 3) { H.cheatAt = D.clock + 20; return; }
                H.cheatStep = CheatOn;
                H.cheatSeat = luck.Next(n);
                H.cheatAt = D.clock;
                H.cheatEnd = D.clock + CheatStay;
                H.cheatTook = 0;
                noticed = false;
                return;
            }
            if (!Cheating) return;
            if (CheatTable == null) { H.cheatStep = CheatNone; return; }
            cheatTick += dt;
            while (cheatTick >= 1)
            {
                cheatTick -= 1;
                long take = (long)(tierHandle[H.tier] * (1.1 + luck.NextDouble()));
                H.cheatTook += take;
                TakeHouse(-take, 0);
            }
            if (CheatNoticed && !noticed)
            {
                noticed = true;
                string at = $"{DecorShop.Items[CheatTable.id].Name}nda biri çok kazanıyor.";
                Tell(VenueNews.House, null, HouseNews.Cheat, "Kamera odası: " + at + " Kameralara bak.");
                if (!Present) S.Receive(Name, "Kamera odası: " + at);
            }
            // Oyuncu ilgilenmezse kameraman ve güvenlik kendileri yakalamaya çalışır.
            if (D.clock < H.cheatEnd) return;
            int eye = 0;
            foreach (var w in crew) if (w.Job == StaffJob.Eye) eye = Math.Max(eye, 30 + w.Data.speed * 10);
            if (eye > 0 && HasGear(VenueGear.Cameras)) eye += 12;
            if (luck.Next(100) < eye) { Caught(false); return; }
            H.cheatStep = CheatNone;
            H.missed++;
            string text = $"Bir hileci {H.cheatTook:N0} götürüp gitti.";
            D.today.notes.Add(text);
            Tell(VenueNews.House, null, HouseNews.Cheat, text);
            NextCheat();
        }
        float cheatTick;
        bool noticed;

        void NextCheat()
        {
            H.cheatStep = CheatNone;
            H.cheatSeat = -1;
            if (luck.Next(100) < 45 && Minute < CloseAt - 150) PlanCheat(50 + luck.Next(120));
        }

        /// <summary>Kameradan birini işaretler. Doğruysa para geri alınır; değilse masum misafir küser.</summary>
        public bool Accuse(DecorItem table, int seat, out string text)
        {
            if (Cheating && table == CheatTable && seat == CheatSeat) { text = Caught(true); return true; }
            D.rating = Math.Max(0, D.rating - 4);
            H.trust = Math.Max(0, H.trust - 3);
            S.AddFame(-3);
            H.guests = Math.Max(0, H.guests - 3);
            text = "Masum bir misafiri suçladın. Yanındakilerle birlikte kalkıp gitti.";
            Tell(VenueNews.House, null, HouseNews.Cheat, text);
            return false;
        }

        string Caught(bool player)
        {
            // Güvenlik yoksa kapıdan sıvışırken paranın yarısı gider.
            long back = HasJob(StaffJob.Guard) ? H.cheatTook : H.cheatTook / 2;
            long fine = player ? H.cheatTook / 2 : 0;
            TakeHouse(back + fine, 0);
            H.caught++;
            if (player) S.AddFame(8);
            D.rating = Math.Min(100, D.rating + (player ? 2.5f : 1));
            string text = (player ? "Yakaladın! " : "Güvenlik bir hileciyi yakaladı. ") + $"{back + fine:N0} kasaya döndü" + (player ? ", ününe 8 eklendi." : ".");
            D.today.notes.Add(text);
            Tell(VenueNews.House, null, HouseNews.Cheat, text);
            NextCheat();
            return text;
        }

        // ---------- Hatırlı misafir ----------

        public const int VipNone = 0, VipTold = 1, VipHere = 2, VipGone = 3;
        public bool VipInside => H.vipStep == VipHere;
        public HouseVip Vip => H.vip >= 0 && H.vipStep is VipTold or VipHere ? HouseVip.All[H.vip] : null;
        /// <summary>Misafirin söylediği söz; bekleyen isteği yoksa null.</summary>
        public string VipSays => VipInside && H.vipWish >= 0 ? HouseVip.All[H.vip].Hints[H.vipWish] : null;

        /// <summary>Hatırlı misafirin bu akşam geleceği duyulur.</summary>
        public void ExpectVip(int who, float minute = -1)
        {
            H.vip = who;
            H.vipStep = VipTold;
            H.vipDay = S.Data.day;
            H.vipAt = S.Data.day * 1440f + (minute >= 0 ? minute : 20 * 60 + luck.Next(150));
            var v = HouseVip.All[who];
            S.Receive(Name, $"Bu akşam VIP salona {v.Name} geliyor ({v.Job.ToLowerInvariant()}). {DecorShop.Items[v.Game].Name} sever, el başına {v.Stake:N0} oynar. Ağırlaması bizden.");
        }

        void VipStep(float dt)
        {
            if (H.vipStep == VipTold)
            {
                if (D.clock < H.vipAt) return;
                var v = HouseVip.All[H.vip];
                if (!D.open) { H.vipStep = VipGone; Tell(VenueNews.House, null, HouseNews.Vip, $"{v.Name} geldi ama kapı kapalıydı."); return; }
                H.vipStep = VipHere;
                H.vipEnd = D.clock + 110;
                H.vipNet = 0;
                H.vipWish = -1;
                wishes = 0;
                H.vipWishAt = D.clock + 14;
                H.vipMood = 50 + (HasJob(StaffJob.Host) ? 12 : 0) + H.comps * 4 + (Count(i => i == v.Game) > 0 ? 8 : -12);
                vipTick = 0;
                Tell(VenueNews.House, null, HouseNews.Vip, $"{v.Name} VIP salona geçti: “{v.Hello}”");
                if (!Present) S.Receive(Name, $"{v.Name} geldi, masasına oturdu.");
                return;
            }
            if (H.vipStep != VipHere) return;
            var who = HouseVip.All[H.vip];
            vipTick += dt;
            while (vipTick >= 5)
            {
                // Beş dakikada bir büyük el: kasa az farkla önde, ama iki yana da savrulur.
                vipTick -= 5;
                double u = luck.NextDouble();
                long hand = u < .52 ? who.Stake : u < .56 ? 0 : -(long)(who.Stake * (luck.Next(12) == 0 ? 1.5 : .95));
                H.vipNet += hand;
                TakeHouse(hand, 0);
                H.vipMood = Math.Max(0, Math.Min(100, H.vipMood + (hand > 0 ? -1 : 2)));
            }
            if (H.vipWish >= 0 && D.clock > H.vipWishAt + 16)
            {
                // Cevapsız kalan isteği ağırlayan karşılar; o da yoksa surat asılır.
                if (HasJob(StaffJob.Host) && luck.Next(100) < 70) Wish(true, true); else Wish(false, true);
            }
            else if (H.vipWish < 0 && wishes < 3 && D.clock >= H.vipWishAt)
            {
                H.vipWish = wishes;
                H.vipWishAt = D.clock;
                Tell(VenueNews.House, null, HouseNews.Vip, $"{who.Name}: “{who.Hints[H.vipWish]}”");
            }
            if (D.clock >= H.vipEnd) VipLeaves();
        }
        float vipTick;
        int wishes;

        /// <summary>Misafire bir şey ikram edilir (HouseVip.Offers sırası). Doğru tahminde keyfi yerine gelir.</summary>
        public bool Offer(int what)
        {
            if (!VipInside || H.vipWish < 0) return false;
            bool right = HouseVip.All[H.vip].Likes[H.vipWish] == what;
            Wish(right, false);
            return right;
        }

        void Wish(bool good, bool alone)
        {
            var v = HouseVip.All[H.vip];
            H.vipMood = Math.Max(0, Math.Min(100, H.vipMood + (good ? alone ? 7 : 15 : -13)));
            H.vipWish = -1;
            wishes++;
            H.vipWishAt = D.clock + 18;
            H.vipEnd += good ? 12 : 0;
            Tell(VenueNews.House, null, HouseNews.Vip, good ? $"{v.Name} memnun: “İşte bu!”" : $"{v.Name}: “Bunu istememiştim…”");
        }

        void VipLeaves()
        {
            var v = HouseVip.All[H.vip];
            H.vipStep = VipGone;
            bool happy = H.vipMood >= 60, first = (H.vipSeen >> H.vip & 1) == 0;
            string money = H.vipNet >= 0 ? $"kasaya {H.vipNet:N0} bıraktı" : $"kasadan {-H.vipNet:N0} götürdü";
            string text;
            if (happy)
            {
                H.vipSeen |= 1 << H.vip;
                H.trust = Math.Min(100, H.trust + 3);
                D.rating = Math.Min(100, D.rating + 3);
                S.AddFame(first ? 25 : 12);
                text = $"{v.Name} mutlu ayrıldı, {money}. Arkadaşlarına anlatacak.";
            }
            else
            {
                D.rating = Math.Max(0, D.rating - 3);
                text = $"{v.Name} memnun kalmadı, {money}.";
            }
            D.today.notes.Add(text);
            Tell(VenueNews.House, null, HouseNews.Vip, text);
            if (!Present) S.Receive(Name, text);
        }

        // ---------- Soygun ----------

        public const int RobNone = 0, RobPlanned = 1, RobWarned = 2, RobInside = 3;
        const float RobWarning = 14, RobStay = 9;
        public bool RobberyComing => H.robStep == RobWarned;
        public bool Robbed => H.robStep == RobInside;
        public float RobberyIn => H.robAt - D.clock;

        public void PlanRobbery(float after) { H.robStep = RobPlanned; H.robAt = D.clock + after; H.locked = H.alarmed = false; }

        /// <summary>Veznedeki çelik kapıyı kilitler: içerideki para güvende kalır.</summary>
        public bool LockVault() { if (H.locked || H.robStep is not (RobWarned or RobInside)) return false; H.locked = true; return true; }
        /// <summary>Tezgâhın altındaki sessiz alarm: polis erken gelir.</summary>
        public bool Alarm() { if (H.alarmed || H.robStep is not (RobWarned or RobInside)) return false; H.alarmed = true; return true; }

        void RobStep()
        {
            switch (H.robStep)
            {
                case RobPlanned:
                    if (D.clock < H.robAt - RobWarning) return;
                    if (!D.open) { H.robStep = RobNone; return; }
                    H.robStep = RobWarned;
                    string seen = HasJob(StaffJob.Guard) ? "Güvenlik: otoparkta plakasız bir minibüs bekliyor." : "Kapının önünde maskeli adamlar görüldü!";
                    Tell(VenueNews.House, null, HouseNews.Robbery, seen + " Kasayı kilitle, alarma bas!");
                    if (!Present) S.Receive(Name, seen);
                    return;
                case RobWarned:
                    if (D.clock < H.robAt) return;
                    H.robStep = RobInside;
                    H.robAt = D.clock + RobStay;
                    Tell(VenueNews.House, null, HouseNews.Robbery, "Maskeliler vezneye girdi!");
                    return;
                case RobInside:
                    if (D.clock >= H.robAt) RobberyOver();
                    return;
            }
        }

        /// <summary>Oyuncu yokken güvenliğin soygunu önleme olasılığı, yüzde.</summary>
        public int GuardOdds
        {
            get
            {
                int n = 0;
                foreach (var w in crew) if (w.Job == StaffJob.Guard) n += 14 + w.Data.speed * 4;
                return Math.Min(92, n + (HasGear(VenueGear.Cameras) ? 10 : 0) + (n > 0 && HasJob(StaffJob.Manager) ? 6 : 0));
            }
        }

        void RobberyOver()
        {
            H.robStep = RobNone;
            H.robDay = S.Data.day;
            bool handled = !Present && luck.Next(100) < GuardOdds;
            long loot = D.till * 6 / 10;
            if (HasGear(VenueGear.Vault)) loot /= 2;
            string text;
            if (H.locked || handled)
            {
                bool held = H.alarmed || handled;
                S.AddFame(held ? 15 : 6);
                D.rating = Math.Min(100, D.rating + (held ? 3 : 1));
                text = held ? "Soyguncular boş elle yakalandı. Gazeteler senden bahsediyor. (+15 ün)" : "Kasa kilitliydi, soyguncular eli boş kaçtı. (+6 ün)";
            }
            else
            {
                if (H.alarmed) loot /= 3;                                       // polis çantanın çoğunu geri getirir
                TakeHouse(-loot, 0);
                D.rating = Math.Max(0, D.rating - 5);
                H.guests *= .5f;
                text = H.alarmed ? $"Polis yetişti ama {loot:N0} gitti." : $"Soyguncular kasadan {loot:N0} alıp kaçtı.";
            }
            H.locked = H.alarmed = false;
            D.today.notes.Add(text);
            Tell(VenueNews.House, null, HouseNews.Robbery, text);
            if (!Present) S.Receive(Name, text);
        }

        // ---------- Denetim ----------

        public const int AuditNone = 0, AuditPlanned = 1, AuditHere = 2;
        public const int AuditFine = 50000;
        public bool Audited => H.auditStep == AuditHere;
        /// <summary>Denetimde eksik çıkan: o gün kapı kapanır.</summary>
        public bool ShutToday => H.shutDay == S.Data.day;

        public void PlanAudit(float after) { H.auditStep = AuditPlanned; H.auditAt = D.clock + after; }

        /// <summary>Denetçinin baktığı maddeler ve bugünkü hâlleri.</summary>
        public List<(string what, bool ok, string how)> AuditList() => new List<(string, bool, string)>
        {
            ("Ruhsat", Licensed, Licensed ? $"{LicenceLeft} gün geçerli" : "Süresi dolmuş"),
            ("Masa payı", H.edge <= LegalEdge, $"%{H.edge / 10f:0.0}, sınır %{LegalEdge / 10f:0.0}"),
            ("Makine payı", H.slotEdge <= LegalSlotEdge, $"%{H.slotEdge / 10f:0.0}, sınır %{LegalSlotEdge / 10f:0.0}"),
            ("Kamera", HasGear(VenueGear.Cameras), HasGear(VenueGear.Cameras) ? "Kayıtta" : "Kamera sistemi yok"),
            ("Güvenlik", HasJob(StaffJob.Guard), HasJob(StaffJob.Guard) ? "Görevde" : "Güvenlik görevlisi yok"),
            ("Temizlik", D.dirt < FoulDirt, D.dirt < FoulDirt ? "Temiz" : "Salon kirli"),
        };

        void AuditStep()
        {
            if (H.auditStep == AuditPlanned && D.clock >= H.auditAt)
            {
                if (!D.open) { H.auditStep = AuditNone; return; }
                H.auditStep = AuditHere;
                H.auditAt = D.clock + 24;
                Tell(VenueNews.House, null, HouseNews.Audit, "Kumar kurulundan denetçi geldi, salonu geziyor.");
                if (!Present) S.Receive(Name, "Denetçi geldi, salonu geziyor.");
                return;
            }
            if (H.auditStep != AuditHere || D.clock < H.auditAt) return;
            H.auditStep = AuditNone;
            H.auditDay = S.Data.day;
            int bad = 0;
            string what = "";
            foreach (var (name, ok, _) in AuditList()) if (!ok) { bad++; what += (what == "" ? "" : ", ") + name.ToLowerInvariant(); }
            string text;
            if (bad == 0)
            {
                H.stars++;
                D.rating = Math.Min(100, D.rating + 5);
                S.AddFame(10);
                text = "Denetimden tam not aldın, kapına bir altın yıldız daha asıldı. (+10 ün)";
            }
            else
            {
                Fine(AuditFine * bad, "Denetim cezası");
                D.rating = Math.Max(0, D.rating - 2 * bad);
                text = $"Denetim eksik buldu: {what}. Ceza {AuditFine * bad:N0}.";
                if (bad >= 3)
                {
                    H.shutDay = S.Data.day;
                    D.open = false;
                    text += " Kapın yarın sabaha kadar mühürlü.";
                }
            }
            D.today.notes.Add(text);
            Tell(VenueNews.House, null, HouseNews.Audit, text);
            if (!Present) S.Receive(Name, text);
        }

        // ---------- Sahne ----------

        public const int ShowStart = 21 * 60, ShowEnd = 23 * 60 + 30;
        public bool HasStage => IsHouse && Grown(StageGrow);
        public bool ShowBooked => H.act >= 0 && H.actDay == S.Data.day;
        public bool ShowOn => ShowBooked && HasStage && D.open && Minute >= ShowStart && Minute < ShowEnd;
        /// <summary>Gösterinin bugünkü etkisi: aynı gösteri tekrarlandıkça bıktırır.</summary>
        public float ActPull(int act) => 1 + (HouseAct.All[act].Pull - 1) * (float)Math.Pow(.86, Seen(act));
        int Seen(int act) => act < H.acts.Length ? H.acts[act] : 0;
        float ShowDraw => ShowBooked && Minute > ShowStart - 50 && Minute < ShowEnd + 30 ? ActPull(H.act) : 1;

        public bool Book(int act, out string reason)
        {
            reason = !HasStage ? "Önce büyük sahneyi yaptır." : ShowBooked ? "Bu akşam için söz verildi." : Minute > ShowStart - 30 ? "Bu akşama yetişmez."
                : S.Title < HouseAct.All[act].Title ? $"Bu isim ancak {CareerState.Titles[HouseAct.All[act].Title]} birinin sahnesine çıkar." : null;
            if (reason != null || !Pay(HouseAct.All[act].Price, "Sahne: " + HouseAct.All[act].Name, out reason)) return false;
            D.today.spent += HouseAct.All[act].Price;
            H.act = act;
            H.actDay = S.Data.day;
            return true;
        }

        bool onStage;
        void ShowStep()
        {
            if (ShowOn == onStage) return;
            onStage = ShowOn;
            if (onStage) { Tell(VenueNews.House, null, HouseNews.Show, $"Işıklar karardı, sahnede {HouseAct.All[H.act].Name}!"); return; }
            if (H.act < 0) return;
            if (H.acts.Length < HouseAct.All.Length) Array.Resize(ref H.acts, HouseAct.All.Length);
            H.acts[H.act]++;
            S.AddFame(2 + H.act);
            Tell(VenueNews.House, null, HouseNews.Show, $"{HouseAct.All[H.act].Name} alkışlarla bitti. (+{2 + H.act} ün)");
        }

        // ---------- Rakip ----------

        public const string RivalName = "Siyah İnci";
        public const int RivalPromo = 0, RivalLure = 1, RivalRumour = 2, RivalSabotage = 3, RivalReport = 4;
        public const int RivalPrice = 3000000;
        public const float RivalWeak = 15;
        public bool CanBuyRival => IsHouse && !H.bought && H.rival <= RivalWeak;

        public bool Advertise(int ad, out string reason)
        {
            reason = H.adDay == S.Data.day ? "Bugün bir tanıtım yaptın." : null;
            if (reason != null || !Pay(HouseAd.All[ad].Price, HouseAd.All[ad].Name, out reason)) return false;
            D.today.spent += HouseAd.All[ad].Price;
            H.ad = ad;
            H.adDay = S.Data.day;
            H.rival = Math.Max(0, H.rival - HouseAd.All[ad].Rival);
            return true;
        }

        public bool BuyRival(out string reason)
        {
            reason = H.bought ? "Rakibin zaten senin." : !CanBuyRival ? $"{RivalName} satılık değil. Payı %{RivalWeak:0} olunca pes eder." : null;
            if (reason != null || !Pay(RivalPrice, RivalName, out reason)) return false;
            H.bought = true;
            H.rival = 0;
            S.AddFame(60);
            string text = $"{RivalName} artık senin. Sahilde başka ışık yanmıyor. (+60 ün)";
            D.today.notes.Add(text);
            Tell(VenueNews.House, null, HouseNews.Rival, text);
            return true;
        }

        WorkerData Lured { get { foreach (var w in D.staff) if (w.name == H.lured) return w; return null; } }
        /// <summary>Rakibin ayartmaya çalıştığı krupiye; cevap bekliyorsa.</summary>
        public WorkerData LuredDealer => H.rivalMove == RivalLure && H.rivalDay == S.Data.day ? Lured : null;
        public static int KeepWage(WorkerData w) => w.wage * 130 / 100;
        public bool KeepDealer()
        {
            var w = LuredDealer;
            if (w == null) return false;
            w.wage = KeepWage(w);
            H.lured = "";
            return true;
        }

        void RivalMorning()
        {
            // Dün cevapsız kalan krupiye gitti.
            if (H.lured != "")
            {
                if (Lured is { } gone) { Fire(gone); S.Receive(Name, $"{gone.name} {RivalName} ile anlaştı, bu sabah gelmedi."); }
                H.lured = "";
            }
            H.rivalMove = -1;
            if (H.bought) return;
            H.rival = Math.Max(0, Math.Min(90, H.rival + 1.2f - (D.rating - 50) * .05f - (H.trust - 55) * .03f));
            if (CanBuyRival) S.Receive(RivalName, $"Bu sahilde ikimize yer kalmadı. {RivalPrice:N0} verirsen anahtarları bırakırım.");
            if (S.Data.day <= D.boughtDay + 1 || luck.Next(100) >= 42) return;
            PlayRival(luck.Next(5));
        }

        /// <summary>Rakibin bugünkü hamlesi (sabah kendiliğinden seçilir).</summary>
        public void PlayRival(int move)
        {
            H.rivalMove = move;
            H.rivalDay = S.Data.day;
            switch (move)
            {
                case RivalPromo:
                    H.rival = Math.Min(90, H.rival + 6);
                    S.Receive(Name, $"{RivalName} bu gece bedava içki dağıtıyor. Bir tanıtımla cevap versek iyi olur.");
                    break;
                case RivalLure:
                    WorkerData best = null;
                    foreach (var w in D.staff) if (w.job == (int)StaffJob.Dealer && (best == null || w.speed + w.smile > best.speed + best.smile)) best = w;
                    if (best == null) { PlayRival(RivalPromo); return; }
                    H.lured = best.name;
                    S.Receive(best.name, $"Patron, {RivalName} bana daha iyi para teklif etti. Akşama kadar yevmiyemi {KeepWage(best):N0} yaparsan kalırım.");
                    break;
                case RivalRumour:
                    D.rating = Math.Max(0, D.rating - 4);
                    H.rival = Math.Min(90, H.rival + 3);
                    S.Receive(Name, $"{RivalName} hakkımızda dedikodu yaymış: “Orada kimse kazanamaz.” Puanımız düştü.");
                    break;
                case RivalSabotage:
                    H.broken = Math.Min(Machines, H.broken + 4);
                    if (H.broken == 0) { PlayRival(RivalPromo); return; }
                    S.Receive(Name, $"Gece biri makinelerin fişini kesmiş, {H.broken} tanesi çalışmıyor. Tamiri {H.broken * RepairPrice:N0}.");
                    break;
                case RivalReport:
                    PlanAudit(4 * 60 + luck.Next(240));
                    S.Receive(Name, $"Biri bizi kumar kuruluna şikâyet etmiş. Bugün denetçi gelebilir.");
                    break;
            }
        }

        // ---------- Gece ----------

        void PlanNight()
        {
            H.cheatStep = CheatNone;
            H.robStep = RobNone;
            if (H.auditStep == AuditHere) H.auditStep = AuditNone;
            if (S.Data.day <= D.boughtDay) return;
            float morning = S.Data.day * 1440f;
            if (luck.Next(100) < 75) { H.cheatStep = CheatPlanned; H.cheatAt = morning + 15 * 60 + luck.Next(7 * 60); }
            if (S.Data.day > D.boughtDay + 3 && S.Data.day > H.robDay + 4 && luck.Next(100) < 16) { H.robStep = RobPlanned; H.robAt = morning + 22 * 60 + luck.Next(200); H.locked = H.alarmed = false; }
            if (H.auditStep == AuditNone && S.Data.day > H.auditDay + 5 && luck.Next(100) < 45) { H.auditStep = AuditPlanned; H.auditAt = morning + 13 * 60 + luck.Next(5 * 60); }
            if (Grown(VipGrow) && S.Data.day > H.vipDay + 1 && D.rating >= 45 && luck.Next(100) < 60)
            {
                int who = luck.Next(HouseVip.All.Length);
                for (int i = 0; i < HouseVip.All.Length && (H.vipSeen >> who & 1) != 0; i++) who = (who + 1) % HouseVip.All.Length;
                ExpectVip(who);
            }
        }

        void HouseNight(float dt)
        {
            if (Ghost) { ShowStep(); return; }
            if (D.open) CheatStep(dt);
            VipStep(dt);
            RobStep();
            AuditStep();
            ShowStep();
        }

        // Kapanışta yarım kalan ne varsa sonuçlanır.
        void HouseNightOver()
        {
            if (H.robStep is RobWarned or RobInside) RobberyOver();
            if (H.vipStep == VipHere) VipLeaves();
            if (H.vipStep != VipNone) { H.vipStep = VipNone; H.vip = -1; H.vipWish = -1; }
            if (Cheating) { D.today.notes.Add($"Bir hileci {H.cheatTook:N0} götürüp gitti."); H.missed++; }
            H.cheatStep = CheatNone;
            H.cheatSeat = -1;
            H.robStep = RobNone;
            onStage = false;
        }
    }
}
