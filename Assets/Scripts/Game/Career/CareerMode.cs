using System;
using System.Collections;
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
        const string SaveKey = "okey_kariyer_v1";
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

        internal static void Save()
        {
            if (State == null || Volatile || Application.isBatchMode) return;
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(State.Data));
            PlayerPrefs.Save();
        }

        // ---------- Başlatma ve çıkış ----------

        /// <summary>Ev açıldıktan sonra çağrılır (Interface.EnterCareer).</summary>
        internal static void Begin(Interface ui, bool fresh)
        {
            State = (fresh ? null : Peek()) ?? new CareerState();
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

        /// <summary>Masadan gelen her görünüm: maç bittiyse sonucu bir kez cebe işler.</summary>
        internal static void Watch(Snapshot v) => runner.Watch(v);

        /// <summary>Okey ve pişti masası kasayı 10.000'den başlatır; ekranda kariyer parası görünsün.</summary>
        internal static void ShowPocket(Snapshot v)
        {
            if (!v.IsParlor && (uint)v.me < v.chairs.Length) v.chairs[v.me].wallet += runner.WalletShift;
        }

        internal static int PocketAtTable => runner.Pocket;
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

        internal bool Busy => busy;
        internal CareerSky Sky => sky;

        internal void Setup(Interface owner, string note)
        {
            ui = owner;
            var layout = HouseMode.Layout;
            sky = gameObject.AddComponent<CareerSky>();
            sky.Setup(layout, HouseMode.Eye);
            for (int i = 0; i < layout.TeaTables.Count; i++)
            {
                int table = i;
                var spot = layout.TeaTables[i].gameObject.AddComponent<HouseInteractable>();
                string game = RoomRules.GameNames[Kiraathane.Tables[i].game];
                spot.DynamicPrompt = () => S.Open ? game + " masasına otur" : "Kıraathane kapanıyor, yeni masa açılmaz";
                spot.Use = () => { if (!busy) ui.CareerSitPanel(table); };
            }
            ui.BuildCareer();
            sky.Apply(S.Data.minute);
            Refresh();
            if (S.Phase != CareerPhase.Playing) ui.CareerEndPanel();
            else if (!S.Data.introSeen)
            {
                S.Data.introSeen = true;
                CareerMode.Save();
                ui.CareerIntro();
            }
            else if (note != null) ui.Toast(note);
            else ui.Toast($"{S.DayName}, saat {S.Clock}. Borca {S.DaysLeft} gün var.");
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

        internal void MoneyChanged()
        {
            CareerMode.Save();
            Refresh();
        }

        void Update()
        {
            if (Table >= 0 || busy || S.Phase != CareerPhase.Playing) return;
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
                : S.Data.minute >= 20 * 60 && S.DaysLeft == 1 && S.Money + CareerState.DailyMoney < S.Owed ? 1 : 0;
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

        // ---------- Masaya oturma ----------

        internal void Sit(int table, int stake)
        {
            var game = Kiraathane.Tables[table].game;
            if (busy || Table >= 0) return;
            if (!S.CanPlay(game, stake, out var why)) { ui.Toast(why); return; }
            StartCoroutine(SitDown(table, game, stake));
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
            S.Sit(game, stake);
            CareerMode.Save();
            Table = table;
            var spot = Kiraathane.Tables[table];
            var at = Kiraathane.Center + Quaternion.Euler(0, Kiraathane.Yaw, 0) * new Vector3(spot.play.x, 0, spot.play.y);
            HouseMode.Suspend(at, Kiraathane.Yaw + spot.playYaw);
            Kiraathane.ClearFor(HouseMode.Layout, table, true);
            sky.Apply(S.Data.minute);
            ui.CareerHud();
            app.OpenCareerTable(CareerState.RulesFor(game, stake));
            // Masa açılamazsa Bootstrap.Leave StandUp'ı çağırır ve Table yeniden -1 olur.
            while (Table >= 0 && app.board == null) yield return null;
            if (Table >= 0) yield return new WaitForSecondsRealtime(.35f);
            yield return ui.CareerFade(0, .5f);
            busy = false;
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
            S.Finish(net);
            CareerMode.Save();
            Debug.Log($"OKEY kariyer sonuç oyun={v.game} net={net} para={S.Money}");
            ui.CareerResult(net);
        }

        internal bool Rematch()
        {
            if (S.Seated) return false;
            if (!S.Sit(Kiraathane.Tables[Table].game, S.Data.lastStake))
            {
                S.CanPlay(Kiraathane.Tables[Table].game, S.Data.lastStake, out var why);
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
                if (started) S.Forfeit();
                else S.Refund(Kiraathane.Tables[Table].game);
            }
            Kiraathane.ClearFor(HouseMode.Layout, Table, false);
            Table = -1;
            ui.LeaveCareerTable();
            HouseMode.Resume();
            sky.Apply(S.Data.minute);
            MoneyChanged();
            if (!busy) StartCoroutine(Open());
            if (stake > 0 && started) ui.Toast($"Maç bitmeden kalktın; {Interface.Cash(stake)} bahis masada kaldı.");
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
            if (!busy && Table < 0 && S.Phase == CareerPhase.Playing) StartCoroutine(NextDay(slept));
        }

        IEnumerator NextDay(bool slept)
        {
            busy = true;
            yield return ui.CareerFade(1, slept ? 1.1f : .7f);
            var report = S.Morning();
            CareerMode.Save();
            sky.Apply(S.Data.minute);
            Refresh();
            Debug.Log($"OKEY kariyer sabah gün={S.Data.day} para={S.Money} borç={S.Owed} durum={report.Phase}");
            if (report.Phase == CareerPhase.Playing)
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
