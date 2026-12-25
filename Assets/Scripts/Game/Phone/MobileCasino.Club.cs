using System;
using System.Collections;
using System.Collections.Generic;
using Okey.Core.Mobile;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Lobinin kulüp bölümü: günlük görevler ve sandık, haftalık turnuva, kazanç tekrarları, gece teması.
    internal sealed partial class MobileCasino
    {
        // ---------- Gece teması ----------

        const string NightKey = "okey_mobil_gece";
        static bool Night { get => PlayerPrefs.GetInt(NightKey, 0) == 1; set => PlayerPrefs.SetInt(NightKey, value ? 1 : 0); }
        Image cover;

        /// <summary>Gecede arka plan ve kartlar kısılır, süzülen ışıklar kapanır.</summary>
        void Dress()
        {
            cover.color = Night ? new Color(.17f, .16f, .24f) : new Color(.62f, .6f, .72f);
            air.gameObject.SetActive(!Night);
        }
        static Color Lit(string hex, float a = 1) { var c = ScreenKit.Hex(hex, a); return Night ? new Color(c.r * .55f, c.g * .55f, c.b * .62f, c.a) : c; }

        void NightButton(Transform bar, float x)
        {
            var b = ScreenKit.Btn(bar, x, 0, 52, 50, "", ScreenKit.Hex(Night ? "3A3468" : "241E48"), () => { Night = !Night; Dress(); Lobby(); }, 20, 24);
            ScreenKit.Pic(b.transform, "u_gece", 0, 0, 38, 38).color = Night ? Color.white : new Color(.62f, .62f, .74f);
        }

        // ---------- Afişler ----------

        static string TaskText(DayTask t) => (TaskKind)t.kind switch
        {
            TaskKind.Rounds => $"{t.goal} tur oyna",
            TaskKind.Wins => $"{t.goal} kez bahsinden çok kazan",
            TaskKind.Factor => $"Tek turda bahsin {t.goal / 100} katını kazan",
            TaskKind.Games => $"{t.goal} farklı oyun oyna",
            TaskKind.Named => $"{GameList.Of(t.game).Name} oyununda {t.goal} tur",
            TaskKind.Quick => $"Hızlı oyunlarda {t.goal} tur oyna",
            _ => $"Toplam bahsin {t.goal / 100} katını kazan"
        };

        static string TaskCount(DayTask t) => (TaskKind)t.kind is TaskKind.Factor or TaskKind.Total ? $"{t.done / 100}/{t.goal / 100}" : $"{t.done}/{t.goal}";

        /// <summary>Listenin başındaki iki afiş; yüksekliğini verir.</summary>
        float Banners(RectTransform body, float y, float width)
        {
            const float high = 176;
            float w = (width - 24) / 2 - 9;
            var tasks = Banner(body, -w / 2 - 9, y, w, high, Wallet.ChestReady ? "B8741A" : "3A1E78", ChestPanel);
            ScreenKit.Pic(tasks, Wallet.Club.chest ? "u_sandik1" : "u_sandik0", w / 2 - 76, 4, 118, 118);
            ScreenKit.Shade(ScreenKit.Txt(tasks, "Günlük görevler", -w / 2 + 170, high / 2 - 26, 300, 36, 25, Color.white, TextAnchor.MiddleLeft, true));
            ScreenKit.Txt(tasks, Wallet.Club.chest ? "Sandığı açtın, yarın yenisi var" : Wallet.ChestReady ? "Sandık hazır, aç!" : $"{Wallet.TasksDone}/{MobileWallet.TaskCount} bitti", w / 2 - 250, high / 2 - 26, 240, 30, 18, amber, TextAnchor.MiddleRight, true);
            for (int i = 0; i < Wallet.Club.tasks.Count; i++)
            {
                var t = Wallet.Club.tasks[i];
                float ty = high / 2 - 66 - i * 38, tw = w - 190;
                var row = ScreenKit.Plate(tasks, -w / 2 + 22 + tw / 2, ty, tw, 32, new Color(0, 0, 0, .42f), 14);
                float full = Mathf.Clamp01((float)t.done / t.goal);
                if (full > 0) ScreenKit.Plate(row.transform, -tw / 2 + Mathf.Max(28, tw * full) / 2, 0, Mathf.Max(28, tw * full), 32, ScreenKit.Hex(t.Full ? "2FA84A" : "8A4AF0", .85f), 14);
                ScreenKit.Txt(row.transform, TaskText(t), -30, 0, tw - 90, 30, 17, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row.transform, t.Full ? "BİTTİ" : TaskCount(t), tw / 2 - 48, 0, 80, 30, 17, t.Full ? Color.white : amber, TextAnchor.MiddleRight, true);
            }
            if (Wallet.ChestReady) Gloss.On(tasks, w, high, 2.2f, .34f);

            bool prize = Wallet.Club.prize > 0;
            var cup = Banner(body, w / 2 + 9, y, w, high, prize ? "1F8A4A" : "0E4A78", CupPanel);
            int rank = Wallet.CupRank;
            ScreenKit.Pic(cup, "isin", w / 2 - 86, 0, 190, 190).color = ScreenKit.Hex("FFD873", .35f);
            ScreenKit.Pic(cup, "u_kupa", w / 2 - 82, 0, 134, 134);
            ScreenKit.Shade(ScreenKit.Txt(cup, "Haftalık turnuva", -w / 2 + 170, high / 2 - 26, 300, 36, 25, Color.white, TextAnchor.MiddleLeft, true));
            int left = 7 - Wallet.CupDay;
            string[] lines = prize
                ? new[] { $"Geçen hafta {Wallet.Club.lastRank}. oldun!", $"{ScreenKit.Cash(Wallet.Club.prize)} ödülün bekliyor", "Almak için dokun" }
                : new[] { Wallet.Club.points > 0 ? $"{rank}. sıradasın, {Points(Wallet.Club.points)} puan" : "Bir kazançla tabloya gir", left == 1 ? "Bugün son gün" : $"Bitmesine {left} gün", $"Birinciye {ScreenKit.Cash(MobileWallet.CupPrizes[0])}, ilk {MobileWallet.CupPaid} kişiye ödül" };
            for (int i = 0; i < 3; i++) ScreenKit.Txt(cup, lines[i], -w / 2 + 22 + (w - 210) / 2, high / 2 - 66 - i * 36, w - 210, 32, i == 0 ? 22 : 18, i == 0 ? amber : Color.white, TextAnchor.MiddleLeft, i == 0);
            if (prize) Gloss.On(cup, w, high, 2.2f, .34f);
            return high + 14;
        }

        static string Points(long points) => (points / 100m).ToString("#,0.#", ScreenKit.Turkish);

        RectTransform Banner(RectTransform body, float x, float y, float w, float h, string hex, Action click)
        {
            var c = ScreenKit.Plate(body, 0, 0, w, h, Lit(hex, .96f), 22, .3f);
            Pin(c.rectTransform, x, y - h / 2);
            ScreenKit.Rim(c.transform, new Color(1, 1, 1, .26f), 22, 2);
            c.raycastTarget = true;
            Tap.On(c, click, null).Hover = 1.012f;
            return c.rectTransform;
        }

        // ---------- Görev sandığı ----------

        void ChestPanel()
        {
            var p = Pop(900, 620, "Günlük Görevler");
            var club = Wallet.Club;
            for (int i = 0; i < club.tasks.Count; i++)
            {
                var t = club.tasks[i];
                var row = ScreenKit.Plate(p, 0, 196 - i * 66, 780, 56, ScreenKit.Hex(t.Full ? "1F6A3A" : "221C44"), 18);
                ScreenKit.Txt(row.transform, TaskText(t), -80, 0, 580, 40, 22, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row.transform, t.Full ? "BİTTİ" : TaskCount(t), 300, 0, 150, 40, 22, t.Full ? ScreenKit.Hex("8AF0A0") : amber, TextAnchor.MiddleRight, true);
            }
            var rays = ScreenKit.Pic(p, "isin", -200, -110, 360, 360);
            rays.material = ScreenKit.Glow;
            rays.color = ScreenKit.Hex("FFB03A", Wallet.ChestReady ? .6f : .2f);
            rays.gameObject.AddComponent<SlowTurn>().Speed = 14;
            var chest = ScreenKit.Pic(p, club.chest ? "u_sandik1" : "u_sandik0", -200, -110, 210, 210);
            var sparks = Sparks.On(p);
            var won = BigNumber.On(p, 170, -70, 62, room: 420);
            var note = ScreenKit.Txt(p, "", 170, -132, 440, 56, 19, soft);
            note.text = club.chest ? "Bugünün sandığını açtın. Görevler sabah yenilenir." : Wallet.ChestReady ? "Üç görev de bitti!" : $"Üç görev bitince sandık açılır: {ScreenKit.Cash(Wallet.ChestPrize(0))} ile {ScreenKit.Cash(Wallet.ChestPrize(MobileWallet.ChestPrizes.Length - 1))} arası.";
            Tap go = null;
            go = ScreenKit.Btn(p, 170, -220, 300, 76, "SANDIĞI AÇ", ScreenKit.Hex("E8304A"), () =>
            {
                go.Enabled = false;
                int step = Wallet.OpenChest(Luck.Fresh(), out long prize);
                Touch();
                if (step >= 0) StartCoroutine(Open(step, prize));
            }, 27, 22);
            go.Enabled = Wallet.ChestReady;

            IEnumerator Open(int step, long prize)
            {
                ScreenSound.Play("gerilim", .7f);
                for (float t = 0; t < 1 && chest; t += Time.unscaledDeltaTime / .9f)
                {
                    chest.rectTransform.localRotation = Quaternion.Euler(0, 0, 9 * t * Mathf.Sin(t * 60));
                    chest.rectTransform.localScale = Vector3.one * (1 + .12f * t);
                    yield return null;
                }
                if (!chest) yield break;
                chest.rectTransform.localRotation = Quaternion.identity;
                chest.rectTransform.localScale = Vector3.one * 1.15f;
                chest.sprite = ScreenKit.Art("u_sandik1");
                ScreenSound.Play("kutuac");
                ScreenSound.Play(step >= 3 ? "kazan2" : "kazan1");
                var at = new Vector2(-200, -110);
                sparks.Wave(at, ScreenKit.Hex("FFD873"), 460, .6f);
                sparks.Coins(at, 24 + step * 12, 900, 48, .8f);
                sparks.Confetti(860, 300, 50 + step * 20);
                won.Value = ScreenKit.Cash(prize);
                Punch.Hit(won, .3f);
                note.text = "Bakiyene geçti!";
                if (!Game) Lobby();
                if (pop) pop.SetAsLastSibling();
            }
        }

        // ---------- Turnuva ----------

        void CupPanel()
        {
            if (Wallet.Club.prize > 0)
            {
                long prize = Wallet.TakeCup();
                Touch();
                ScreenSound.Play("kazan2");
                Say($"Turnuva ödülün {ScreenKit.Cash(prize)} bakiyene geçti!", "8AF0A0");
                Lobby();
                return;
            }
            float h = Mathf.Min(760, H - 30);
            var p = Pop(900, h, "Haftalık Turnuva");
            ScreenKit.Txt(p, $"Her turda kazandığın kat kadar puan alırsın (bir turda en çok {MobileWallet.CupPointMost / 100}). Bahsin büyüklüğü önemli değil.", 0, h / 2 - 88, 820, 30, 18, soft);
            var list = ScreenKit.List(p, 0, -44, 840, h - 210, 60);
            var table = Wallet.CupTable();
            float y = -4;
            for (int i = 0; i < table.Count; i++)
            {
                var r = table[i];
                var row = ScreenKit.Plate(list.content, 0, 0, 810, 44, ScreenKit.Hex(r.Mine ? "8A3AF0" : i < 3 ? "4A3A14" : i < MobileWallet.CupPaid ? "221C44" : "17132E"), 14);
                Pin(row.rectTransform, 0, y - 22);
                ScreenKit.Txt(row.transform, i + 1 + ".", -360, 0, 70, 36, 21, i < 3 ? amber : Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row.transform, r.Who, -170, 0, 300, 36, 21, Color.white, TextAnchor.MiddleLeft, r.Mine);
                ScreenKit.Txt(row.transform, Points(r.Points) + " puan", 120, 0, 220, 36, 20, Color.white, TextAnchor.MiddleRight, true);
                if (i < MobileWallet.CupPaid) ScreenKit.Txt(row.transform, ScreenKit.Cash(MobileWallet.CupPrizes[i]), 310, 0, 150, 36, 20, ScreenKit.Hex("8AF0A0"), TextAnchor.MiddleRight, true);
                y -= 50;
            }
            list.content.sizeDelta = new Vector2(840, -y + 4);
            int rank = Wallet.CupRank;
            list.verticalNormalizedPosition = Wallet.Club.points > 0 ? 1 - Mathf.Clamp01((rank - 5f) / (table.Count - 8)) : 1;
            int left = 7 - Wallet.CupDay;
            ScreenKit.Pic(p, "u_kupa", -382, h / 2 - 48, 74, 74);
            ScreenKit.Txt(p, (Wallet.Club.points > 0 ? $"{rank}. sıradasın" : "Bu hafta henüz puanın yok") + "   ·   " + (left == 1 ? "bugün son gün" : $"{left} gün kaldı") + "   ·   ödül hafta bitince yatar", 0, -h / 2 + 34, 820, 34, 20, amber, heavy: true);
        }

        // ---------- Kazanç tekrarı ----------

        void ReplayPanel()
        {
            var list = Wallet.Club.replays;
            var p = Pop(920, 620, "En Büyük Kazançların");
            if (list.Count == 0) { ScreenKit.Txt(p, "Bir slotta bahsinin 10 katını kazanınca tur buraya yazılır,\nistediğin zaman baştan izlersin.", 0, 0, 760, 90, 24, soft); return; }
            for (int i = 0; i < list.Count; i++)
            {
                var r = list[i];
                float y = 186 - i * 78;
                var row = ScreenKit.Plate(p, 0, y, 860, 70, ScreenKit.Hex(i == 0 ? "4A3A14" : "221C44"), 18);
                RoundPic.On(row.transform, "k" + r.game, -372, 0, 84, 56, 10);
                ScreenKit.Txt(row.transform, GameList.Of(r.game).Name, -180, 13, 280, 30, 21, Color.white, TextAnchor.MiddleLeft, true);
                ScreenKit.Txt(row.transform, $"{ScreenKit.Cash(r.bet)} bahis" + ((BuyKind)r.buy >= BuyKind.Free ? ", satın alınan bonus" : ""), -180, -14, 280, 24, 16, soft, TextAnchor.MiddleLeft);
                ScreenKit.Txt(row.transform, ScreenKit.Coins(r.Prize), 110, 13, 220, 32, 23, ScreenKit.Hex("8AF0A0"), TextAnchor.MiddleRight, true);
                ScreenKit.Txt(row.transform, ScreenKit.Times((int)r.pay), 110, -14, 220, 24, 17, amber, TextAnchor.MiddleRight);
                ScreenKit.Btn(row.transform, 336, 0, 150, 52, "İZLE", ScreenKit.Hex("8A3AF0"), () => Watch(r), 21, 18);
            }
        }

        void Watch(WinReplay r)
        {
            var round = MobileWallet.Rebuild(r);
            if (round == null) { Say("Bu oyunun ayarı o günden beri değişti, tur yeniden kurulamıyor.", "FF9E94"); return; }
            if (lobby) listAt = 1;
            Play(r.game);
            ((SlotScreen)Game).Watch(r, round);
        }
    }
}
