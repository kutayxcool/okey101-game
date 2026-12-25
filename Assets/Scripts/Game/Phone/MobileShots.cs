using System.Collections;
using System.IO;
using Okey.Core.Mobile;
using UnityEngine;

namespace Okey.Game
{
    // Geliştirici testi: -okeyMobilShots <klasör> [-okeyMobilPart lobi | slot:0,1 | bonus:0,1[:saniye] | secim:520,531[:saniye] | hizli:12,13 | kulup] mobil oyunları
    // kayda dokunmadan oynatır, görüntü alır ve bakiyenin tuttuğunu denetler. saniye: bonusun sonuna kadar bu aralıkla çeker. -okeyMobilTel telefon ölçüsünü kullanır.
    internal static class MobileShots
    {
        internal static bool Running { get; private set; } // gerçek kayda yazılmasın
        static string folder, part = "";
        static int[] picks = System.Array.Empty<int>();
        static int errors;
        static long cash = 5000000;
        static float gap;                                  // 0: ilk 24 kare, 1,6 saniyede bir
        static int stake;                                  // 0: oyunun kendi ilk bahsi

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-okeyMobilShots");
            if (i < 0 || i + 1 >= args.Length) return;
            Running = true;
            folder = args[i + 1];
            int p = System.Array.IndexOf(args, "-okeyMobilPart");
            if (p >= 0 && p + 1 < args.Length)
            {
                var bits = args[p + 1].Split(':');
                part = bits[0];
                if (bits.Length > 1) picks = System.Array.ConvertAll(bits[1].Split(','), int.Parse);
                if (bits.Length > 2) gap = float.Parse(bits[2], System.Globalization.CultureInfo.InvariantCulture);
            }
            int b = System.Array.IndexOf(args, "-okeyMobilBahis");
            if (b >= 0 && b + 1 < args.Length) int.TryParse(args[b + 1], out stake);
            var runner = new GameObject("Mobil çekimleri");
            Object.DontDestroyOnLoad(runner);
            runner.AddComponent<HouseShotRunner>().StartCoroutine(Capture(System.Array.IndexOf(args, "-okeyMobilTel") >= 0));
        }

        static void Check(bool ok, string what)
        {
            if (!ok) errors++;
            Debug.Log($"OKEY mobil {(ok ? "tamam" : "HATA")}: {what}");
        }

        static IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
            yield return null;
            yield return null;
        }

        static IEnumerator Every(string name, float each, int count, System.Func<bool> until)
        {
            for (int i = 0; i < count && !until(); i++) { yield return Shot($"{name}_{i:000}"); yield return new WaitForSecondsRealtime(each); }
            float limit = Time.realtimeSinceStartup + 170;
            while (!until() && Time.realtimeSinceStartup < limit) { yield return null; }
            Check(until(), name + " bitti");
        }

        static IEnumerator Capture(bool phone)
        {
            Directory.CreateDirectory(folder);
            Interface.IgnoreFocus = true;
            while (Bootstrap.Current?.UI == null || !Bootstrap.Current.MenuReady) yield return null;
            if (part == "menu")
            {
                var ui = Bootstrap.Current.UI;
                yield return new WaitForSecondsRealtime(4);
                yield return Shot("menu_defter");
                ui.MobileGames();
                yield return new WaitForSecondsRealtime(1);
                Check(ui.Mobile && ui.Mobile.App.Wallet.Direct && ui.Mobile.App.Wallet.Balance == Bootstrap.Current.Stats.CurrentBalance, "ana menüde oyuncunun kasasıyla açıldı");
                yield return Shot("menu_lobi");
                ui.Mobile.App.Play(0);
                yield return new WaitForSecondsRealtime(1);
                yield return Shot("menu_oyun");
                ui.Mobile.App.Back();
                yield return null;
                ui.Mobile.App.Back();
                yield return new WaitForSecondsRealtime(1.5f);
                Check(!ui.Mobile, "geri tuşu ana menüye döner");
                yield return Shot("menu_donus");
                Debug.Log($"OKEY mobil denemesi bitti hata={errors}");
                yield return new WaitForSecondsRealtime(.3f);
                Application.Quit();
                yield break;
            }
            var wallet = new MobileWallet(new WalletData(), () => cash, d => cash += d);
            wallet.NewDay(20000);
            // -okeyMobilBahis N: bütün oyunlar bu bahisle açılır (en küçük bahsin küsurat denemesi).
            for (int i = 0; i < wallet.Data.bets.Length; i++) wallet.Data.bets[i] = stake;
            var big = BigScreen.Open(wallet, null, () => { }, () => { }, phone ? 1620 : BigScreen.Width, phone ? 774 : BigScreen.Height);
            var app = big.App;
            yield return new WaitForSecondsRealtime(1);
            if (part is "" or "lobi")
            {
                yield return Shot("lobi");
                app.GetComponentInChildren<UnityEngine.UI.ScrollRect>().verticalNormalizedPosition = 0;
                yield return Shot("lobi_alt");
                foreach (string page in new[] { "WheelPanel", "VipPanel" })
                {
                    app.SendMessage(page);
                    yield return new WaitForSecondsRealtime(.5f);
                    yield return Shot("sayfa_" + page);
                    app.ClosePop();
                }
            }
            if (part is "slot" or "bonus")
                foreach (int id in picks)
                {
                    app.Play(id);
                    var g = (SlotScreen)app.Game;
                    yield return new WaitForSecondsRealtime(1.5f); // açılış perdesi kalksın
                    long before = wallet.Cents, rounds = wallet.Data.rounds;
                    if (part == "slot")
                    {
                        yield return Shot($"s{id:00}_0");
                        for (int k = 0; k < 3; k++) { g.Try(BuyKind.None); yield return Every($"s{id:00}_{k + 1}", .35f, k == 0 ? 7 : 2, () => !g.Busy); }
                        g.SendMessage("InfoPanel");
                        yield return new WaitForSecondsRealtime(.4f);
                        yield return Shot($"s{id:00}_bilgi");
                        app.ClosePop();
                        g.SendMessage("BuyPanel", BuyKind.Super);
                        yield return new WaitForSecondsRealtime(.4f);
                        yield return Shot($"s{id:00}_satin");
                        app.ClosePop();
                    }
                    else
                    {
                        g.Preset = 0;
                        g.Try(picks.Length > 0 && id % 2 == 0 ? BuyKind.Free : BuyKind.Super);
                        yield return Every($"b{id:00}", gap > 0 ? gap : 1.6f, gap > 0 ? 900 : 24, () => !g.Busy);
                    }
                    Check(wallet.Data.rounds > rounds, $"{GameList.Of(id).Name} {wallet.Data.rounds - rounds} tur, para hareketi {(wallet.Cents - before) / 100m}");
                }
            // Kulüp: görevler, sandık, turnuva, kazanç tekrarı, son oynananlar, gece teması.
            if (part == "kulup")
            {
                bool night = PlayerPrefs.GetInt("okey_mobil_gece", 0) == 1;
                PlayerPrefs.SetInt("okey_mobil_gece", 0);
                var club = wallet.Club;
                foreach (int id in new[] { 12, 3, 37, 46, 50 }) { wallet.Bet(id, 100, 1); wallet.Win(id, 100, 1700); }
                var luck = new Luck(11);
                for (int k = 0; club.replays.Count < 5 && k < 40000; k++)
                {
                    int id = SlotLibrary.Ids[k % SlotLibrary.Ids.Length];
                    ulong seed = luck.Seed();
                    wallet.Remember(id, 10 * (1 + k % 5), BuyKind.None, seed, SlotLibrary.Get(id).Play(new Luck(seed)).Pay);
                }
                app.SendMessage("Lobby");
                yield return new WaitForSecondsRealtime(1);
                yield return Shot("kulup_lobi");
                app.SendMessage("ChestPanel");
                yield return new WaitForSecondsRealtime(.5f);
                yield return Shot("kulup_gorev");
                foreach (var t in club.tasks) t.done = t.goal;
                app.SendMessage("Lobby");
                app.SendMessage("ChestPanel");
                yield return new WaitForSecondsRealtime(.5f);
                yield return Shot("kulup_sandik");
                long before = wallet.Cents;
                foreach (var b in app.GetComponentsInChildren<Tap>()) if (b.Label && b.Label.Said() == "SANDIĞI AÇ") b.Press();
                yield return new WaitForSecondsRealtime(1.5f);
                yield return Shot("kulup_sandik_acik");
                Check(wallet.Cents > before && club.chest, $"sandık açıldı, para hareketi {(wallet.Cents - before) / 100m}");
                app.SendMessage("CupPanel");
                yield return new WaitForSecondsRealtime(.5f);
                yield return Shot("kulup_turnuva");
                app.SendMessage("ReplayPanel");
                yield return new WaitForSecondsRealtime(.5f);
                yield return Shot("kulup_tekrarlar");
                app.ClosePop();
                before = wallet.Cents;
                int rounds = wallet.Data.rounds;
                app.SendMessage("Watch", club.replays[0]);
                yield return Every("kulup_tekrar", 1.4f, 14, () => !app.Game.Busy);
                yield return Shot("kulup_tekrar_son");
                Check(wallet.Cents == before && wallet.Data.rounds == rounds, $"{GameList.Of(club.replays[0].game).Name} tekrarı hesabı değiştirmedi");
                app.Back();
                PlayerPrefs.SetInt("okey_mobil_gece", 1);
                app.SendMessage("Lobby");
                yield return new WaitForSecondsRealtime(1);
                yield return Shot("kulup_gece");
                PlayerPrefs.SetInt("okey_mobil_gece", night ? 1 : 0);
                app.SendMessage("Lobby");
            }
            // Seçmeli bedava dönüş: sayı oyunun numarası ile paketin sırasıdır (531: Gece Konağı, Kont).
            if (part == "secim")
                foreach (int pick in picks)
                {
                    wallet.Club.nights = pick % 10 == 0 ? 1 : 99;
                    app.Play(pick / 10);
                    var g = (SlotScreen)app.Game;
                    yield return new WaitForSecondsRealtime(1.5f);
                    long before = wallet.Cents, rounds = wallet.Data.rounds;
                    g.Preset = pick % 10;
                    g.Try(BuyKind.Free);
                    yield return Every($"p{pick}", gap > 0 ? gap : 1.2f, gap > 0 ? 900 : 34, () => !g.Busy);
                    Check(wallet.Data.rounds == rounds + 1 && wallet.Club.open.bet == 0, $"{GameList.Of(pick / 10).Name} paket {pick % 10}, para hareketi {(wallet.Cents - before) / 100m}");
                }
            // Seyrek olayları bekletmeden gösterir: dolunay turu, çarpanlı kazanç, ikiye katlama.
            if (part == "ozel")
                foreach (int id in picks)
                {
                    app.Play(id);
                    var g = (SlotScreen)app.Game;
                    yield return new WaitForSecondsRealtime(1.5f);
                    bool Moves(SlotRound r) { foreach (var s in r.Spins) foreach (var f in s.Frames) if (f.Move == FrameMove.Respin) return true; return false; }
                    bool Acts(SlotRound r, ActKind kind) { foreach (var f in r.Spins[0].Frames) foreach (var a in f.Acts) if (a.Kind == kind) return true; return false; }
                    g.Wanted = id switch
                    {
                        65 => r => r.Spins[0].Frames.Count >= 6 && r.Pay > 100, 66 => r => Acts(r, ActKind.Wilds) && r.Pay > 0, 67 => r => Acts(r, ActKind.Clover) && r.Pay > 300, 68 => r => Acts(r, ActKind.Roam), 69 => r => Acts(r, ActKind.Reveal) && r.Pay > 200, 70 => r => Acts(r, ActKind.Wilds),
                        58 => r => r.Spins[0].Frames.Count >= 5, 59 => r => Acts(r, ActKind.Surprise), 60 => r => Acts(r, ActKind.Munch) && r.Pay >= 200, 61 => r => r.Spins[0].Frames[0].Factor >= 4 && r.Pay > 0, 62 => r => r.Spins[0].Frames[0].Size >= 4 && r.Pay > 100, 63 => r => r.Spins[0].Frames.Count >= 4,
                        46 => Moves, 48 => r => r.Pay >= 300 && r.Spins[0].Factor >= 5, 50 => r => r.Spins[0].Factor > 1 && r.Pay > 200, 51 => r => r.Pay >= 500, 53 => r => Acts(r, ActKind.Wilds), 54 => r => Acts(r, ActKind.Duel), _ => r => r.Pay is >= 100 and < 2000
                    };
                    g.Try(BuyKind.None);
                    yield return Every($"o{id:00}", gap > 0 ? gap : .7f, 40, () => !g.Busy);
                    if (SlotLook.Of(id).Doubles)
                    {
                        yield return Shot($"o{id:00}_dugme");
                        long before = wallet.Cents;
                        g.SendMessage("DoublePanel");
                        yield return new WaitForSecondsRealtime(.4f);
                        yield return Shot($"o{id:00}_katla0");
                        g.TryDouble(true);
                        yield return Every($"o{id:00}_katla", .5f, 8, () => !g.Busy);
                        yield return new WaitForSecondsRealtime(.3f);
                        yield return Shot($"o{id:00}_katla_son");
                        app.ClosePop();
                        Check(wallet.Cents != before, $"{GameList.Of(id).Name} ikiye katlama, para hareketi {(wallet.Cents - before) / 100m}");
                    }
                }
            if (part == "hizli")
                foreach (int id in picks)
                {
                    app.Play(id);
                    var g = (QuickScreen)app.Game;
                    yield return new WaitForSecondsRealtime(1.5f); // açılış perdesi kalksın
                    yield return Shot($"h{id:00}_0");
                    long before = wallet.Cents, rounds = wallet.Data.rounds;
                    for (int k = 0; k < 2; k++)
                    {
                        g.Try(k);
                        yield return Every($"h{id:00}_{k + 1}", .55f, id == 33 ? 24 : 9, () => !g.Busy);
                    }
                    yield return new WaitForSecondsRealtime(.4f);
                    yield return Shot($"h{id:00}_son");
                    Check(wallet.Data.rounds > rounds, $"{GameList.Of(id).Name} {wallet.Data.rounds - rounds} tur, para hareketi {(wallet.Cents - before) / 100m}");
                }
            // Efektler açıkken kare süresi: ekran görüntüsü alınmaz, kare sınırı kaldırılır.
            if (part == "hiz")
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                foreach (int id in picks)
                {
                    app.Play(id);
                    yield return new WaitForSecondsRealtime(1.5f);
                    var times = new System.Collections.Generic.List<float>();
                    float end = Time.realtimeSinceStartup + 8;
                    for (int k = 0; Time.realtimeSinceStartup < end;)
                    {
                        if (!app.Game.Busy)
                        {
                            if (app.Game is SlotScreen s) { s.Preset = 0; s.Try(k == 0 ? BuyKind.Free : BuyKind.None); } else ((QuickScreen)app.Game).Try(k % 2);
                            k++;
                        }
                        times.Add(Time.unscaledDeltaTime * 1000);
                        yield return null;
                    }
                    times.Sort();
                    float sum = 0;
                    foreach (float t in times) sum += t;
                    float slow = times[(int)(times.Count * .99f)];
                    Check(sum / times.Count < 9 && slow < 25, $"hız {GameList.Of(id).Name}: ortalama {sum / times.Count:F1} ms, %99 {slow:F1} ms, en kötü {times[^1]:F1} ms");
                }
            }
            // Kapatırken yarım kalan tur para kaybettirmez.
            app.Play(picks.Length == 0 ? 0 : part == "secim" ? picks[0] / 10 : picks[0]);
            yield return null;
            app.Game.Hit();
            yield return null;
            app.Back();
            app.Back();
            big.Close();
            yield return null;
            Check(cash >= 0, "kapandı");
            Debug.Log($"OKEY mobil denemesi bitti hata={errors}");
            yield return new WaitForSecondsRealtime(.3f);
            Application.Quit();
        }
    }
}
