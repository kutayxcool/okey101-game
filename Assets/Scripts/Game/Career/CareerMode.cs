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
        internal static bool Volatile; // görsel doğrulama çalıştırması oyuncunun kaydına dokunmaz
        static CareerRunner runner;

        // ---------- Kayıt ----------

        internal static CareerState Peek()
        {
            string json = Volatile ? "" : PlayerPrefs.GetString(SaveKey, "");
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

        internal static void Save()
        {
            if (State == null || Volatile || Application.isBatchMode) return;
            if (State.Data.bestScore > PlayerPrefs.GetInt(BestKey, 0)) PlayerPrefs.SetInt(BestKey, State.Data.bestScore);
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(State.Data));
            PlayerPrefs.Save();
        }

        // ---------- Başlatma ve çıkış ----------

        /// <summary>Ev açıldıktan sonra çağrılır (Interface.EnterCareer).</summary>
        internal static void Begin(Interface ui, bool fresh, int level = 0)
        {
            State = (fresh ? null : Peek()) ?? CareerState.New(level);
            runner = HouseMode.Root.gameObject.AddComponent<CareerRunner>();
            string note = null;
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
        }

        // ---------- Dışarıdan çağrılanlar ----------

        internal static void Sleep() => runner?.Night(true);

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
            if (!v.IsParlor && v.game != RoomRules.Dama && (uint)v.me < v.chairs.Length) v.chairs[v.me].wallet += runner.WalletShift;
        }

        internal static int PocketAtTable => runner.Pocket;
        /// <summary>Oturulan masadaki müdavim (CareerRegulars.All sırası), yoksa -1.</summary>
        internal static int RegularAtTable => AtTable ? runner.Tables[runner.Table].Regular : -1;
        internal static bool Rematch() => runner.Rematch();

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
        internal bool Busy => busy;
        internal CareerSky Sky => sky;
        CareerPlaces places;
        internal CareerPlaces Places => places;
        internal CareerErrands Errands { get; private set; }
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
            if (S.Place != CareerPlace.Home) places.Enter(S.Place); // kayıt başka semtte kalmış
            sky.Snap(S.Data.minute);
            Refresh();
            if (!S.Running) ui.CareerEndPanel();
            else if (!S.Data.introSeen)
            {
                S.Data.introSeen = true;
                CareerMode.Save();
                ui.CareerIntro();
            }
            else if (note != null) ui.Toast(note);
            else ui.Toast(S.Free ? $"{S.DayName}, saat {S.Clock}. Borcun yok." : $"{S.DayName}, saat {S.Clock}. Borca {S.DaysLeft} gün var.");
        }

        internal void Add(CareerTable table)
        {
            int index = tables.Count;
            tables.Add(table);
            var spot = table.Spot.gameObject.AddComponent<HouseInteractable>();
            string game = RoomRules.GameNames[table.Game];
            string sit = table.Regular < 0 ? game + " masasına otur" : $"{CareerRegulars.All[table.Regular].Name} ile {game} oyna";
            spot.DynamicPrompt = () => !S.IsOpen(table.Venue) ? S.ClosedReason(table.Venue)
                : CareerState.IsDice(table.Game) && S.DiceLeft == 0 ? game + ": bugünlük zar hakkın bitti"
                : table.Regular >= 0 && S.WantsRematch(table.Regular, out _) ? sit + " (rövanş)" : sit;
            spot.Use = () => { if (!busy) ui.CareerSitPanel(index); };
        }

        internal void Close()
        {
            StopAllCoroutines();
            HouseHud.CloseModal();
            ui.ClearCareer();
        }

        void Refresh()
        {
            shownMinute = (int)S.Data.minute;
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

        void Update()
        {
            if (Table >= 0 || busy || !S.Running) return;
            var keys = Keyboard.current;
            if (keys != null && keys.tabKey.wasPressedThisFrame && !ui.Typing) ui.ToggleCareerBook();
            if (HouseHud.Paused) return;

            bool morning = S.Pass(Time.deltaTime * CareerMode.MinutesPerSecond);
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

        // Kapanışa yakın ve ödemeden önceki gece birer kez hatırlatır.
        void Warn()
        {
            int stage = S.Data.minute >= CareerState.CloseMinute ? 3 : S.Data.minute >= CareerState.CloseMinute - 60 ? 2
                : S.Data.minute >= 20 * 60 && !S.Free && S.DaysLeft == 1 && S.Money + CareerState.DailyMoney < S.Owed ? 1 : 0;
            int key = S.Data.day * 4 + stage;
            if (stage == 0 || key <= warned) return;
            warned = key;
            ui.Toast(stage switch
            {
                1 => $"Yarın sabah ödeme var: daha {Interface.Cash(S.Owed - S.Money - CareerState.DailyMoney)} lazım.",
                2 => "Kıraathane bir saate kadar kapanıyor.",
                _ => "Kıraathane kapandı. Eve gidip yatakta uyuyabilirsin."
            });
        }

        // ---------- Yolculuk ----------

        internal void Travel(CareerPlace to)
        {
            if (!busy && Table < 0 && S.Running && to != S.Place) StartCoroutine(Ride(to));
        }

        IEnumerator Ride(CareerPlace to)
        {
            busy = true;
            string how = S.OwnsCar ? "Arabanla" : S.BusRuns ? "Otobüsle" : "Taksiyle";
            HouseHud.SetPrompt("");
            yield return ui.CareerFade(1, .8f, $"{how} gidiyorsun…\n{CareerState.PlaceNames[(int)to]}");
            yield return new WaitForSecondsRealtime(.5f);
            int fare = S.RideFare;
            if (S.Ride(to))
            {
                places.Enter(to);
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
            keeperLine = (keeperLine + 1) % KeeperLines.Length;
            ui.Toast("Hamdi: " + KeeperLines[keeperLine]);
        }

        // ---------- Masaya oturma ----------

        internal void Sit(int table, int stake)
        {
            if (busy || Table >= 0) return;
            if (!S.CanPlay(tables[table].Game, stake, out var why, tables[table].Venue)) { ui.Toast(why); return; }
            StartCoroutine(SitDown(table, tables[table].Game, stake));
        }

        IEnumerator SitDown(int table, int game, int stake)
        {
            busy = true;
            yield return ui.CareerFade(1, .45f, RoomRules.GameNames[game] + " masasına oturuyorsun…");
            var app = Bootstrap.Current;
            // Önceki masanın bağlantısı tamamen kapanmadan yenisi açılamaz.
            for (float until = Time.unscaledTime + 8; !app.TableReady && Time.unscaledTime < until;) yield return null;

            Pocket = (int)Math.Min(int.MaxValue, S.Money);
            WalletShift = Pocket - StakeLedger.DefaultStartingWallet;
            waitNewMatch = false;
            var spot = tables[table];
            rematch = IsRematch(spot, stake);
            S.Sit(game, stake, spot.Venue);
            CareerMode.Save();
            Table = table;
            HouseMode.Suspend(spot.At, spot.Yaw);
            spot.Clear?.Invoke(true);
            sky.Apply(S.Data.minute);
            ui.CareerHud();
            app.OpenCareerTable(CareerState.RulesFor(game, stake, S.OpponentSkill(game, spot.Regular, rematch)));
            // Masa açılamazsa Bootstrap.Leave StandUp'ı çağırır ve Table yeniden -1 olur.
            while (Table >= 0 && app.board == null) yield return null;
            if (Table >= 0) yield return new WaitForSecondsRealtime(.35f);
            if (Table >= 0) Say(r => rematch ? r.Rematch : r.Greeting);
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

        internal void Watch(Snapshot v)
        {
            if (!v.playing || !S.Seated) return;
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
            if (!over) { waitNewMatch = false; return; }
            if (waitNewMatch) return; // yeni maç istendi, bu hâlâ eski maçın görüntüsü
            Settle(net);
            Debug.Log($"OKEY kariyer sonuç oyun={v.game} net={net} para={S.Money}");
        }

        internal void Settle(int net)
        {
            LastFame = S.Finish(net);
            int who = CareerMode.RegularAtTable;
            if (who >= 0)
            {
                LastFame += S.MeetRegular(who, S.Data.lastStake, net > 0, rematch);
                rematch = false;
                if (net > 0) Say(r => r.Lost);
            }
            CareerMode.Save();
            ui.CareerResult(net);
        }

        internal bool Rematch()
        {
            if (S.Seated) return false;
            var spot = tables[Table];
            rematch = IsRematch(spot, S.Data.lastStake);
            if (!S.Sit(spot.Game, S.Data.lastStake, spot.Venue))
            {
                S.CanPlay(spot.Game, S.Data.lastStake, out var why, spot.Venue);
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
            int stake = S.Data.pendingStake;
            if (S.Seated)
            {
                if (started)
                {
                    S.Forfeit();
                    if (Table >= 0 && tables[Table].Regular >= 0) S.MeetRegular(tables[Table].Regular, stake, false, rematch);
                }
                else S.Refund(tables[Table].Game);
            }
            if (Table >= 0) tables[Table].Clear?.Invoke(false);
            Table = -1;
            ui.LeaveCareerTable();
            HouseMode.Resume();
            sky.Apply(S.Data.minute);
            MoneyChanged();
            if (!busy) StartCoroutine(Open());
            if (stake > 0 && started) ui.Toast($"Maç bitmeden kalktın; {Interface.Cash(stake)} bahis masada kaldı, ünün {CareerState.FleePenalty} düştü.");
        }

        IEnumerator Open()
        {
            busy = true;
            yield return ui.CareerFade(1, 0);
            yield return ui.CareerFade(0, .5f);
            busy = false;
        }

        // ---------- Gece ve sabah ----------

        internal void Night(bool slept)
        {
            if (!busy && Table < 0 && S.Running) StartCoroutine(NextDay(slept));
        }

        IEnumerator NextDay(bool slept)
        {
            busy = true;
            yield return ui.CareerFade(1, slept ? 1.1f : .7f);
            var report = S.Morning(slept);
            CareerMode.Save();
            sky.Apply(S.Data.minute);
            Refresh();
            if (places.Current != CareerPlace.Home)
            {
                HouseInteraction.Instance?.Stand();
                places.Enter(CareerPlace.Home, true);
                sky.Snap(S.Data.minute);
            }
            Debug.Log($"OKEY kariyer sabah gün={S.Data.day} para={S.Money} borç={S.Owed} durum={report.Phase}");
            if (S.Running)
            {
                bool go = false;
                ui.CareerMorning(report, slept, () => go = true);
                yield return ui.CareerFade(0, .5f);
                while (!go) yield return null;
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
