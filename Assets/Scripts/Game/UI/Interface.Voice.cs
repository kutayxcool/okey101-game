using System;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Sesli konuşmanın göstergeleri: konuşanların adı solda belirir; duraklatma menüsündeki sayfada kip, mikrofon ve kişi susturma vardır.
    public sealed partial class Interface
    {
        sealed class VoicePill
        {
            public RectTransform Root;
            public Text Name;
            public readonly RectTransform[] Bars = new RectTransform[4];
            public float Until;
        }

        RectTransform voiceRoot;
        readonly System.Collections.Generic.List<VoicePill> voicePills = new();
        GameObject voiceCard;

        internal bool VoiceCardOpen => voiceCard && voiceCard.activeSelf;

        internal void VoicePills(VoiceChat voice)
        {
            var v = app.View;
            int shown = 0;
            if (voice.Company && voice.Sending) Pill(shown++, "Sen", voice.Level, "7CE6B8");
            if (TownLife.On) foreach (int m in TownLife.Current.Friends) if (voice.TownLevel(m) is var loud and > .012f) Pill(shown++, TownLife.Current.NameOf(m), loud, "FFD27A");
            if (v?.chairs != null && voice.Company)
            {
                for (int s = 0; s < v.chairs.Length; s++)
                {
                    float level = voice.LevelOf(s);
                    if (s != v.me && level > .012f) Pill(shown++, v.chairs[s].name, level, "FFD27A");
                }
            }
            // Kariyerde sol üst köşe gün ve para kartınındır.
            if (voiceRoot) voiceRoot.anchoredPosition = CareerMode.Active && !CareerMode.AtTable ? new Vector2(286, -14) : new Vector2(16, -128); // sokakta para kartının sağında
            for (int i = shown; i < voicePills.Count; i++)
                if (voicePills[i].Root && voicePills[i].Root.gameObject.activeSelf && (Time.unscaledTime > voicePills[i].Until || voicePills.FindIndex(0, shown, p => p.Name.text == voicePills[i].Name.text) >= 0)) voicePills[i].Root.gameObject.SetActive(false);
        }

        void Pill(int i, string name, float level, string color)
        {
            if (!voiceRoot)
            {
                voicePills.Clear();
                voiceRoot = Rect(canvas, 0, 0, 0, 0);
                voiceRoot.name = "Konuşanlar";
                voiceRoot.anchorMin = voiceRoot.anchorMax = voiceRoot.pivot = new Vector2(0, 1);
                voiceRoot.anchoredPosition = new Vector2(16, -128);
            }
            while (voicePills.Count <= i)
            {
                var p = new VoicePill { Root = Surface(voiceRoot, 0, 0, 150, 24, "0A0E0C96", radius: 12, rimHex: "FFFFFF14", gradient: .03f) };
                p.Root.pivot = new Vector2(0, 1);
                p.Root.anchoredPosition = new Vector2(0, -voicePills.Count * 29);
                p.Name = Label(p.Root, "", 16, 0, 12, 104, Cream, 20, FontStyle.Bold);
                p.Name.alignment = TextAnchor.MiddleLeft;
                for (int k = 0; k < 4; k++) p.Bars[k] = Surface(p.Root, -61 + k * 5, 0, 3, 6, "FFFFFF", radius: 2, rimHex: null, gradient: 0);
                voicePills.Add(p);
            }
            var pill = voicePills[i];
            voiceRoot.SetAsLastSibling();
            pill.Root.gameObject.SetActive(true);
            pill.Until = Time.unscaledTime + .35f;
            if (pill.Name.text != name) pill.Name.text = name;
            for (int k = 0; k < 4; k++)
            {
                float wave = .55f + .45f * Mathf.Sin(Time.unscaledTime * (9 + k * 2.3f) + k * 1.7f);
                pill.Bars[k].sizeDelta = new Vector2(3, 4 + Mathf.Clamp01(level * 1.6f) * wave * 12);
                pill.Bars[k].GetComponent<Image>().color = ColorOf(color);
            }
        }

        void OpenVoiceCard(Transform overlay)
        {
            CloseVoiceCard();
            if (pauseCard) pauseCard.SetActive(false);
            var v = app.View;
            var people = new System.Collections.Generic.List<string>();
            for (int s = 0; s < (v?.chairs?.Length ?? 0); s++) if (s != v.me && !v.chairs[s].bot && !string.IsNullOrEmpty(v.chairs[s].name)) people.Add(v.chairs[s].name);
            if (TownLife.On) foreach (int m in TownLife.Current.Friends) if (!people.Contains(TownLife.Current.NameOf(m))) people.Add(TownLife.Current.NameOf(m));
            float h = 420 + Mathf.Max(1, people.Count) * 48, top = h / 2;
            var c = Surface(overlay, 0, 0, 560, h, "0C100EF4", radius: 14, rimHex: HudRim, shadow: true, gradient: .04f);
            c.GetComponent<Image>().raycastTarget = true;
            voiceCard = c.gameObject;
            Label(c, "SESLİ KONUŞMA", 0, top - 32, 20, 520, HudText, 30, FontStyle.Bold);
            Box(c, 0, top - 54, 500, 1f, "FFFFFF1E");
            for (int m = 0; m < 3; m++)
            {
                int mode = m;
                bool on = prefs.voiceMode == m;
                Action(c, VoiceChat.Modes[m], top - 88, () => { prefs.voiceMode = mode; prefs.Apply(true); OpenVoiceCard(overlay); },
                    (m - 1) * 166, 158, on ? Pine : "363D47", 42, accentHex: on ? "7CE6B8" : null, fontSize: 14);
            }
            var devices = Microphone.devices;
            int at = Mathf.Max(0, Array.IndexOf(devices, prefs.micDevice));
            string Short(string n) => n.Length > 44 ? n[..43] + "…" : n;
            Action(c, devices.Length == 0 ? "Mikrofon bulunamadı" : "Mikrofon: " + Short(devices[at]), top - 142, () =>
            {
                if (devices.Length == 0) return;
                prefs.micDevice = devices[(at + 1) % devices.Length];
                prefs.Apply(true);
                app.Voice.Close();
                OpenVoiceCard(overlay);
            }, 0, 490, Walnut, 40, accentHex: SoftGold, fontSize: 13);
            // Mikrofonun canlı düzeyi: konuşunca dolar, kimseye gitmez.
            Surface(c, 0, top - 180, 490, 10, "FFFFFF14", radius: 5, rimHex: null, gradient: 0);
            var fill = Surface(c, -245, top - 180, 0, 10, "7CE6B8", radius: 5, rimHex: null, gradient: 0);
            fill.pivot = new Vector2(0, .5f);
            c.gameObject.AddComponent<VoiceMeterBar>().Begin(app.Voice, fill, 490);
            Label(c, "Mikrofonunu dene: konuşunca çubuk dolar, bu sayfadayken sesin kimseye gitmez.", 0, top - 202, 12, 520, HudText, 22);
            CreateSlider(c, "Konuşma Seviyesi", 0, top - 252, 480, 46, min: 0f, max: 1.5f, initial: prefs.voiceVolume, wholeNumbers: false,
                formatValue: x => $"%{Mathf.RoundToInt(x * 100f)}", onChanged: x => prefs.voiceVolume = x, fillHex: Amber, bgHex: Walnut);
            float y = top - 306;
            if (people.Count == 0) Label(c, TownLife.On ? "Mahallede başka kimse yok." : "Masada başka insan yok.", 0, y, 14, 500, HudText, 26);
            foreach (string name in people)
            {
                bool quiet = app.Voice.Muted(name);
                Action(c, quiet ? $"{name}: susturuldu" : $"{name}: duyuluyor", y, () => { app.Voice.Mute(name, !quiet); OpenVoiceCard(overlay); }, 0, 490,
                    quiet ? "5A2A26" : "1E4B42EE", 40, accentHex: quiet ? "FF9E94" : "7CE6B8", fontSize: 14);
                y -= 48;
            }
            Action(c, "← Geri", -top + 38, () =>
            {
                prefs.Apply(true);
                if (CareerMode.Active && !CareerMode.AtTable) { CloseTownVoice(); return; }
                CloseVoiceCard();
                if (pauseCard) pauseCard.SetActive(true);
            }, 0, 240, Pine, 40, accentHex: Gold, fontSize: 15);
        }

        // Deneme çekimi: duraklatma menüsünü ses sayfasıyla açar.
        internal void VoiceShot(bool on)
        {
            resume.SetActive(on);
            if (on) OpenVoiceCard(resume.transform); else { CloseVoiceCard(); Lock(); }
        }

        internal void CloseVoiceCard()
        {
            if (voiceCard) UnityEngine.Object.Destroy(voiceCard);
            voiceCard = null;
        }

        sealed class VoiceMeterBar : MonoBehaviour
        {
            VoiceChat voice;
            RectTransform bar;
            float width;
            internal void Begin(VoiceChat v, RectTransform b, float w) { voice = v; bar = b; width = w; }
            void OnEnable() { if (voice) voice.Testing = true; }
            void OnDisable() { if (voice) voice.Testing = false; }
            void Update()
            {
                voice.Testing = true;
                bar.sizeDelta = new Vector2(width * Mathf.Clamp01(voice.Level * 1.4f), 10);
            }
        }
    }
}
