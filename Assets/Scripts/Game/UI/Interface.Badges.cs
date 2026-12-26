using System.Collections;
using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Cep defterinin başarım ve yetenek sayfaları, yeni başarımın ekrana düşen kartı.
    public sealed partial class Interface
    {
        internal static string MedalArt(int badge) => $"r{CareerBadges.All[badge].Group}{CareerBadges.All[badge].Tier}";
        static readonly string[] tierInk = { "8A4B1E", "5B6470", "9A6A08" };
        static readonly string[] branchInk = { "1B5C8A", "7A5A10", "6A2F7A" };

        // Defterin üstündeki dört sekme.
        void BookTabs(Transform p, int now, float y)
        {
            var s = CareerMode.State;
            string[] names = { "Hesap", $"Başarımlar {s.BadgeCount}/{CareerBadges.All.Length}", s.SkillPoints > 0 ? $"Yetenekler ({s.SkillPoints})" : "Yetenekler", s.StoryOffered || s.StoryReady ? "Hikâye ●" : "Hikâye" };
            for (int i = 0; i < names.Length; i++)
            {
                int to = i;
                Action(p, names[i], y, () => { if (to != now) CareerBook(to); }, x: (i - 1.5f) * 156 + 16, w: 150, bg: i == now ? Pine : i == 2 && s.SkillPoints > 0 ? "8A5A18" : "6B5138", h: 36, fontSize: 16);
            }
        }

        internal void CareerBook(int page, int group = 0)
        {
            if (page == 0) CareerBook();
            else if (page == 1) BadgePage(group);
            else if (page == 2) SkillPage(-1);
            else StoryPage();
        }

        /// <summary>Kupa vitrininden de açılır.</summary>
        internal void CareerBadgePage() { if (!HouseHud.Paused) BadgePage(0); }

        void BadgePage(int group)
        {
            var s = CareerMode.State;
            var p = CareerPaper(1040, 716, "Başarımlar", CloseCareerPage);
            careerBook = true;
            BookTabs(p, 1, 240);
            for (int g = 0; g < CareerBadges.Groups.Length; g++)
            {
                int to = g, have = 0;
                for (int i = 0; i < CareerBadges.PerGroup; i++) if (s.HasBadge(g * CareerBadges.PerGroup + i)) have++;
                var tab = Surface(p, -400, 176 - g * 74, 168, 66, g == group ? "D9C49AFF" : "E9DFC6AA", radius: 8, rimHex: g == group ? "8A5A1899" : "8A6A4433", gradient: 0f);
                var hit = tab.gameObject.AddComponent<Button>();
                tab.GetComponent<Image>().raycastTarget = true;
                hit.onClick.AddListener(() => { ScreenSound.Play("tik"); BadgePage(to); });
                ScreenKit.Pic(tab, "r" + g + "2", -56, 0, 50, 50);
                NoteLabel(tab, CareerBadges.Groups[g], 28, 11, g == 3 ? 17 : 19, 122, NotebookInk, 28, FontStyle.Bold, TextAnchor.MiddleLeft);
                NoteLabel(tab, $"{have} / {CareerBadges.PerGroup}", 26, -13, 17, 108, have == CareerBadges.PerGroup ? NotebookGreen : NotebookMuted, 24, FontStyle.Normal, TextAnchor.MiddleLeft);
            }
            for (int i = 0; i < CareerBadges.PerGroup; i++)
            {
                int id = group * CareerBadges.PerGroup + i;
                var b = CareerBadges.All[id];
                bool have = s.HasBadge(id);
                long step = s.BadgeStep(id);
                float x = i % 2 == 0 ? -108 : 270, y = 172 - i / 2 * 91;
                var cell = Surface(p, x, y, 368, 84, have ? "F3E6C4FF" : "E9DFC688", radius: 10, rimHex: have ? "B8893E99" : "8A6A4433", gradient: 0f);
                var medal = ScreenKit.Pic(cell, MedalArt(id), -143, 0, 72, 72);
                if (!have) medal.color = new Color(.36f, .33f, .30f, .42f);
                NoteLabel(cell, b.Name, 42, 21, 21, 268, have ? tierInk[b.Tier] : NotebookInk, 28, FontStyle.Bold, TextAnchor.MiddleLeft);
                CareerLine(cell, b.Note, -4, 16, 268, have ? NotebookInk : NotebookMuted, align: TextAnchor.MiddleLeft, x: 42);
                if (have) NoteLabel(cell, $"{CareerBadges.Tiers[b.Tier]}  ·  +{CareerBadges.TierFame[b.Tier]} ün alındı", 42, -26, 15, 268, NotebookGreen, 24, FontStyle.Normal, TextAnchor.MiddleLeft);
                else
                {
                    const float wide = 150;
                    Surface(cell, -17, -27, wide, 9, "5249402E", radius: 4, rimHex: null, gradient: 0f);
                    float part = Mathf.Clamp01(step / (float)b.Goal);
                    if (part > 0) Surface(cell, -17 - wide / 2 * (1 - part), -27, Mathf.Max(8, wide * part), 9, "A8761CFF", radius: 4, rimHex: null, gradient: 0f);
                    NoteLabel(cell, b.Goal == 1 ? CareerBadges.Tiers[b.Tier] : $"{ScreenKit.Short(step)} / {ScreenKit.Short(b.Goal)}", 122, -27, 15, 110, NotebookMuted, 24, FontStyle.Normal, TextAnchor.MiddleLeft);
                }
            }
            int next = CareerState.BadgesPerPoint - s.BadgeCount % CareerState.BadgesPerPoint;
            CareerLine(p, $"Her {CareerState.BadgesPerPoint} başarım bir yetenek puanı verir. Sıradaki puana {next} kaldı.", -284, 19, 560, NotebookDeep, FontStyle.Bold, TextAnchor.MiddleLeft, -190);
            Action(p, "Kapat", -288, CloseCareerPage, x: 400, w: 150, bg: Crimson, h: 40, fontSize: 17);
        }

        // Üç dal yan yana; alttan üste üç sıra. Seçilen yetenek alttaki şeritte anlatılır.
        internal void SkillPage(int picked)
        {
            var s = CareerMode.State;
            var p = CareerPaper(1040, 716, "Yetenekler", CloseCareerPage);
            careerBook = true;
            BookTabs(p, 2, 240);
            const float top = 128, gapY = 116, size = 78;
            Vector2 At(int id)
            {
                var k = SkillTree.All[id];
                int row = 0, count = 0;
                for (int i = 0; i < SkillTree.All.Length; i++)
                    if (SkillTree.All[i].Branch == k.Branch && SkillTree.All[i].Tier == k.Tier) { if (i < id) row++; count++; }
                return new Vector2((k.Branch - 1) * 318 + (row - (count - 1) / 2f) * 142, top - gapY * 2 + k.Tier * gapY);
            }
            for (int b = 0; b < 3; b++)
            {
                Surface(p, (b - 1) * 318, 14, 306, 396, "E9DFC680", radius: 14, rimHex: "8A6A4440", gradient: 0f);
                NoteLabel(p, SkillTree.Branches[b], (b - 1) * 318, 196, 24, 280, branchInk[b], 32, FontStyle.Bold);
            }
            // Bağlar düğmelerin altında kalır.
            for (int i = 0; i < SkillTree.All.Length; i++)
                for (int j = 0; j < SkillTree.All.Length; j++)
                {
                    if (SkillTree.All[i].Branch != SkillTree.All[j].Branch || SkillTree.All[j].Tier != SkillTree.All[i].Tier + 1) continue;
                    Vector2 a = At(i), c = At(j), d = c - a;
                    var line = Box(p, (a.x + c.x) / 2, (a.y + c.y) / 2 - 8, d.magnitude, s.Has((Skill)i) ? 5 : 3, s.Has((Skill)i) ? "B8893EDD" : "5249402E");
                    line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                }
            for (int i = 0; i < SkillTree.All.Length; i++)
            {
                int id = i;
                var info = SkillTree.All[i];
                bool have = s.Has((Skill)i), can = s.CanLearn((Skill)i, out _);
                var at = At(i);
                var plate = Surface(p, at.x, at.y, size + 10, size + 10, have ? "F6E2AEFF" : can ? "F3EAD2FF" : "D8CDB4FF", radius: 22, rimHex: picked == i ? "A8231BFF" : have ? "B8893EFF" : can ? "175C36CC" : "8A6A4455", gradient: 0f);
                plate.GetComponent<Image>().raycastTarget = true;
                plate.gameObject.AddComponent<Button>().onClick.AddListener(() => { ScreenSound.Play("tik"); SkillPage(id); });
                var icon = ScreenKit.Pic(plate, $"yt{i:00}", 0, 2, size, size);
                if (!have && !can) icon.color = new Color(.55f, .52f, .48f, .55f);
                NoteLabel(p, info.Name, at.x, at.y - size / 2 - 17, 16, 140, have ? NotebookGreen : NotebookInk, 24, FontStyle.Bold);
                var cost = Surface(plate, 34, -32, 28, 28, have ? "B8893EFF" : can ? "175C36FF" : "6B5F50FF", radius: 12, rimHex: "FFFFFF66", gradient: 0f);
                NoteLabel(cost, have ? "✓" : info.Cost.ToString(), 0, 0, 18, 28, Cream, 28, FontStyle.Bold);
            }
            if (picked < 0)
            {
                CareerLine(p, s.SkillPoints > 0 ? $"{s.SkillPoints} puanın var. Bir yeteneğe dokun." : "Bir yeteneğe dokun, ne işe yaradığını oku.", -216, 22, 900, s.SkillPoints > 0 ? NotebookGreen : NotebookDeep, FontStyle.Bold, x: 0);
                CareerLine(p, $"Puan nereden gelir: her unvan {CareerState.PointsPerTitle}, ödenen her hafta 1, her {CareerState.BadgesPerPoint} başarım 1, büyük final {CareerState.FinalePoints}.", -248, 18, 900, NotebookMuted, x: 0);
            }
            else
            {
                var k = (Skill)picked;
                bool ok = s.CanLearn(k, out var why);
                NoteLabel(p, SkillTree.All[picked].Name, -190, -212, 24, 560, branchInk[SkillTree.All[picked].Branch], 32, FontStyle.Bold, TextAnchor.MiddleLeft);
                CareerLine(p, SkillTree.All[picked].Note, -244, 19, 640, NotebookInk, align: TextAnchor.MiddleLeft, x: -150);
                if (ok) Action(p, $"Öğren  ({SkillTree.All[picked].Cost} puan)", -230, () =>
                    {
                        if (!CareerMode.State.Learn(k)) return;
                        ScreenSound.Play("carpan");
                        careerRunner.MoneyChanged();
                        SkillPage(picked);
                    }, x: 372, w: 210, bg: Pine, h: 46, fontSize: 18);
                else CareerLine(p, s.Has(k) ? "Öğrendin" : why, -230, 18, 250, s.Has(k) ? NotebookGreen : NotebookRed, FontStyle.Bold, x: 368);
            }
            CareerLine(p, $"Puanın: {s.SkillPoints}     Öğrendiğin: {s.SkillCount} / {SkillTree.All.Length}", -290, 20, 560, NotebookDeep, FontStyle.Bold, TextAnchor.MiddleLeft, -190);
            Action(p, "Kapat", -290, CloseCareerPage, x: 400, w: 150, bg: Crimson, h: 40, fontSize: 17);
        }

        // ---------- Yeni başarım kartı ----------

        readonly Queue<(int id, string name, string note)> newBadges = new();
        bool badgeShowing;

        /// <summary>Kazanılan başarımları sıraya koyar; kartlar tek tek üstten iner.</summary>
        internal void BadgesWon(List<int> list)
        {
            // Eski bir kayıt açılınca bir anda çok başarım gelir: en değerlisinin resmiyle tek kart.
            if (list.Count > 3)
            {
                int top = list[0], fame = 0;
                foreach (int i in list) { fame += CareerBadges.TierFame[CareerBadges.All[i].Tier]; if (CareerBadges.All[i].Tier > CareerBadges.All[top].Tier) top = i; }
                newBadges.Enqueue((top, $"{list.Count} başarım birden", $"Hepsi defterinde (Tab)  ·  +{fame} ün"));
            }
            else foreach (int i in list) newBadges.Enqueue((i, CareerBadges.All[i].Name, $"{CareerBadges.All[i].Note}  ·  +{CareerBadges.TierFame[CareerBadges.All[i].Tier]} ün"));
            if (!badgeShowing && newBadges.Count > 0 && careerRoot) app.StartCoroutine(ShowBadges());
        }

        IEnumerator ShowBadges()
        {
            badgeShowing = true;
            while (newBadges.Count > 0)
            {
                // Karanlık ekranda, finalde ve açık sayfanın üstünde beklesin.
                while (careerRoot && (careerFade.alpha > .3f || finale || HouseHud.Paused)) yield return null;
                if (!careerRoot) break;
                var (id, name, note) = newBadges.Dequeue();
                var b = CareerBadges.All[id];
                var card = Surface(careerRoot, 0, 0, 430, 92, "1A1410F2", radius: 16, rimHex: b.Tier == 2 ? "F5C04ADD" : b.Tier == 1 ? "C8D2E0BB" : "C98A4ABB", shadow: true, gradient: .08f);
                card.anchorMin = card.anchorMax = card.pivot = new Vector2(.5f, 1);
                card.localScale = Vector3.one * .78f;
                var ray = ScreenKit.Pic(card, "isin", -168, 0, 150, 150);
                ray.material = ScreenKit.Glow;
                ray.color = ScreenKit.Hex(b.Tier == 2 ? "F5C04A" : b.Tier == 1 ? "A8C0E0" : "D98A4A", .55f);
                var medal = ScreenKit.Pic(card, MedalArt(id), -168, 0, 84, 84);
                Label(card, "BAŞARIM", 42, 28, 13, 300, HudAccent, 20, FontStyle.Bold).alignment = TextAnchor.MiddleLeft;
                Label(card, name, 42, 4, 23, 300, Cream, 30, FontStyle.Bold).alignment = TextAnchor.MiddleLeft;
                Label(card, note, 42, -23, 14, 300, HudText, 22).alignment = TextAnchor.MiddleLeft;
                ScreenSound.Play(b.Tier == 2 ? "boynuz" : "kazan1", .8f);
                float aside = (Okey.Game.Phone.Current?.IsOpen ?? false) ? -132 : 0;
                for (float t = 0; t < 4.1f && card; t += Time.unscaledDeltaTime)
                {
                    float inn = ScreenKit.Back(t / .45f), away = ScreenKit.InOut((t - 3.7f) / .4f);
                    // Elde telefon varken kart onun soluna iner.
                    aside = Mathf.MoveTowards(aside, (Okey.Game.Phone.Current?.IsOpen ?? false) ? -132 : 0, Time.unscaledDeltaTime * 500);
                    card.anchoredPosition = new Vector2(aside, Mathf.LerpUnclamped(120, -20, inn) + away * 140);
                    card.SetAsLastSibling();
                    ray.rectTransform.localRotation = Quaternion.Euler(0, 0, t * 24);
                    medal.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(.3f, 1, ScreenKit.Back((t - .15f) / .5f));
                    yield return null;
                }
                if (card) Object.Destroy(card.gameObject);
            }
            badgeShowing = false;
        }
    }
}
