using System;
using System.Collections;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Okey.Game
{
    /// <summary>
    /// Kariyer modu: ev, sokak ve kıraathane arasında geçen dört hafta. Kurallar CareerState'tedir;
    /// burası kaydı tutar, saati yürütür, masaya oturtur ve kaldırır.
    /// </summary>
    internal static class CareerMode
    {
        const string SaveKey = "okey_kariyer_v1", BestKey = "okey_kariyer_rekor";
        internal const float MinutesPerSecond = .5f; // dolaşırken bir gerçek saniyede geçen oyun dakikası

        public static CareerState State { get; private set; }
        public static bool Active => runner;
        /// <summary>Kıraathane masasında gerçek oyun açık (Board bu sırada dünya merkezindedir).</summary>
        public static bool AtTable => Active && runner.Table >= 0;
        /// <summary>Kahvehanede değil, kumar salonunda oturuluyor (Room salon mobilyası kurar).</summary>
        internal static bool InSalon => AtTable && runner.Tables[runner.Table].Venue is CareerVenue.Cellar or CareerVenue.RiskRich or CareerVenue.RiskVip;
        internal static bool Volatile; // görsel doğrulama çalıştırması oyuncunun kaydına dokunmaz
        internal static string Kept = ""; // denemenin kendi kaydı: çıkıp yeniden girmek bununla sınanır
        static CareerRunner runner;
        static string slot;                // ortak mahallenin kaydı; tek kişilik kariyerde null
        internal static bool InTown => slot != null || TownLife.Shared;
        /// <summary>Evin gösterdiği eşyanın sahibi: misafirlikte arkadaşın görünüşü, yoksa kendi kariyerimiz.</summary>
        internal static CareerState HomeState { get => visited ?? State; set => visited = value; }
        internal static bool Guest => visited != null;
        static CareerState visited;

        // ---------- Kayıt ----------

        internal static CareerState Peek(string from = SaveKey)
        {
            string json = Volatile ? Kept : PlayerPrefs.GetString(from, "");
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var data = JsonUtility.FromJson<CareerData>(json);
                return data == null ? null : new CareerState(data);
            }
            catch (ArgumentException) { return null; }
        }

        /// <summary>Kariyeri en az bir kez bitirmiş oyuncunun en yüksek puanı; zor oynayış bununla açılır.</summary>
        internal static int Best => Volatile ? State?.Data.bestScore ?? 0 : PlayerPrefs.GetInt(BestKey, 0);

        /// <summary>Masadan başka yerde kazanılan para (televizyondaki yarışma): cüzdan yazısı yenilenir, kayıt alınır.</summary>
        internal static void Paid()
        {
            if (runner) runner.MoneyChanged();
            Save();
        }

        internal static void Save()
        {
            if (State == null || Volatile || Application.isBatchMode) return;
            // Mahalledeki kariyerin kaydı ayrıdır; en yüksek puan tek başına oynanandan sayılır.
            if (slot == null && State.Data.bestScore > PlayerPrefs.GetInt(BestKey, 0)) PlayerPrefs.SetInt(BestKey, State.Data.bestScore);
            PlayerPrefs.SetString(slot ?? SaveKey, JsonUtility.ToJson(State.Data));
            PlayerPrefs.Save();
        }

        // ---------- Başlatma ve çıkış ----------

        /// <summary>Ev açıldıktan sonra çağrılır (Interface.EnterCareer).</summary>
        internal static void Begin(Interface ui, bool fresh, int level = 0)
        {
            State = (fresh ? null : Peek()) ?? CareerState.New(level);
            Run(ui, null);
        }

        /// <summary>Ortak mahallede kendi kariyerimiz: kayıt mahalleye özeldir, gün ve saat kurucudan gelir.</summary>
        internal static void BeginTown(Interface ui, TownLife town, bool again)
        {
            slot = "okey_ortak_" + town.Id;
            var saved = again ? null : Peek(slot);
            bool fresh = saved == null || saved.Phase == CareerPhase.Lost;
            State = fresh ? CareerState.New(0) : saved;
            int missed = State.EnterTown(town.Day, town.Minute, fresh);
            Run(ui, missed > 0 ? $"Sen yokken {missed} gün geçti; {Interface.Cash((long)State.DailyIncome * missed)} harçlığın birikti." : null);
        }

        /// <summary>Arkadaşın ortak dünyası: ev, dükkân, araç ve borç onunkiyle birdir; cebimiz ve kartımız burada saklanır.</summary>
        internal static void BeginWorld(Interface ui, TownLife town, string[] world)
        {
            slot = "okey_ortak_" + town.Id;
            State = town.Seat(Peek(slot)?.Data, world, out int missed);
            Run(ui, missed > 0 ? $"Sen yokken {missed} gün geçti; {Interface.Cash((long)State.DailyIncome * missed)} harçlığın birikti." : null);
        }

        static void Run(Interface ui, string note)
        {
            visited = null;
            runner = HouseMode.Root.gameObject.AddComponent<CareerRunner>();
            if (State.Seated)
            {
                // Oyun masadayken kapanmış: bahis masada kaldı.
                note = $"Geçen sefer masadan kalkmadan çıkmıştın; {Interface.Cash(State.Data.pendingStake)} bahis masada kaldı.";
                State.Forfeit();
            }
            Save();
            runner.Setup(ui, note);
        }

        internal static void End()
        {
            if (!Active) return;
            Save();
            runner.Close();
            runner = null;
            slot = null;
            visited = null;
        }

        // ---------- Dışarıdan çağrılanlar ----------

        internal static void Sleep()
        {
            if (!runner) return;
            runner.Settle();
            // Ortak mahallede yatağa girilir; herkes yatınca sabah olur.
            if (TownLife.On) { if (!runner.Busy) TownLife.Current.Bed(!TownLife.Current.InBed); }
            else runner.Night(true);
        }

        internal static void OpenBus()
        {
            if (Active && !runner.Busy) runner.Ui.CareerBusPanel();
        }

        internal static void TalkToKeeper(Bystander keeper) => runner.TalkToKeeper(keeper);

        /// <summary>Masadan gelen her görünüm: maç bittiyse sonucu bir kez cebe işler.</summary>
        internal static void Watch(Snapshot v) => runner.Watch(v);

        /// <summary>Okey ve pişti masası kasayı 10.000'den başlatır; ekranda kariyer parası görünsün.</summary>
        internal static void ShowPocket(Snapshot v)
        {
            // Dama ve zar/tahta masaları oyuncunun getirdiği parayla açılır; onlara dokunulmaz.
            if (!v.IsParlor && !v.IsCasino && v.game != RoomRules.Dama && (uint)v.me < v.chairs.Length) v.chairs[v.me].wallet += runner.WalletShift;
        }

        /// <summary>Arkadaşlarla kurulan masada başlama bekleniyor: henüz sokakta, evde ya da mekândayız.</summary>
        internal static bool Waiting => AtTable && runner.Waiting;
        /// <summary>Masada arkadaşlar da var (ya da bekleniyor).</summary>
        internal static bool Shared => AtTable && runner.Shared;
        internal static void Gathered(Snapshot v) => runner.Gathered(v);
        /// <summary>İlk el dağıtılıyor: bekleme kâğıdı kapanır, dünya masanın çevresine alınır.</summary>
        internal static void Opening() { if (AtTable) runner.Opening(); }
        /// <summary>Masayı kuran kalktı ya da hat koptu: yatırılan bahis geri gelir.</summary>
        internal static void Dropped() => runner.Dropped = true;

        internal static int PocketAtTable => runner.Pocket;
        /// <summary>Oturulan masadaki müdavim (CareerRegulars.All sırası), yoksa -1.</summary>
        internal static int RegularAtTable => AtTable ? runner.Tables[runner.Table].Regular : -1;
        internal static bool AtRematch => AtTable && runner.AtRematch;
        /// <summary>Karşıya oturacak tanıdık kişi: müdavim, şampiyonadaki rakip, koğuşun ağası ya da rakip patron.</summary>
        internal static Chair GuestAtTable => !AtTable ? null : RegularAtTable >= 0 && CareerRegulars.All[RegularAtTable] is var who
            ? new Chair { name = who.Name, avatar = who.Style, look = Cosmetics.Of(who) } : runner.BoutGuest ?? runner.ChallengerGuest;
        internal static bool Rematch(int stake) => runner.Rematch(stake);

        /// <summary>Bağlantı kapandı: menü yerine kıraathaneye dönülür.</summary>
        internal static void TableClosed(bool started) => runner.StandUp(started);
    }

    internal sealed class CareerRunner : MonoBehaviour
    {
        Interface ui;
        CareerSky sky;
        CareerState S => CareerMode.State;
        internal int Table { get; private set; } = -1;
        internal int WalletShift { get; private set; }
        internal int Pocket { get; private set; }
        bool busy, waitNewMatch;
        float saveAt;
        int shownMinute = -1, warned = -1;

        readonly List<CareerTable> tables = new();
        internal IReadOnlyList<CareerTable> Tables => tables;
        internal int LastFame { get; private set; } // son maçın getirdiği ün
        internal bool Busy => busy || held || places is { Ready: false };
        bool held; // baskın ya da kapıdan çevrilme: saat durur, masaya oturulmaz
        internal void Hold(bool on) => held = on;
        internal CareerSky Sky => sky;
        /// <summary>Kamera masasında ya da krupiyelikte: saat akar, telefon ve defter açılmaz.</summary>
        internal bool AtWork;
        CareerPlaces places;
        internal CareerPlaces Places => places;
        internal CareerErrands Errands { get; private set; }
        internal CareerHome Home { get; private set; }
        internal CareerStory Story { get; private set; }
        internal CareerDoor Door { get; private set; }
        internal CareerVenues Venues { get; private set; }
        internal Phone Phone { get; private set; }
        internal CareerNeeds Needs { get; private set; }
        bool rematch; // masadaki maç müdavimin rövanşı
        internal Interface Ui => ui;

        internal void Setup(Interface owner, string note)
        {
            ui = owner;
            var layout = HouseMode.Layout;
            sky = gameObject.AddComponent<CareerSky>();
            sky.Setup(layout, HouseMode.Eye);
            for (int i = 0; i < layout.TeaTables.Count; i++)
            {
                int table = i;
                var spot = Kiraathane.Tables[i];
                Add(new CareerTable
                {
                    Game = spot.game, Venue = CareerVenue.Cicek, Spot = layout.TeaTables[i],
                    At = Kiraathane.Center + Quaternion.Euler(0, Kiraathane.Yaw, 0) * new Vector3(spot.play.x, 0, spot.play.y),
                    Yaw = Kiraathane.Yaw + spot.playYaw,
                    Clear = seated => Kiraathane.ClearFor(layout, table, seated)
                });
            }
            ui.BuildCareer();
            places = new CareerPlaces(this, layout);
            Errands = gameObject.AddComponent<CareerErrands>();
            Errands.Init(this, layout);
            Home = gameObject.AddComponent<CareerHome>();
            Home.Init(this, layout);
            Story = gameObject.AddComponent<CareerStory>();
            Story.Init(this, layout);
            Door = gameObject.AddComponent<CareerDoor>();
            Door.Init(this, layout);
            Needs = gameObject.AddComponent<CareerNeeds>();
            Needs.Init(this, layout);
            CareerTrips.Begin(transform);
            Phone = gameObject.AddComponent<Phone>();
            Phone.Init(this);
            Venues = gameObject.AddComponent<CareerVenues>();
            Venues.Init(this);
            SportHall.AddTables(this);
            places.Join();
            if (S.Living != HomeKind.Flat && S.Place == S.HomePlace) WakeHome(); // satın aldığı evde uyanır
            else if (S.Place != CareerPlace.Home) places.Enter(S.Place); // kayıt başka semtte kalmış
            sky.Snap(S.Data.minute);
            Refresh();
            if (!S.Running) ui.CareerEndPanel();
            else if (note == null && !S.Data.introSeen)
            {
                S.Data.introSeen = true;
                CareerMode.Save();
                ui.CareerIntro();
            }
            else if (note != null) ui.Toast(note);
            else ui.Toast(S.Free ? $"{S.DayName}, saat {S.Clock}. Borcun yok." : $"{S.DayName}, saat {S.Clock}. Borca {S.DaysLeft} gün var.");
        }

        /// <summary>Masayı yazısız ve tuşsuz kaydeder; oturma kâğıdını yeri kendi açar.</summary>
        internal int Place(CareerTable table)
        {
            tables.Add(table);
            return tables.Count - 1;
        }

        internal void Add(CareerTable table)
        {
            int index = Place(table);
            var spot = table.Spot.gameObject.AddComponent<HouseInteractable>();
            if (table.Bout != Bout.None)
            {
                spot.DynamicPrompt = table.Prompt;
                spot.Use = () => { if (!Busy) ui.BoutPanel(table.Bout); };
                return;
            }
            string game = RoomRules.GameNames[table.Game];
            bool casino = RoomRules.IsCasinoGame(table.Game);
            string sit = RoomRules.IsSportGame(table.Game) ? Interface.CareerSportName(table) + " oyna" : table.Regular < 0 ? game + " masasına otur" : $"{CareerRegulars.All[table.Regular].Name} ile {game} oyna";
            spot.DynamicPrompt = () => TownLife.On && TownLife.Current.At(S.Place, table.At) is { } open ? $"{TownLife.Current.NameOf(open.owner)} seni {RoomRules.GameNames[open.game]} masasına bekliyor"
                : !S.IsOpen(table.Venue) ? S.ClosedReason(table.Venue)
                : CareerState.IsDice(table.Game) && S.DiceLeft == 0 ? game + ": bugünlük zar hakkın bitti"
                : table.Venue == CareerVenue.RiskVip && !S.CanEnterVip ? "VIP masa: yalnızca davetliler"
                : casino && S.Purse < S.CasinoMinimum(table.Game, table.Venue) ? $"{game}: en az {Interface.Cash(S.CasinoMinimum(table.Game, table.Venue))}{(S.InRisk ? " fiş" : "")} ister"
                : table.Regular >= 0 && S.WantsRematch(table.Regular, out _) ? sit + " (rövanş)" : sit;
            spot.Use = () => { if (!Busy) ui.CareerSitPanel(index); };
        }

        internal void Close()
        {
            StopAllCoroutines();
            ui.CityLoadGone();
            Phone.Close(true);
            ClosePc();
            HouseHud.CloseModal();
            ui.ClearCareer();
        }

        void Refresh()
        {
            shownMinute = (int)S.Data.minute;
            Home.Refresh();
            ui.CareerHud();
        }

        /// <summary>Dört ödemeyi yapan oyuncu aynı evde, borçsuz sürdürür.</summary>
        internal void KeepGoing()
        {
            S.Continue();
            MoneyChanged();
            HouseInteraction.Instance?.Stand();
        }

        internal void MoneyChanged()
        {
            CareerMode.Save();
            Refresh();
        }

        /// <summary>Mobil oyunda para döndü: her tur yerine en çok üç saniyede bir yazılır.</summary>
        internal void Touched() => saveAt = Mathf.Min(saveAt, Time.unscaledTime + 3);

        float badgeAt;

        // Başarımlar saniyede bir sayılır; masadayken de verilir.
        void Badges()
        {
            if (Time.unscaledTime < badgeAt) return;
            badgeAt = Time.unscaledTime + 1;
            var won = S.NewBadges();
            if (won.Count == 0) return;
            foreach (int i in won) Debug.Log($"OKEY kariyer başarım {CareerBadges.All[i].Name}, {S.BadgeCount}/{CareerBadges.All.Length}");
            CareerMode.Save();
            Home.Trophies();
            ui.CareerHud();
            ui.BadgesWon(won);
        }

        void Update()
        {
            // Şehir kurulurken saat ve tuşlar bekler.
            if (!places.Ready) { sky.Apply(S.Data.minute); return; }
            Badges();
            if (Phone.IsOpen && (Table >= 0 || Busy || !S.Running)) Phone.Close(true);
            if (pc && (Table >= 0 || Busy || !S.Running)) ClosePc();
            bool dawn = TownLife.On && TownLife.Current.Day > S.Data.day;
            if (dawn && Table < 0 && DecorEditor.Current) DecorEditor.Current.Finish();
            if (Table >= 0 && TownLife.Shared) Venues.Keep();
            if (Table >= 0 || Busy || !S.Running) return;
            if (dawn) { Dawn(); return; }
            var keys = Keyboard.current;
            if (keys != null && !ui.Typing && !pc && !AtWork && !CityFight.On)
            {
                if (keys.tabKey.wasPressedThisFrame) ui.ToggleCareerBook();
                if (keys.tKey.wasPressedThisFrame) { if (S.InCell) ui.Toast("Telefonun emanette. Sabah çıkarken geri verirler."); else Phone.Toggle(); }
                if (keys.yKey.wasPressedThisFrame) ui.ToggleTown();
                if (keys.lKey.wasPressedThisFrame && !HouseHud.Paused) { TodoHud.On = !TodoHud.On; ui.Toast(TodoHud.On ? "Yapılacaklar listesi açık." : "Yapılacaklar listesi kapalı. L ile geri gelir, telefonda hep durur."); }
                if (keys.cKey.wasPressedThisFrame) { if (S.InCell) ui.Toast("Çantan emanette. Sabah çıkarken geri verirler."); else ui.ToggleBag(); }
                if (keys.hKey.wasPressedThisFrame)
                {
                    if (keys.ctrlKey.isPressed && keys.shiftKey.isPressed) ui.ToggleCareerCheat();
                    else if (!keys.ctrlKey.isPressed) GoHome();
                }
            }
            // Telefona ya da bilgisayara bakarken saat akmaya devam eder.
            // Ortak mahallede saat kimseyi beklemez: defter açıkken de yürür.
            if (HouseHud.Paused && !Phone.IsOpen && !pc && !AtWork && !TownLife.On) return;
            Courier();

            places.Tick();
            // Yolda saat yavaşlar: şehirde gezmek günü yemesin.
            bool morning = S.Pass(Time.deltaTime * CareerMode.MinutesPerSecond * (OnRoad ? CareerState.RoadPace : 1));
            Venues.Tick();
            if (S.TitleTick())
            {
                MoneyChanged();
                TitleTurned?.Invoke();
            }
            Door.Tick(S.Place == CareerPlace.Home && InFlat && !Visiting);
            if (Visiting && !InFlat) TownLife.Current.VisitOver();
            sky.Apply(S.Data.minute);
            if ((int)S.Data.minute != shownMinute) Refresh();
            Warn();
            if (Time.unscaledTime >= saveAt)
            {
                saveAt = Time.unscaledTime + 15;
                CareerMode.Save();
            }
            if (morning) Night(false);
        }

        // ---------- Bilgisayar ----------

        BigScreen pc;
        internal BigScreen Pc => pc;

        /// <summary>Evdeki bilgisayar: telefondaki hesapla aynı oyunlar, büyük ekranda.</summary>
        internal void OpenPc()
        {
            if (pc || Busy || Table >= 0 || !S.Running || HouseHud.Paused) return;
            pc = BigScreen.Open(S.Mobile, Phone.Bank(), ClosePc, Touched);
            HouseHud.OpenModal(pc.App.Back, true);
            ScreenSound.Play("ac");
        }

        void ClosePc()
        {
            if (!pc) return;
            pc.Close();
            pc = null;
            HouseHud.CloseModal();
            CareerMode.Save();
        }

        // Sipariş edilen telefon bulunulan yere gelir.
        void Courier()
        {
            if (S.InCell) return; // emanetteki telefon koğuşa getirilmez
            int model = S.ArrivedPhone();
            if (model < 0) return;
            Phone.Close();
            MoneyChanged();
            ScreenSound.Play("zil", .8f);
            ui.Toast($"Kurye geldi: {PhoneShop.Models[model].Name} artık senin. T ile aç.");
        }

        // Kapanışa yakın ve ödemeden önceki gece birer kez hatırlatır.
        void Warn()
        {
            if (S.InCell) return;
            int stage = S.Data.minute >= CareerState.CloseMinute ? 3 : S.Data.minute >= CareerState.CloseMinute - 60 ? 2
                : S.Data.minute >= 20 * 60 && !S.Free && S.DaysLeft == 1 && S.Payable + S.DailyIncome < S.Owed ? 1 : 0;
            int key = S.Data.day * 4 + stage;
            if (stage == 0 || key <= warned) return;
            warned = key;
            ui.Toast(stage switch
            {
                1 => $"Yarın sabah ödeme var: daha {Interface.Cash(S.Owed - S.Payable - S.DailyIncome)} lazım.",
                2 => "Kıraathane bir saate kadar kapanıyor.",
                _ => "Kıraathane kapandı. Eve gidip yatakta uyuyabilirsin."
            });
        }

        /// <summary>Üç mekân da alınınca bir kez oynanan büyük final.</summary>
        internal void Finale()
        {
            if (Busy || Table >= 0 || !S.Running || AtWork || !S.FinaleReady) return;
            Phone.Close(true);
            GrandFinale.Begin(this);
        }

        // ---------- Yolculuk ----------

        internal void Travel(CareerPlace to, bool cab = false)
        {
            if (!Busy && Table < 0 && S.Running && to != S.Place) StartCoroutine(Ride(to, cab));
        }

        /// <summary>Motorun üstünde ya da semtleri bağlayan sokaklarda mı?</summary>
        internal bool OnRoad
        {
            get
            {
                if (TownLife.On || !places.Joined) return false;
                if (CityRides.Riding != null) return true;
                var p = HouseMode.Root.InverseTransformPoint(HouseMode.Walker.transform.position);
                return RichCity.Between(p.x, p.z);
            }
        }

        static bool Visiting => TownLife.On && TownLife.Current.Visiting >= 0;
        internal static bool InFlat
        {
            get
            {
                var p = HouseMode.Root.InverseTransformPoint(HouseMode.Walker.transform.position);
                return Mathf.Abs(p.x) < 6.1f && Mathf.Abs(p.z) < 4.6f && p.y is > -.6f and < 2.4f || BackRoom.Holds(p);
            }
        }

        /// <summary>Oturulan evin içinde mi: eski daire ya da satın alınan ev.</summary>
        internal static bool AtHome
        {
            get
            {
                var s = CareerMode.State;
                if (BackRoom.Current && BackRoom.Current.Away && !Visiting) return true; // kendi evinin arka odasında
                if (s.Place != s.HomePlace || Visiting) return false;
                return s.Living == HomeKind.Flat ? InFlat : CityHomes.Inside(s.Living, HouseMode.Root.InverseTransformPoint(HouseMode.Walker.transform.position));
            }
        }

        /// <summary>Kapıdan başka bir yere geçilir: ekran bir an kararır, yol sürmez.</summary>
        internal void Pass(CareerPlace to, Vector3 at, float yaw)
        {
            if (Busy || Table >= 0) return;
            StartCoroutine(Go());

            IEnumerator Go()
            {
                busy = true;
                HouseHud.SetPrompt("");
                HouseInteraction.Instance?.Stand();
                yield return ui.CareerFade(1, .3f);
                S.Stroll(to);
                places.WakeAt(to, at, yaw);
                sky.Snap(S.Data.minute);
                Refresh();
                yield return null;
                yield return null;
                yield return ui.CareerFade(0, .35f);
                busy = false;
            }
        }

        // Oyuncu oturduğu evin yatağının başında ayağa kalkar.
        void WakeHome()
        {
            if (S.Living == HomeKind.Flat) { places.Enter(CareerPlace.Home, true); return; }
            var (at, yaw) = CityHomes.Bed(S.Living);
            places.WakeAt(S.HomePlace, at, yaw);
        }

        /// <summary>Yattığı ev artık evidir: H tuşu oraya götürür, sabah orada uyanır.</summary>
        internal void Settle()
        {
            if (Visiting) return;
            var kind = CityHomes.At(HouseMode.Root.InverseTransformPoint(HouseMode.Walker.transform.position));
            if ((kind != HomeKind.Flat || S.Place == CareerPlace.Home && InFlat) && S.MoveTo(kind)) CareerMode.Save();
        }

        /// <summary>H tuşu: bulunulan yerden doğruca eve. Evin semtindeyken bedava; başka semtten durağa inmeden otobüs (gece taksi) parası kesilir, araba varsa yol bedava.</summary>
        internal void GoHome()
        {
            if (Busy || Table >= 0 || !S.Running || AtWork || HouseHud.Paused && !Phone.IsOpen || DecorEditor.Current) return;
            if (AtHome) { ui.Toast("Zaten evdesin."); return; }
            if (S.InCell) { ui.Toast("Kapı kilitli. Nöbetçiye seslen ya da sabahı bekle."); return; }
            Phone.Close(true);
            StartCoroutine(S.Place == S.HomePlace ? Walk() : Ride(S.HomePlace, false, true));

            IEnumerator Walk()
            {
                busy = true;
                HouseHud.SetPrompt("");
                HouseInteraction.Instance?.Stand();
                yield return ui.CareerFade(1, .6f, "Eve yürüyorsun…");
                if (Visiting) TownLife.Current.VisitOver();
                WakeHome();
                for (int i = 0; i < 4; i++) yield return null;
                yield return ui.CareerFade(0, .6f);
                busy = false;
                ui.Toast($"Evindesin, saat {S.Clock}.");
            }
        }

        IEnumerator Ride(CareerPlace to, bool cab, bool indoors = false)
        {
            busy = true;
            string how = cab ? "Taksiyle" : S.OwnsCar ? "Arabanla" : S.BusRuns ? "Otobüsle" : "Taksiyle";
            HouseHud.SetPrompt("");
            HouseInteraction.Instance?.Stand();
            if (to == CareerPlace.RiskRich) SalonBand.Compose();
            yield return ui.CareerFade(1, .8f, $"{how} gidiyorsun…\n{CareerState.PlaceNames[(int)to]}");
            yield return new WaitForSecondsRealtime(.5f);
            int fare = cab ? S.CabPrice : S.RideFare;
            if (cab ? S.Cab(to) : S.Ride(to))
            {
                if (indoors) WakeHome(); else places.Enter(to);
                CareerMode.Save();
                sky.Snap(S.Data.minute);
                Refresh();
                Debug.Log($"OKEY kariyer yolculuk {to} ücret={fare} saat={S.Clock} para={S.Money}");
            }
            // Mekânın ilk kareleri karanlıkta çizilsin.
            for (int i = 0; i < 4; i++) yield return null;
            yield return ui.CareerFade(0, .8f);
            busy = false;
            ui.Toast($"{CareerState.PlaceNames[(int)to]}, saat {S.Clock}" + (fare > 0 ? $". Yol parası {Interface.Cash(fare)}." : "."));
        }

        // ---------- Katalog siparişi ----------

        internal void Deliver(int id)
        {
            if (Busy || Table >= 0) return;
            if (!S.CanOrder(id, out var why)) { ui.Toast(why); return; }
            StartCoroutine(Deliver());

            IEnumerator Deliver()
            {
                busy = true;
                var item = CareerGoods.All[id];
                HouseHud.SetPrompt("");
                HouseInteraction.Instance?.Stand();
                yield return ui.CareerFade(1, .7f, item.Kind switch
                {
                    GoodsKind.Repair => "Ustalar çalışıyor…",
                    GoodsKind.Furniture => "Nakliyeciler merdivende…",
                    GoodsKind.Car => "Noterde imzalar atılıyor…",
                    GoodsKind.Pet => "Kapıda bir misafir var…",
                    _ => "Paketin yolda…"
                } + "\n" + item.Name);
                S.Order(id, out _);
                CareerMode.Save();
                sky.Snap(S.Data.minute);
                Refresh();
                Debug.Log($"OKEY kariyer sipariş {item.Name} para={S.Money} saat={S.Clock}");
                yield return new WaitForSecondsRealtime(.9f);
                yield return ui.CareerFade(0, .8f);
                busy = false;
                ui.Toast(id switch
                {
                    CareerGoods.Car => "Araban durağın yanında duruyor. Artık yol parası yok.",
                    CareerGoods.Cat => "Kedi içeri girdi, evi kokluyor.",
                    CareerGoods.Dog => "Köpek kuyruğunu sallıyor. Kapıda seni karşılayacak.",
                    CareerGoods.Suit => "Takım elbise yatak odasındaki askıda.",
                    CareerGoods.Watch => "Saat şifonyerin üstünde, kutusunda.",
                    _ => $"{item.Name}: tamam. Saat {S.Clock}."
                });
            }
        }

        // ---------- Ocakçı Hamdi ----------

        static readonly string[] KeeperLines =
        {
            "Hoş geldin. Çayın yolda, sen masanı seç.",
            "Hoca Nazmi'yle oynayacaksan acele etme, o hiç etmez.",
            "Temel yine balıkları anlatıyor. Sen tahtaya bak.",
            "WC'deki son kabin mi? Arızalı. Yıllardır arızalı, sen karışma.",
            "Alt kat mı? Bizde alt kat yok. Adını duyurmamış birine hiç yok.",
            "Dün gece yine şık beyler geldi, kahve içmeden kayboldular.",
        };
        int keeperLine = -1;

        internal void TalkToKeeper(Bystander keeper)
        {
            keeper.Speak(3.2f);
            if (S.Quest == CareerQuest.Parcel && S.Data.questStep == 1)
            {
                S.StepQuest(CareerQuest.Parcel);
                CareerMode.Save();
                ui.Toast("Hamdi: Cemal Dayı'ya selam söyle, çay harmanını bekliyordum. Karşılığı onda.");
                return;
            }
            if (Story.Hamdi(keeper)) return;
            keeperLine = (keeperLine + 1) % KeeperLines.Length;
            ui.CounterPage("Hamdi'nin Ocağı", KeeperLines[keeperLine], Dishes.TeaHouse);
        }

        // ---------- Masaya oturma ----------

        internal int Level { get; private set; } = -1; // seviyeli rakiple oturulduysa seviyesi (Challengers)
        internal int Playing => playing;

        /// <summary>Beceri masasına seçilen rakiple oturur; bahis rakibin kendi bahsidir.</summary>
        internal void Face(int table, int game, int level)
        {
            if (Busy || Table >= 0) return;
            if (!S.CanFace(game, level, out var why, tables[table].Venue)) { ui.Toast(why); return; }
            Level = level;
            StartCoroutine(SitDown(table, game, Challengers.StakeOf(game, level)));
        }

        internal Chair ChallengerGuest
        {
            get
            {
                if (Level < 0) return null;
                var c = Challengers.Of(playing, Level);
                return new Chair { name = c.Name, avatar = c.Style, look = Cosmetics.Set(Cosmetics.Set(0, Cosmetics.Slot.Outfit, c.Outfit), Cosmetics.Slot.Hair, c.Hair) };
            }
        }

        int playing;                     // masada oynanan oyun: boş masada masanın kendi oyunundan başkası seçilebilir

        internal void Sit(int table, int stake, int choice = -1)
        {
            if (Busy || Table >= 0) return;
            var spot = tables[table];
            int game = choice >= 0 ? choice : spot.Game;
            string why;
            if (RoomRules.IsCasinoGame(game) ? !S.CanJoin(game, spot.Venue, out why) : !S.CanPlay(game, stake, out why, spot.Venue)) { ui.Toast(why); return; }
            StartCoroutine(SitDown(table, game, stake));
        }

        /// <summary>Kendi kahvehanemizde turnuva maçı: bahis yok, tek parti, sonucu turnuvanın tablosuna yazılır.</summary>
        internal void SitCup(int table, Venue v)
        {
            if (Busy || Table >= 0) return;
            if (!S.CanSitCup(v, out var why)) { ui.Toast(why); return; }
            cup = v;
            StartCoroutine(SitDown(table, v.Cup.game, CareerState.CupToken));
        }
        Venue cup;                       // oturulan turnuva maçının mekânı
        internal bool CupTable => cup != null || bout != Bout.None;
        internal string CupLine { get; private set; }

        // ---------- Özel maçlar: şampiyona, koğuş, düello ----------

        Bout bout;                       // masada oynanan özel maç
        internal Bout BoutNow => bout;
        internal Action TitleTurned;     // şampiyonada tur döndü: meydandaki sahne ve tablo yenilenir

        internal void SitBout(Bout b)
        {
            // Turnuva salonun kendi masasında oynanır, öbürlerinin ayrı masası vardır.
            int table = b == Bout.Open ? tables.FindIndex(t => t.Venue == CareerVenue.Salon && t.Game == S.OpenGame && t.Variant == 0) : tables.FindIndex(t => t.Bout == b && t.Spot.gameObject.activeInHierarchy);
            if (Busy || Table >= 0 || table < 0) return;
            if (!S.CanSitBout(b, out var why)) { ui.Toast(why); return; }
            bout = b;
            StartCoroutine(SitDown(table, S.BoutGame(b), S.BoutStake(b)));
        }

        internal string BoutExit => bout switch { Bout.Title => "Meydana Dön", Bout.Cell => "Koğuşa Dön", Bout.Duel => "Masadan Kalk", _ => "Salona Dön" };

        string BoutOpening => bout switch
        {
            Bout.Title => $"{CareerState.TitleRounds[S.City.round]}\n{S.TitleRival} karşına oturdu…",
            Bout.Cell => "Dilaver Ağa taşları karıştırıyor…",
            Bout.Open => $"{CareerState.OpenRounds[S.Cup.round]}\n{S.OpenRival} seni bekliyor…",
            _ => $"{CareerState.RivalName} zarları uzattı…\nOrtada {Interface.Cash(S.BoutStake(bout))} var."
        };

        // Sonuç defterine işlenmeden önce yazılır: tur ve rakip sonra değişir.
        string BoutLine(int net)
        {
            int round = S.City.round, stake = S.BoutStake(Bout.Duel);
            string rival = bout == Bout.Open ? S.OpenRival : S.TitleRival;
            return bout switch
            {
                Bout.Open when net >= 0 => S.Cup.round == 2 ? "Turnuvanın birincisi sensin!" : $"Tur senin! Sırada {CareerState.OpenRounds[S.Cup.round + 1].ToLower(Turkish)} var",
                Bout.Open => S.Cup.round == 2 ? $"Kupayı {rival} aldı" : $"{rival} seni eledi",
                Bout.Title when net >= 0 => round == 3 ? "Şehrin şampiyonu sensin!" : $"Tur senin! Sırada {CareerState.TitleRounds[round + 1].ToLower(Turkish)} var",
                Bout.Title => round == 3 ? $"Kupayı {rival} kaldırdı" : $"{rival} seni eledi",
                Bout.Cell when net > 0 => S.CellHalf ? $"Dilaver Ağa sözünü tuttu: +{Interface.Cash(S.Cell.fine / 2)}" : S.Cell.wins == 1 ? "Nuri kulağına bir kaçış tüyosu fısıldadı" : "El senin, koğuş şenlendi",
                Bout.Cell => "Ağa taşı bırakmadı. Gece uzun, bir el daha olur",
                _ => net > 0 ? $"Kâzım'dan {Interface.Cash(stake)} aldın" : net < 0 ? $"Kâzım {Interface.Cash(stake)} götürdü" : "Berabere, bahisler geri alındı"
            };
        }
        static readonly System.Globalization.CultureInfo Turkish = new("tr-TR");

        internal Chair BoutGuest
        {
            get
            {
                if (bout == Bout.None) return null;
                var (style, outfit, hair) = bout switch
                {
                    Bout.Cell => (CellMates.All[0].Style, CellMates.All[0].Outfit, 0),
                    Bout.Duel => (Parlak.Style, Parlak.Outfit, 0),
                    _ => TitleStage.LookOf(S.BoutRival(bout))
                };
                return new Chair { name = S.BoutRival(bout), avatar = style, look = Cosmetics.Set(Cosmetics.Set(0, Cosmetics.Slot.Outfit, outfit), Cosmetics.Slot.Hair, hair) };
            }
        }

        // ---------- Arkadaşlarla aynı masa ----------

        bool shared, waiting, away;      // arkadaşlarla kurulan masa; başlaması bekleniyor; dünya masanın çevresine alındı
        internal bool Shared => shared;
        internal bool Waiting => waiting;
        internal bool Dropped;           // masayı kuran kalktı ya da hat koptu: bahis yanmaz
        CareerTable floating;            // yerinde bizde masa olmayan arkadaş masası
        int floatingIndex = -1;

        /// <summary>Bu noktada masa kurup arkadaşları çağırır; boş koltuklar başlarken dolar.</summary>
        internal void HostTable(int table, int stake, int game)
        {
            if (Busy || Table >= 0 || !TownLife.On) return;
            if (!MaySit(game, stake, tables[table].Venue)) return;
            StartCoroutine(Gather(table, game, stake, null));
        }

        /// <summary>Arkadaşın kurduğu masaya oturur.</summary>
        internal void JoinTable(TownTable t)
        {
            if (Busy || Table >= 0 || !TownLife.On || !TownLife.Current.AtTable(t)) return;
            if (!MaySit(t.game, t.stake, (CareerVenue)t.venue)) return;
            StartCoroutine(Gather(Find(t), t.game, t.stake, t));
        }

        bool MaySit(int game, int stake, CareerVenue venue)
        {
            if (RoomRules.IsCasinoGame(game) ? S.CanJoin(game, venue, out var why) : S.CanPlay(game, stake, out why, venue)) return true;
            ui.Toast(why);
            return false;
        }

        int Find(TownTable t)
        {
            var venue = (CareerVenue)t.venue;
            if (venue == CareerVenue.Own) return Venues.Guest(t);
            if (venue == CareerVenue.Ev && BackRoom.Current.Guest(t) is >= 0 and var mine) return mine;
            for (int i = 0; i < tables.Count; i++)
                if (i != floatingIndex && tables[i].Venue == venue && tables[i].Bout == Bout.None && (tables[i].At - t.at).sqrMagnitude < .3f) return i;
            if (floatingIndex < 0)
            {
                floatingIndex = tables.Count;
                tables.Add(floating = new CareerTable { Spot = transform });
            }
            (floating.Game, floating.Variant, floating.Venue, floating.At, floating.Yaw) = (t.game, t.variant, venue, t.at, t.yaw);
            return floatingIndex;
        }

        // Bahis konur, bağlantı kurulur; başlatılana kadar kâğıt açık kalır ve dünya yerinde durur.
        IEnumerator Gather(int table, int game, int stake, TownTable to)
        {
            busy = true;
            var app = Bootstrap.Current;
            var town = TownLife.Current;
            for (float until = Time.unscaledTime + 8; !app.TableReady && Time.unscaledTime < until;) yield return null;
            var spot = tables[table];
            bool casino = RoomRules.IsCasinoGame(game);
            playing = game;
            shared = waiting = true;
            waitNewMatch = rematch = Dropped = false;
            Pocket = (int)Math.Min(int.MaxValue, casino ? S.PurseAt(spot.Venue) : S.Money);
            WalletShift = casino ? 0 : Pocket - StakeLedger.DefaultStartingWallet;
            var rules = casino ? S.CasinoRules(game, spot.Venue) : CareerState.RulesFor(game, stake, S.OpponentSkill(game, -1, false), to?.variant ?? spot.Variant);
            if (casino)
            {
                betting = leavingTable = false;
                S.Join(game, spot.Venue);
            }
            else S.Sit(game, stake, spot.Venue);
            leavingTable = false;
            CareerMode.Save();
            HouseInteraction.Instance?.Stand();
            Table = table;
            town.Seated(true);
            ui.CareerHud();
            ui.TownTableWait(null, game, stake);
            Debug.Log($"OKEY kariyer ortak masa oyun={game} bahis={stake} {(to == null ? "kuran" : "katılan")}");
            if (to != null) app.JoinTownTable(to, town.AddressFor(to));
            else app.HostTownTable(rules, town.Online, (port, code) => town.Announce(new TownTable
            {
                open = true, place = (int)S.Place, venue = (int)spot.Venue, game = game, stake = stake, variant = spot.Variant, seats = rules.SeatCount,
                port = port, code = code ?? "", at = spot.At, yaw = spot.Yaw, flat = town.FlatNow, seated = 1
            }));
            while (Table >= 0 && waiting) yield return null;
            if (Table >= 0) yield return new WaitForSecondsRealtime(.35f);
            yield return ui.CareerFade(0, .5f);
            busy = false;
        }

        internal void Gathered(Snapshot v)
        {
            if (!waiting) return;
            ui.TownTableWait(v, playing, S.Data.lastStake);
            int n = 0;
            foreach (var c in v.chairs) if (c is { bot: false } && !string.IsNullOrEmpty(c.name)) n++;
            if (Bootstrap.Current.Host && TownLife.On) TownLife.Current.TableNow(n, false, true);
        }

        internal void Opening()
        {
            if (!waiting) return;
            waiting = false;
            away = true;
            ui.CloseCareerPage();
            StartCoroutine(ui.CareerFade(1, 0));
            var spot = tables[Table];
            HouseMode.Suspend(spot.At, spot.Yaw);
            spot.Clear?.Invoke(true);
            sky.Apply(S.Data.minute);
            if (Bootstrap.Current.Host && TownLife.On) TownLife.Current.TableNow(0, true, true);
        }

        // Masayı kuran yeni maçı başlattı: bizim bahsimiz de aynı tutarla yeniden konur.
        bool Again(Snapshot v)
        {
            if (!shared || S.Seated || leavingTable) return false;
            if (S.Sit(playing, S.Data.lastStake, tables[Table].Venue))
            {
                CareerMode.Save();
                ui.HideCareerResult();
                return true;
            }
            S.CanPlay(playing, S.Data.lastStake, out var why, tables[Table].Venue);
            leavingTable = true;
            StartCoroutine(Rise(why, .3f));
            return false;
        }

        /// <summary>Arkadaşın evine gidilir: ekran karanlıkken ev onun eşyasıyla kurulur.</summary>
        internal void Visit(string name, Action arrived)
        {
            if (Busy || Table >= 0 || !S.Running) return;
            if (S.InCell) { ui.Toast("Kapı kilitli. Sabahı bekle."); return; }
            Phone.Close(true);
            ui.CloseCareerPage();
            StartCoroutine(Go());

            IEnumerator Go()
            {
                busy = true;
                HouseHud.SetPrompt("");
                HouseInteraction.Instance?.Stand();
                int fare = S.Place == CareerPlace.Home ? 0 : S.RideFare;
                yield return ui.CareerFade(1, .7f, $"{name} kapıyı açıyor…");
                if (S.Place != CareerPlace.Home) S.Ride(CareerPlace.Home);
                places.Enter(CareerPlace.Home, true);
                arrived();
                CareerMode.Save();
                sky.Snap(S.Data.minute);
                Refresh();
                for (int i = 0; i < 4; i++) yield return null;
                yield return ui.CareerFade(0, .7f);
                busy = false;
                ui.Toast($"{name} evindesin. H ile kendi evine dönersin." + (fare > 0 ? $" Yol parası {Interface.Cash(fare)}." : ""));
            }
        }

        IEnumerator SitDown(int table, int game, int stake)
        {
            busy = true;
            shared = waiting = Dropped = false;
            away = true;
            playing = game;
            int skill = cup != null ? CareerState.CupSkill(cup) : -1;
            yield return ui.CareerFade(1, .45f, bout != Bout.None ? BoutOpening : cup != null ? $"{Venue.CupRounds[cup.Cup.round]}\n{cup.CupRival} karşına oturdu…" : RoomRules.IsSportGame(game) ? game == RoomRules.Dart ? "Oklarını alıyorsun…" : "Istakanı seçiyorsun…" : RoomRules.GameNames[game] + " masasına oturuyorsun…");
            var app = Bootstrap.Current;
            // Önceki masanın bağlantısı tamamen kapanmadan yenisi açılamaz.
            for (float until = Time.unscaledTime + 8; !app.TableReady && Time.unscaledTime < until;) yield return null;

            waitNewMatch = false;
            var spot = tables[table];
            bool casino = RoomRules.IsCasinoGame(game);
            Pocket = (int)Math.Min(int.MaxValue, casino ? S.PurseAt(spot.Venue) : S.Money);
            WalletShift = casino ? 0 : Pocket - StakeLedger.DefaultStartingWallet;
            if (casino)
            {
                rematch = spot.Regular >= 0 && S.WantsRematch(spot.Regular, out _);
                betting = leavingTable = false;
                S.Join(game, spot.Venue);
            }
            else if (bout != Bout.None)
            {
                rematch = false;
                if (!S.SitBout(bout)) bout = Bout.None;
            }
            else if (cup != null)
            {
                rematch = false;
                if (!S.SitCup(cup)) cup = null;
            }
            else
            {
                rematch = IsRematch(spot, stake);
                if (Level < 0) S.Sit(game, stake, spot.Venue);
                else if (!S.Face(game, Level, spot.Venue)) Level = -1;
            }
            CareerMode.Save();
            Table = table;
            if (TownLife.On) TownLife.Current.Seated(true);
            HouseMode.Suspend(spot.At, spot.Yaw);
            spot.Clear?.Invoke(true);
            sky.Apply(S.Data.minute);
            ui.CareerHud();
            app.OpenCareerTable(casino ? S.CasinoRules(game, spot.Venue) : bout != Bout.None ? S.BoutRules(bout) : cup != null ? CareerState.CupRules(game, skill) : CareerState.RulesFor(game, stake, S.OpponentSkill(game, spot.Regular, rematch), spot.Variant));
            // Masa açılamazsa Bootstrap.Leave StandUp'ı çağırır ve Table yeniden -1 olur.
            while (Table >= 0 && app.board == null) yield return null;
            if (Table >= 0) yield return new WaitForSecondsRealtime(.35f);
            if (Table >= 0) Say(r => rematch ? r.Rematch : r.Greeting);
            if (Table >= 0 && Level >= 0) ui.Toast($"{Challengers.Of(game, Level).Name}: {Challengers.Of(game, Level).Hello}");
            yield return ui.CareerFade(0, .5f);
            busy = false;
        }

        // Müdavimin istediği bahsi koyan rövanşa oturmuş olur; daha azı sıradan bir maçtır.
        bool IsRematch(CareerTable spot, int stake) => spot.Regular >= 0 && S.WantsRematch(spot.Regular, out int asked) && stake >= asked;

        void Say(Func<Regular, string> line)
        {
            int who = CareerMode.RegularAtTable;
            if (who >= 0) ui.Toast($"{CareerRegulars.All[who].Name}: {line(CareerRegulars.All[who])}");
        }

        // ---------- Kumar masası ----------

        bool betting, leavingTable; // bu elde bahis koydu; masadan kaldırılıyor

        // Kumar masasında her görünümde cep, masadaki paraya eşitlenir; biten el saati ilerletir.
        void WatchCasino(Snapshot v)
        {
            var c = v.casino;
            int me = v.me;
            if (c == null || !S.AtCasino || c.wallet == null || (uint)me >= c.wallet.Length) return;
            bool settled = v.game switch { RoomRules.Blackjack => c.stage == 3, RoomRules.Roulette => c.stage == 2, _ => c.stage == 5 };
            // Oyunda olmayan dizi boş gelir (rulette sigorta yoktur).
            int Mine(int[] a) => a != null && me < a.Length ? a[me] : 0;
            int bet = 0;
            if (!settled)
            {
                if (v.game == RoomRules.Poker) bet = c.Has(me, CasinoInfo.InHand) && !c.Has(me, CasinoInfo.Folded) ? Mine(c.committed) : 0;
                else
                {
                    bet = Mine(c.pending);
                    if (c.hands != null) foreach (var h in c.hands) if (h.seat == me) bet += h.bet;
                    bet += Mine(c.insurance);
                }
                betting |= bet > 0;
            }
            long before = S.Purse;
            S.Track((long)c.wallet[me] + bet, bet);
            if (settled && betting)
            {
                betting = false;
                S.RoundOver(v.game);
                CareerMode.Save();
                sky.Apply(S.Data.minute);
                Debug.Log($"OKEY kariyer el oyun={v.game} net={S.SessionNet} para={S.Money} saat={S.Clock}");
            }
            else if (S.Purse != before && Time.unscaledTime >= saveAt) { saveAt = Time.unscaledTime + 5; CareerMode.Save(); }
            // Eller arasında: baskın, kapanış ya da biten para oyuncuyu masadan kaldırır.
            if (leavingTable || busy || bet > 0 || betting) return;
            var spot = tables[Table];
            string why = S.RaidDue ? "" : !S.IsOpen(spot.Venue) ? "Salon kapanıyor, masa dağıldı."
                : S.Purse < S.CasinoFloor(spot.Venue) ? (S.Beans ? "Fasulyen" : S.InRisk ? "Fişin" : "Paran") + " masanın en küçük bahsine yetmiyor." : null;
            if (why == null) return;
            leavingTable = true;
            StartCoroutine(Rise(why, settled ? 4.2f : .6f));
        }

        IEnumerator Rise(string why, float delay)
        {
            if (why != "") ui.Toast(why);
            yield return new WaitForSecondsRealtime(delay);
            if (Table >= 0) Bootstrap.Current.Leave();
        }

        // Müşterinin davet ettiği masada kazanınca söz verdiği para gelir.
        void Invited(CareerVenue venue)
        {
            int who = S.Inviter, pay = S.InviteWon(venue);
            if (pay == 0) return;
            MoneyChanged();
            ui.Toast($"{CareerState.Buyers[who].Name}: “Helal olsun, sözüm söz.” +{Interface.Cash(pay)}");
        }

        // Kumar masasının hesabı: kazanç, ün ve müdavimle geçen eller.
        string LeaveCasino()
        {
            int bet = S.InPlay, peak = S.SessionPeak, rounds = S.SessionRounds, who = tables[Table].Regular;
            bool beans = S.Beans;
            LastFame = S.LeaveCasino(out long net, out bool fled);
            if (net > 0 && !fled) Invited(tables[Table].Venue);
            if (who >= 0 && rounds >= CareerState.RegularRounds && !fled)
            {
                bool again = S.WantsRematch(who, out int asked) && peak >= asked;
                LastFame += S.MeetRegular(who, peak, net > 0, again);
            }
            Debug.Log($"OKEY kariyer kumar masası bitti el={rounds} net={net} kaçtı={fled} ün={LastFame} para={S.Money}");
            if (beans) return rounds == 0 ? null : net > 0 ? $"{rounds} elde {net} fasulye kazandın." : net < 0 ? $"{rounds} elde {-net} fasulye kaybettin." : $"{rounds} el oynadın, başa baş kalktın.";
            if (fled) return $"El bitmeden kalktın; {Interface.Cash(bet)} masada kaldı, ünün {CareerState.FleePenalty} düştü.";
            return rounds == 0 ? null : (net > 0 ? $"{rounds} elde {Interface.Cash(net)} kazandın" : net < 0 ? $"{rounds} elde {Interface.Cash(-net)} kaybettin" : $"{rounds} el oynadın, başa baş kalktın")
                + (LastFame > 0 ? $", +{LastFame} ün." : ".");
        }

        internal void Watch(Snapshot v)
        {
            if (v.IsCasino) { if (v.playing) WatchCasino(v); return; }
            if (!v.playing) return;
            bool over;
            int net;
            if (v.IsParlor)
            {
                // Sunucu önce kazananı duyurur, sonraki adımda potu dağıtır; ikisi de tamamsa sonuç kesindir.
                over = v.parlor != null && v.parlor.winners.Length > 0 && v.parlor.pot == 0;
                net = over ? v.parlor.net[v.me] : 0;
            }
            else
            {
                over = v.matchOver;
                net = v.chairs[v.me].matchNet;
            }
            if (!over)
            {
                waitNewMatch = false;
                if (!S.Seated) Again(v);
                return;
            }
            if (waitNewMatch || !S.Seated) return; // yeni maç istendi, bu hâlâ eski maçın görüntüsü
            Settle(net);
            Debug.Log($"OKEY kariyer sonuç oyun={v.game} net={net} para={S.Money}");
        }

        internal void Settle(int net)
        {
            if (bout != Bout.None) CupLine = BoutLine(net);
            else if (cup != null) CupLine = cup.Cup.round == 2 ? net > 0 ? "Kupa senin!" : $"Finali {cup.CupRival} aldı" : net > 0 ? $"Tur senin! {cup.CupRival} elendi" : $"{cup.CupRival} seni eledi";
            LastFame = S.Finish(net);
            if (net > 0 && Table >= 0) Invited(tables[Table].Venue);
            int who = CareerMode.RegularAtTable;
            if (who >= 0)
            {
                LastFame += S.MeetRegular(who, S.Data.lastStake, net > 0, rematch);
                rematch = false;
                if (net > 0) Say(r => r.Lost);
            }
            CareerMode.Save();
            ui.CareerResult(net);
            if (S.LastPrize > 0) ui.Toast($"Tombala gecesi! Kahveden {Interface.Cash(S.LastPrize)} ödül.");
        }

        internal bool AtRematch => rematch;
        /// <summary>Evde eğlencesine oynanan masa: sonuçta para ve ün konuşulmaz.</summary>
        internal static bool FunNow => CareerMode.Active && HouseMode.Root && HouseMode.Root.GetComponent<CareerRunner>() is { } r && r && r.FunTable;
        internal bool FunTable => Table >= 0 && tables[Table].Venue == CareerVenue.Ev && (S.AtCasino ? S.Beans : S.Data.lastStake == 0);

        /// <summary>Aynı masada bir maç daha; bahis değişmiş olabilir.</summary>
        internal bool Rematch(int stake)
        {
            if (S.Seated || CupTable) return false;
            var spot = tables[Table];
            rematch = IsRematch(spot, stake);
            if (Level >= 0 ? !S.Face(playing, Level, spot.Venue) : !S.Sit(playing, stake, spot.Venue))
            {
                string why;
                if (Level >= 0) S.CanFace(playing, Level, out why, spot.Venue); else S.CanPlay(playing, stake, out why, spot.Venue);
                ui.Toast(why);
                return false;
            }
            waitNewMatch = true;
            CareerMode.Save();
            sky.Apply(S.Data.minute);
            ui.HideCareerResult();
            return true;
        }

        internal void StandUp(bool started)
        {
            int stake = S.InPlay;
            string account = null;
            bool casino = S.AtCasino && Table >= 0;
            if (Dropped)
            {
                // Masa bizim yüzümüzden dağılmadı: eldeki bahis geri alınır.
                started = false;
                if (casino) S.Track(S.Purse + stake, 0);
            }
            if (casino) account = LeaveCasino();
            else if (S.Seated)
            {
                if (started)
                {
                    if (cup != null || bout is Bout.Title or Bout.Open) CupLine = "Maçı bırakıp kalktın, hükmen elendin.";
                    else if (bout == Bout.Duel) CupLine = $"Masadan kaçtın; {Interface.Cash(stake)} Kâzım'da kaldı.";
                    else if (bout == Bout.Cell) CupLine = "Eli yarım bıraktın, ağa başını salladı.";
                    S.Forfeit();
                    if (Table >= 0 && tables[Table].Regular >= 0) S.MeetRegular(tables[Table].Regular, stake, false, rematch);
                }
                else S.Refund(playing);
            }
            if (Table >= 0 && away) tables[Table].Clear?.Invoke(false);
            Table = -1;
            Level = -1;
            if (TownLife.On)
            {
                TownLife.Current.Seated(false);
                if (shared) TownLife.Current.TableNow(0, false, false);
            }
            if (waiting) ui.CloseCareerPage();
            ui.LeaveCareerTable();
            if (away) HouseMode.Resume();
            shared = waiting = away = Dropped = false;
            sky.Apply(S.Data.minute);
            MoneyChanged();
            if (!busy) StartCoroutine(Open());
            if (CupTable)
            {
                if (bout == Bout.Open) StartCoroutine(Bracket());
                if (bout == Bout.Title) TitleTurned?.Invoke();
                cup = null;
                bout = Bout.None;
                if (CupLine != null) ui.Toast(CupLine);
                CupLine = null;
            }
            else if (casino) { if (account != null) ui.Toast(account); }
            else if (stake > 0 && started) ui.Toast($"Maç bitmeden kalktın; {Interface.Cash(stake)} bahis masada kaldı, ünün {CareerState.FleePenalty} düştü.");
        }

        // Turnuva maçından dönünce tablo kendiliğinden açılır.
        IEnumerator Bracket()
        {
            yield return new WaitForSecondsRealtime(1.2f);
            if (!Busy && Table < 0 && !HouseHud.Paused && S.OpenToday) ui.OpenPage();
        }

        /// <summary>Açlıktan bayılan ya da içkiden sızan evinde kendine gelir.</summary>
        internal IEnumerator Collapse(Trouble t)
        {
            busy = true;
            Phone.Close(true);
            ClosePc();
            ui.CloseCareerPage();
            HouseHud.SetPrompt("");
            HouseInteraction.Instance?.Stand();
            HouseVices.Current?.PutAway();
            yield return ui.CareerFade(1, 1.4f, t == Trouble.Beaten ? "Yıldızları saydın, on ikide kaldın…\nAcilde buz koyuyorlar." : t == Trouble.Faint ? "Gözlerin karardı, dizlerin çözüldü…\nAcilde serum takıyorlar." : "Son yudum fazla geldi…\nGerisini hatırlamıyorsun.");
            int cost = S.Recover(t);
            if (Visiting) TownLife.Current.VisitOver();
            if (t != Trouble.PassOut) places.WakeAt(CareerPlace.Fener, CityHospital.Bed.at, CityHospital.Bed.yaw);
            else WakeHome();
            CareerMode.Save();
            sky.Snap(S.Data.minute);
            Refresh();
            Debug.Log($"OKEY kariyer {t} para={S.Money} saat={S.Clock}");
            yield return new WaitForSecondsRealtime(1.6f);
            yield return ui.CareerFade(0, 1.2f);
            busy = false;
            ui.Toast(t == Trouble.Beaten ? $"Şehir Hastanesi'ndesin, saat {S.Clock}. Pansuman {Interface.Cash(cost)} tuttu. Biraz dinlen." : t == Trouble.Faint ? $"Şehir Hastanesi'ndesin, saat {S.Clock}. Serum {Interface.Cash(cost)} tuttu. Bir şeyler ye." : $"Yatağında uyandın, saat {S.Clock}. Cebinden {Interface.Cash(cost)} eksilmiş.");
        }

        IEnumerator Open()
        {
            busy = true;
            yield return ui.CareerFade(1, 0);
            yield return ui.CareerFade(0, .5f);
            busy = false;
        }

        // ---------- Gece ve sabah ----------

        // Mahallede sabah oldu: açık ne varsa kapanır, gün döner.
        void Dawn()
        {
            Phone.Close(true);
            ClosePc();
            ui.CloseCareerPage();
            bool slept = TownLife.Current.WakeUp();
            if (Visiting) TownLife.Current.VisitOver();
            Night(slept);
        }

        internal void Night(bool slept)
        {
            if (!Busy && Table < 0 && S.Running) StartCoroutine(NextDay(slept));
        }

        /// <summary>Baskında yakalandı: gece nezarethanede geçer, sabah evde uyanır. İsteyen kefaletini ödeyip çıkar.</summary>
        internal void Arrest(int fine)
        {
            held = false;
            S.Arrest(fine);
            StartCoroutine(Moved(CareerPlace.Cell, $"Ceza: {Interface.Cash(fine)}\nGeceyi nezarethanede geçireceksin…", $"Nezarethane, saat {S.Clock}. Sabah sekizde çıkarsın."));
        }

        internal void Bail()
        {
            if (Busy || Table >= 0) return;
            int price = S.BailPrice;
            if (!S.CanBail(out var why)) { ui.Toast(why); return; }
            S.PayBail();
            StartCoroutine(Moved(S.HomePlace, "Evrak imzalandı.\nEve dönüyorsun…", $"{Interface.Cash(price)} kefaletle çıktın. Saat {S.Clock}."));
        }

        // Ekran karanlıkken yer değişir.
        IEnumerator Moved(CareerPlace to, string dark, string then)
        {
            busy = true;
            HouseHud.SetPrompt("");
            HouseInteraction.Instance?.Stand();
            yield return ui.CareerFade(1, .7f, dark);
            yield return new WaitForSecondsRealtime(1.6f);
            if (to == S.HomePlace) WakeHome(); else places.Enter(to);
            CareerMode.Save();
            sky.Snap(S.Data.minute);
            Refresh();
            Debug.Log($"OKEY kariyer {to} saat={S.Clock} para={S.Money}");
            for (int i = 0; i < 4; i++) yield return null;
            yield return ui.CareerFade(0, .8f);
            busy = false;
            ui.Toast(then);
        }

        IEnumerator NextDay(bool slept, string dark = null)
        {
            busy = true;
            if (S.InCell) dark = "Sabah oldu.\nEvrakın imzalandı, serbestsin.";
            yield return ui.CareerFade(1, slept ? 1.1f : .7f, dark);
            if (dark != null) yield return new WaitForSecondsRealtime(2);
            var report = S.Morning(slept);
            if (TownLife.On) TownLife.Current.SendShares();
            CareerMode.Save();
            sky.Apply(S.Data.minute);
            Refresh();
            if (places.Current != S.HomePlace || S.Living != HomeKind.Flat && !AtHome)
            {
                HouseInteraction.Instance?.Stand();
                WakeHome();
                Home.Refresh(true);
                sky.Snap(S.Data.minute);
            }
            Debug.Log($"OKEY kariyer sabah gün={S.Data.day} para={S.Money} borç={S.Owed} durum={report.Phase}");
            if (S.Running)
            {
                bool go = false;
                ui.CareerMorning(report, slept, () => go = true);
                yield return ui.CareerFade(0, .5f);
                while (!go && ui.CareerPageOpen) yield return null; // kâğıt başka yoldan kapandıysa da gün başlar
                HouseInteraction.Instance?.Stand();
            }
            else
            {
                ui.CareerEndPanel();
                yield return ui.CareerFade(0, .5f);
            }
            busy = false;
        }
    }
}
