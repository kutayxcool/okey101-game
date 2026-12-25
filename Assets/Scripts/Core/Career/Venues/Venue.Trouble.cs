using System;

namespace Okey.Core.Career
{
    /// <summary>Mekânda olabilecek olaylar. Günde en çok biri olur; sıra kayıt biçimidir.</summary>
    public enum VenueTrouble { None, Inspector, Fight, Derby, Blackout, Tab, Racket }

    // Olaylar: zabıta, kavga, derbi, elektrik kesintisi, veresiye ve haraç. Oyuncu içerideyse kendi çözer;
    // değilse müdür ya da işçiler ilgilenir, kimse yoksa sonucu mekâna yazılır.
    public sealed partial class Venue
    {
        const int Planned = 0, Told = 1, Active = 2, Done = 3;
        public const int TroubleOdds = 55, FightDamage = 2500, DirtyFine = 4000, DearFine = 3000, GlassDamage = 6000;
        static readonly string[] customers = { "Halil", "Mustafa", "Cemil", "Şükrü", "Nail", "Hüsnü", "Vedat", "Fikret", "Rasim", "Celal" };

        public VenueTrouble Trouble => (VenueTrouble)D.trouble;
        public bool Troubled(VenueTrouble what) => D.trouble == (int)what && D.troubleStep == Active;
        /// <summary>Bugün derbi var mı (daha başlamamış olsa da)?</summary>
        public bool DerbyToday => Trouble == VenueTrouble.Derby && D.troubleStep < Done;
        /// <summary>Elektrik kesik ve jeneratör yok.</summary>
        public bool Dark => Troubled(VenueTrouble.Blackout) && !HasGear(VenueGear.Generator);
        public bool Candles { get; private set; }
        bool Restless => Dark && !Candles;
        /// <summary>Kapıda ya da kasada cevap bekleyen biri var.</summary>
        public bool Asking => Troubled(VenueTrouble.Tab) || Troubled(VenueTrouble.Racket);

        float TroubleDraw => Troubled(VenueTrouble.Derby) ? HasGear(VenueGear.Screen) ? 2.1f : .55f
            : DerbyToday && HasGear(VenueGear.Screen) && Minute > 19 * 60 ? 1.4f : Dark ? Candles ? .85f : .6f : 1;

        // Sabah: bugünün olayı ve saati belirlenir. İlk gün sakin geçer.
        void PlanTrouble()
        {
            D.trouble = 0;
            D.troubleStep = Planned;
            Candles = false;
            if (S.Data.day <= D.boughtDay || luck.Next(100) >= TroubleOdds) return;
            bool weekend = S.Data.day % 7 >= 4, threat = S.Data.day >= D.racketDay && S.Data.day > D.boughtDay + 3;
            int roll = luck.Next(100);
            if (D.kind == (int)VenueKind.Kahvehane) weekend = false; // maçlar yayın takvimindedir
            Plan(roll < 20 ? VenueTrouble.Inspector : roll < 42 ? VenueTrouble.Fight : roll < 58 ? weekend ? VenueTrouble.Derby : VenueTrouble.Blackout
                : roll < 70 ? VenueTrouble.Blackout : roll < 86 || !threat ? VenueTrouble.Tab : VenueTrouble.Racket);
        }

        /// <summary>Bugünün olayını belirler (sabah kendiliğinden seçilir).</summary>
        public void Plan(VenueTrouble what)
        {
            (int from, int to) = what switch
            {
                VenueTrouble.Inspector => (11, 17), VenueTrouble.Fight => (19, 24), VenueTrouble.Derby => (20, 20),
                VenueTrouble.Blackout => (17, 22), VenueTrouble.Tab => (14, 23), _ => (21, 24)
            };
            D.trouble = (int)what;
            D.troubleStep = Planned;
            D.troubleAt = S.Data.day * 1440f + from * 60 + luck.Next(Math.Max(1, (to - from) * 60));
            D.troubleWho = customers[luck.Next(customers.Length)];
            D.troubleSum = what == VenueTrouble.Racket ? 5000 + luck.Next(4) * 2500 : what == VenueTrouble.Tab ? 150 + luck.Next(14) * 50 : 0;
            if (what == VenueTrouble.Derby)
            {
                D.troubleStep = Told;
                S.Receive(Name, HasGear(VenueGear.Screen) ? "Bu akşam 20:00'de derbi var. Dev ekranı duyan gelir, stokları doldur."
                    : "Bu akşam 20:00'de derbi var. Ekranı olmayan yer boş kalır, haberin olsun.");
            }
        }

        void TroubleStep(float dt)
        {
            if (D.trouble == 0 || D.troubleStep == Done) return;
            if (D.troubleStep == Active) { Hold(dt); return; }
            if (Trouble == VenueTrouble.Inspector && D.troubleStep == Planned && D.clock >= D.troubleAt - 14 && D.open)
            {
                D.troubleStep = Told;
                Shout("Muhtar aradı: zabıta sokağa girmiş. Yerler ve fiyatlar düzgün olsun.");
            }
            if (D.clock < D.troubleAt) return;
            if (!D.open) { if (Minute > CloseAt - 30) D.troubleStep = Done; return; }
            D.troubleStep = Active;
            switch (Trouble)
            {
                case VenueTrouble.Inspector:
                    D.troubleEnd = D.clock + 4;
                    Shout("Zabıta içeride, etrafa bakıyor.", false);
                    break;
                case VenueTrouble.Fight:
                    var p = parties.Find(q => !q.Leaving && q.Guests.Count > 1 && q.Guests.Exists(g => g.Step is GuestStep.Having or GuestStep.Waiting));
                    if (p == null) { D.troubleStep = Planned; D.troubleAt = D.clock + 5; return; }
                    p.Fighting = p.Fought = true;
                    D.troubleEnd = D.clock + 8;
                    Shout("Masada kavga çıktı! Biri araya girmeli.");
                    break;
                case VenueTrouble.Derby:
                    D.troubleEnd = D.clock + 135;
                    Shout(HasGear(VenueGear.Screen) ? "Derbi başladı, içerisi doluyor." : "Derbi başladı. Herkes ekranı olan yere gitti.", false);
                    break;
                case VenueTrouble.Blackout:
                    D.troubleEnd = D.clock + 40 + luck.Next(50);
                    if (HasGear(VenueGear.Generator)) Shout("Sokakta elektrik kesildi, jeneratör devreye girdi.", false);
                    else
                    {
                        Candles = HasJob(StaffJob.Manager);
                        Shout(Candles ? "Elektrik kesildi. Müdür mumları yaktı." : "Elektrik kesildi! Mumları yak, müşteri huzursuz.");
                    }
                    break;
                case VenueTrouble.Tab:
                    D.troubleEnd = D.clock + 25;
                    Shout($"{D.troubleWho} abi {D.troubleSum:N0} hesabını veresiye yazdırmak istiyor.");
                    break;
                case VenueTrouble.Racket:
                    D.troubleEnd = D.clock + 30;
                    Shout($"İki adam geldi, 'koruma parası' diye {D.troubleSum:N0} istiyorlar.");
                    break;
            }
        }

        // Oyuncu içerideyse ekranda görür; değilse telefonuna yazılır.
        void Shout(string text, bool phone = true)
        {
            Tell(VenueNews.Trouble, null, D.trouble, text);
            if (!Present && phone) S.Receive(Name, text);
        }

        void Hold(float dt)
        {
            switch (Trouble)
            {
                case VenueTrouble.Fight:
                    D.rating = Math.Max(0, D.rating - .35f * dt);
                    if (D.clock < D.troubleEnd) return;
                    Fine(FightDamage, "Kavgada kırılanlar");
                    EndFight(null);
                    return;
                case VenueTrouble.Tab:
                    if (D.clock >= D.troubleEnd) AnswerTab(HasJob(StaffJob.Manager));
                    return;
                case VenueTrouble.Racket:
                    if (D.clock >= D.troubleEnd) AnswerRacket(HasJob(StaffJob.Manager) ? 2 : 1);
                    return;
            }
            if (D.clock < D.troubleEnd) return;
            D.troubleStep = Done;
            if (Trouble == VenueTrouble.Inspector) Inspect();
            else if (Trouble == VenueTrouble.Blackout) { Candles = false; Tell(VenueNews.Over, null, D.trouble, "Elektrik geldi."); }
            else Tell(VenueNews.Over, null, D.trouble, "Maç bitti.");
        }

        void Fine(int amount, string what)
        {
            int paid = (int)Math.Min(S.Data.money, amount);
            if (paid > 0) Spend(paid, what);
            D.today.fines += paid;
            D.today.notes.Add($"{what}: {paid:N0}.");
        }

        void Inspect()
        {
            bool dear = false;
            for (int i = 0; i < VenueMenu.Count; i++) dear |= OnMenu(i) && D.price[i] > VenueMenu.All[i].Price * 2;
            string text;
            if (D.dirt > FoulDirt) { Fine(DirtyFine, "Zabıta cezası"); Rate(0, 4); text = $"Zabıta: Bu ne pislik! {DirtyFine:N0} ceza."; }
            else if (dear) { Fine(DearFine, "Zabıta cezası"); Rate(20, 3); text = $"Zabıta: Bu fiyatlar fahiş. {DearFine:N0} ceza."; }
            else { Rate(100, 6); S.AddFame(4); text = "Zabıta: Tertemiz, eline sağlık. (+4 ün)"; }
            Tell(VenueNews.Over, null, D.trouble, text);
            if (!Present) S.Receive(Name, text);
        }

        // ---------- Oyuncunun cevapları ----------

        /// <summary>Kavgayı ayırır. who: araya giren çalışan, null ise kendiliğinden bitti.</summary>
        void EndFight(string who)
        {
            if (!Troubled(VenueTrouble.Fight)) return;
            D.troubleStep = Done;
            foreach (var p in parties) if (p.Fighting) { p.Fighting = false; foreach (var g in p.Guests) if (g.Step != GuestStep.Angry) { g.Step = GuestStep.Done; g.Mood -= 20; } }
            foreach (var w in crew) if (w.Task == StaffTask.Calm && w.Data.name != who) Drop(w);
            string text = who == null ? "Kavga bitti ama bardak, sandalye kalmadı." : who == "" ? "Kavgayı ayırdın. İkisi de homurdanarak çıkıyor." : $"{who} kavgayı ayırdı.";
            Tell(VenueNews.Over, null, D.trouble, text);
        }

        public bool Calm()
        {
            if (!Troubled(VenueTrouble.Fight)) return false;
            EndFight("");
            S.AddFame(1);
            return true;
        }

        public bool LightCandles()
        {
            if (!Dark || Candles) return false;
            return Candles = true;
        }

        public void AnswerTab(bool give)
        {
            if (!Troubled(VenueTrouble.Tab)) return;
            D.troubleStep = Done;
            if (give)
            {
                D.tabs.Add(new TabData { who = D.troubleWho, amount = D.troubleSum, due = S.Data.day + 2 + luck.Next(4) });
                D.rating = Math.Min(100, D.rating + 1);
            }
            else D.rating = Math.Max(0, D.rating - 1.2f);
            Tell(VenueNews.Over, null, D.trouble, give ? $"{D.troubleWho}: Allah razı olsun, ay başını bulmadan getiririm." : $"{D.troubleWho}: Bir daha da gelmem buraya!");
        }

        /// <summary>0: öde, 1: kapıyı göster, 2: polise haber ver.</summary>
        public void AnswerRacket(int choice)
        {
            if (!Troubled(VenueTrouble.Racket)) return;
            D.troubleStep = Done;
            string text;
            bool smash = false;
            if (choice == 0 && S.Data.money >= D.troubleSum)
            {
                Fine(D.troubleSum, "Haraç");
                D.racketDay = S.Data.day + 14;
                text = "Parayı aldılar. İki hafta görünmezler.";
            }
            else if (S.Title >= 3)
            {
                D.racketDay = S.Data.day + 21;
                S.AddFame(5);
                text = "Seni tanıyınca renkleri attı: 'Kusura bakma abi, bilemedik.' (+5 ün)";
            }
            else if (luck.Next(100) < (choice == 2 ? 65 : 45))
            {
                D.racketDay = S.Data.day + 10;
                text = choice == 2 ? "Polis ikisini de aldı götürdü." : "Homurdanıp gittiler. Blöfmüş.";
            }
            else
            {
                smash = true;
                D.racketDay = S.Data.day + 7;
                text = $"Gece dönüp camları indirdiler. Tamir {GlassDamage:N0} tuttu.";
            }
            if (smash)
            {
                Fine(GlassDamage, "Kırılan camlar");
                D.rating = Math.Max(0, D.rating - 4);
            }
            Tell(VenueNews.Over, null, D.trouble, text);
            if (!Present) S.Receive(Name, text);
        }

        // Veresiye defteri: günü gelen beşte dört olasılıkla getirir.
        void CollectTabs(DayBook book)
        {
            for (int i = D.tabs.Count - 1; i >= 0; i--)
            {
                var t = D.tabs[i];
                if (S.Data.day < t.due) continue;
                D.tabs.RemoveAt(i);
                if (luck.Next(100) < 80)
                {
                    S.Note("Nakit");
                    S.Data.money += t.amount;
                    Book(t.amount);
                    S.Note("Veresiye");
                    book.notes.Add($"{t.who} veresiyesini ödedi: {t.amount:N0}.");
                }
                else book.notes.Add($"{t.who} ortadan kayboldu, {t.amount:N0} veresiye battı.");
            }
        }
    }
}
