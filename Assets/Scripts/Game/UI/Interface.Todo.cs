using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    /// <summary>Sol üstteki yapılacaklar listesi: en önemli üç iş. L ile kapanır; bütün liste telefondadır.</summary>
    internal sealed class TodoHud : MonoBehaviour
    {
        const string Key = "okey_yapilacaklar";
        const int Rows = 3;
        const float W = 262, Row = 38, Head = 24;
        static CareerState S => CareerMode.State;
        static List<Todo> list = new();
        static float askAt;

        /// <summary>Bugünün işleri; saniyede bir yenilenir.</summary>
        internal static List<Todo> Now
        {
            get
            {
                if (S == null) return list = new();
                if (Time.unscaledTime < askAt && Time.unscaledTime > askAt - 2) return list;
                askAt = Time.unscaledTime + 1;
                return list = S.Todos();
            }
        }
        internal static void Fresh() => askAt = 0;

        internal static bool On
        {
            get => PlayerPrefs.GetInt(Key, 1) == 1;
            set => PlayerPrefs.SetInt(Key, value ? 1 : 0);
        }

        /// <summary>Haritadaki işareti: harf ve kenarda beklesin mi.</summary>
        internal static (string letter, bool edge) MarkOf(Todo t) => t.Kind switch
        {
            TodoKind.Order => ("!", true), TodoKind.Bikers => ("★", true), TodoKind.Seller => ("$", false), TodoKind.Invite => ("♠", false), _ => ("◆", false)
        };

        Interface ui;
        RectTransform panel;
        readonly RectTransform[] rows = new RectTransform[Rows];
        readonly Image[] bars = new Image[Rows];
        readonly Text[] titles = new Text[Rows], notes = new Text[Rows];
        Text more;
        float next;
        internal bool Shown => panel.gameObject.activeSelf;

        internal static TodoHud Create(Interface ui, Transform root)
        {
            var holder = Interface.CityRect(root, 0, 0, 0, 0);
            holder.gameObject.name = "Yapılacaklar";
            holder.anchorMin = holder.anchorMax = new Vector2(0, 1);
            var hud = holder.gameObject.AddComponent<TodoHud>();
            hud.ui = ui;
            hud.Make(holder);
            holder.SetAsFirstSibling();
            return hud;
        }

        void Make(RectTransform holder)
        {
            panel = Interface.CitySurface(holder, 0, 0, W, 100, "0A0E0CC8", 12, "FFFFFF22");
            panel.pivot = new Vector2(.5f, 1);
            Text Say(Transform p, float x, float y, int size, float w, string color, float h, bool heavy)
            {
                var t = ui.CityLabel(p, "", x, y, size, w, color, h, heavy ? FontStyle.Bold : FontStyle.Normal);
                t.alignment = TextAnchor.MiddleLeft;
                t.resizeTextForBestFit = true;
                (t.resizeTextMinSize, t.resizeTextMaxSize) = (9, size);
                return t;
            }
            var head = Interface.CityRect(panel, 0, 0, W, Head);
            head.anchorMin = head.anchorMax = new Vector2(.5f, 1);
            head.pivot = new Vector2(.5f, 1);
            Say(head, -36, 0, 12, 160, "F2C84A", 20, true).text = Lang.T("Yapılacaklar");
            more = Say(head, 76, 0, 11, 84, "B5AEA2", 20, false);
            more.alignment = TextAnchor.MiddleRight;
            for (int i = 0; i < Rows; i++)
            {
                var r = rows[i] = Interface.CityRect(panel, 0, 0, W, Row);
                r.anchorMin = r.anchorMax = new Vector2(.5f, 1);
                r.pivot = new Vector2(.5f, 1);
                r.anchoredPosition = new Vector2(0, -Head - i * Row);
                bars[i] = Interface.CityRect(r, -W / 2 + 12, 0, 4, Row - 10).gameObject.AddComponent<Image>();
                bars[i].raycastTarget = false;
                titles[i] = Say(r, 8, 8, 13, W - 36, "FFFFFF", 18, true);
                notes[i] = Say(r, 8, -8, 11, W - 36, "C9C2B4", 16, false);
            }
        }

        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + .3f;
            var all = On && !ui.CityHidden && !HouseHud.Paused && !CitySparringOn ? Now : null;
            bool show = all != null && all.Count > 0;
            if (panel.gameObject.activeSelf != show) panel.gameObject.SetActive(show);
            if (!show) return;
            int n = Mathf.Min(Rows, all.Count);
            panel.sizeDelta = new Vector2(W, Head + n * Row + 5);
            panel.anchoredPosition = new Vector2(14 + W / 2, TownLife.On ? -211 : -178);
            more.text = all.Count > n ? $"+{all.Count - n}  ·  L" : "L";
            for (int i = 0; i < Rows; i++)
            {
                if (rows[i].gameObject.activeSelf != i < n) rows[i].gameObject.SetActive(i < n);
                if (i >= n) continue;
                var t = all[i];
                titles[i].text = Lang.T(t.Title);
                notes[i].text = Lang.T(t.Note);
                notes[i].color = Interface.CityColor(t.Urgent ? "FF9E94" : "C9C2B4");
                bars[i].color = Interface.CityColor(t.Color.ToString("X6"));
            }
        }

        static bool CitySparringOn => CitySparring.Current && CitySparring.Current.Now != null;
    }
}
