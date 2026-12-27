using System;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Kaçak mal: şüphe göstergesi, üst araması ve kayıt dışı paranın kasadan geçirilmesi.
    public sealed partial class Interface
    {
        RectTransform heat, heatFill;
        readonly RectTransform[] heatStars = new RectTransform[3];
        Text heatText;
        string heatWas;

        /// <summary>Ekranın üstünde polisin şüphesi ya da takibi: yazı ve çubuk. null: gizler.</summary>
        internal void Heat(string text, float k)
        {
            bool on = text != null && careerRoot && !careerPage && !CityHidden;
            if (heat && heat.gameObject.activeSelf != on) heat.gameObject.SetActive(on);
            if (!on) return;
            if (!heat)
            {
                heat = Surface(careerRoot, 0, 0, 400, 50, "101A2EF0", radius: 12, rimHex: "7FA8FF88", shadow: true, gradient: .1f);
                heat.name = "Polis göstergesi";
                heat.anchorMin = heat.anchorMax = heat.pivot = new Vector2(.5f, 1);
                heat.anchoredPosition = new Vector2(0, -22);
                heat.GetComponent<Image>().raycastTarget = false;
                heatText = Label(heat, "", 0, 8, 16, 380, "F2F6FF", 24, FontStyle.Bold);
                Surface(heat, 0, -13, 360, 8, "FFFFFF22", radius: 4, rimHex: null, gradient: 0).GetComponent<Image>().raycastTarget = false;
                heatFill = Surface(heat, 0, -13, 360, 8, "FFFFFFFF", radius: 4, rimHex: null, gradient: 0);
                heatFill.GetComponent<Image>().raycastTarget = false;
                heatFill.pivot = new Vector2(0, .5f);
                heatFill.anchoredPosition = new Vector2(-180, -13);
                // Kademe: sağda üç nişan; aranma büyüdükçe yanar.
                for (int i = 0; i < 3; i++)
                {
                    heatStars[i] = Surface(heat, 218 + i * 27, 0, 22, 22, "FFFFFFFF", radius: 11, rimHex: "0B1220FF", gradient: .15f);
                    heatStars[i].GetComponent<Image>().raycastTarget = false;
                    Label(heatStars[i], "★", 0, 1, 14, 22, "0B1220", 20);
                }
                careerFade.transform.SetAsLastSibling();
                heatWas = null;
            }
            int level = CareerMode.State.Wanted;
            for (int i = 0; i < 3; i++)
            {
                if (heatStars[i].gameObject.activeSelf != level > 0) heatStars[i].gameObject.SetActive(level > 0);
                bool lit = i < level && (i < level - 1 || Mathf.Repeat(Time.unscaledTime, .8f) < .5f);
                heatStars[i].GetComponent<Image>().color = ColorOf(lit ? "FF4A3A" : "44506A");
            }
            if (heatWas != text) heatText.text = Lang.T(heatWas = text);
            k = Mathf.Clamp01(k);
            heatFill.sizeDelta = new Vector2(Mathf.Max(8, 360 * k), 8);
            heatFill.GetComponent<Image>().color = Color.Lerp(ColorOf("FFC83A"), ColorOf("FF4A3A"), k * k);
        }

        /// <summary>Memur çantaya bakmak ister: açılır, ikramla geçiştirilir ya da kaçılır. done: kaçtıysa true.</summary>
        internal void SearchTalk(bool foot, Func<Vector3?> face, Action<bool> done)
        {
            var s = CareerMode.State;
            Func<Vector3> at = () => face() ?? HouseMode.Eye.transform.position + HouseMode.Eye.transform.forward * 2;
            string who = foot ? CityCrowd.Officer : "Trafik polisi", role = "Üst araması";
            void Ask(string say)
            {
                var treat = s.Treat;
                bool can = s.CanTreat;
                var open = new TalkOption("Çantayı aç", Open, "24563A");
                var offer = new TalkOption(treat == null ? "İkram edecek bir şeyin yok" : $"Bir {s.RecipeBook[treat.recipe].name} ikram et  ·  %{s.TreatOdds}", () =>
                {
                    bool heard = s.GiveTreat(UnityEngine.Random.value);
                    if (!heard) { Ask("Rüşvet mi bu? Tadı güzelmiş gerçi. Aç bakalım çantayı."); return; }
                    ScreenSound.Play("cay", .8f);
                    Talk(who, role, new[] { "Eline sağlık. Hadi, bugün seni görmemiş olayım." }, at, new TalkOption("Kolay gelsin memur bey", () => End(false)));
                }, "1F4F6A", off: !can);
                if (foot) Talk(who, role, new[] { say }, at, open, offer, new TalkOption("Kaç!", () => End(true), "7A2418"));
                else Talk(who, role, new[] { say }, at, open, offer);
            }
            Ask(foot ? "Pek telaşlısın. Çantada ne var, bir bakalım." : "İhbar geldi, çantaya da bir bakacağız.");

            void Open()
            {
                var end = s.Search(UnityEngine.Random.value, out int taken, out int fine);
                CareerMode.Save();
                careerRunner.MoneyChanged();
                if (end is SearchEnd.Clean or SearchEnd.Hidden)
                {
                    Talk(who, role, new[] { end == SearchEnd.Hidden ? "Boş bavul… Peki, kusura bakma. İyi günler." : "Temizmiş. Kusura bakma, işimiz bu." }, at, new TalkOption("Estağfurullah", () => End(false)));
                    return;
                }
                bool jail = end == SearchEnd.Caught;
                Action close = () => { if (jail) Jail(fine); else End(false); };
                var p = CareerPaper(640, 420, "Tutanak", close);
                CareerLine(p, jail ? "“Bandrol yok, fatura yok. Mal bizde kalıyor, sen de misafirimizsin.”" : "“Ev yapımı, etiketsiz. Mal bizde kalıyor; bu seferlik seni bırakıyorum.”", 104, 20, 540, NotebookInk, FontStyle.Italic);
                CareerRow(p, 42, "Giden mal", $"{taken} {Lang.T("paket")}", NotebookRed, 460);
                CareerRow(p, 2, "Ceza", Cash(fine), NotebookRed, 460);
                CareerLine(p, jail ? "Zulandaki mal yerinde duruyor. Sabaha kadar nezarethanedesin." : "Zulandaki mal yerinde duruyor. Memurlar yüzünü artık tanıyor.", -44, 17, 540, NotebookInk, FontStyle.Normal);
                Action(p, jail ? "Karakola" : "Yoluna git", -118, close, x: 0, w: 240, bg: jail ? Crimson : Pine, h: 50, fontSize: 20);
            }

            void Jail(int fine)
            {
                End(false);
                careerRunner.Arrest(fine);
            }

            void End(bool ran)
            {
                CloseCareerPage();
                CareerMode.Save();
                done(ran);
            }
        }

        /// <summary>Kayıt dışı para mekân ve işyeri kasalarından geçer: günlük sınır kadar, yüzde onu vergiye.</summary>
        internal void WashPage(Action back = null)
        {
            var s = CareerMode.State;
            var p = CareerPaper(720, 520, "Kayıt Dışı Para", back ?? CloseCareerPage);
            CareerRow(p, 128, "Elindeki kayıt dışı para", Cash(s.Dirty), NotebookRed, 560);
            CareerRow(p, 88, "Kasalardan bugün geçebilecek", Cash(s.WashLeft), NotebookGreen, 560);
            CareerRow(p, 48, "Günlük sınırın", Cash(s.WashLimit), NotebookInk, 560);
            NoteLabel(p, s.WashLimit == 0 ? "Bu para bir kasadan geçmeden harcanmaz. Eski Şekerci, kahvehane ya da bir işyeri alınca buradan geçirirsin."
                : "Her mekânının ve işyerinin kasası kendi boyunca para örter. Yüzde onu vergiye gider, kalanı cebine girer.", 0, -10, 17, 580, NotebookInk, 62, FontStyle.Italic);
            CareerLine(p, "Kayıt dışı parayla ocak başında kaçak ana malzeme de alınır.", -68, 16, 580, NotebookMuted, FontStyle.Italic);
            long all = Math.Min(s.Dirty, s.WashLeft);
            void Go(long amount)
            {
                long got = s.Wash(amount);
                if (got <= 0) return;
                ScreenSound.Play("kasa", .9f);
                careerRunner.MoneyChanged();
                CareerMode.Save();
                WashPage(back);
                Toast($"{Cash(got)} kasadan geçti, cebinde.");
            }
            Action(p, all > 0 ? $"Hepsini geçir  ·  {Cash(all)}" : "Geçirilecek para yok", -128, () => Go(all), x: all > 1000 ? -140 : 0, w: 280, bg: Pine, h: 50, fontSize: 19).interactable = all > 0;
            if (all > 1000) Action(p, $"Yarısını  ·  {Cash(all / 2)}", -128, () => Go(all / 2), x: 160, w: 240, bg: Teal, h: 50, fontSize: 18);
            Action(p, "Kapat", -196, back ?? CloseCareerPage, x: 0, w: 180, bg: Crimson, h: 42, fontSize: 17);
        }
    }
}
