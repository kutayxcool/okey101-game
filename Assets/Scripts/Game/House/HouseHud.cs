using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    internal static class HouseHud
    {
        static RectTransform root, panel, dot;
        static Text prompt, hint, marker;
        static bool paused;
        static System.Action cancelModal;
        static bool modal;
        // Duraklatma ya da açık bir kariyer sayfası (masa, defter, sabah kartı): yürüme ve etkileşim durur.
        public static bool Paused => paused || modal;
        // Telefona bakarken dünya akmaya devam eder: televizyon susmaz, kedi donmaz.
        static bool live;
        public static bool Frozen => paused || modal && !live;

        static RectTransform Rect(Transform parent, string name, float w, float h, float y)
        {
            var rect = (RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            rect.SetParent(parent,false);
            rect.sizeDelta = new Vector2(w,h);
            rect.anchoredPosition = new Vector2(0,y);
            return rect;
        }

        internal static void Build(Interface ui)
        {
            root = Rect(ui.OverlayCanvas,"Ev",0,0,0);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            Text Label(Transform parent, string value, float y, int size, float width)
            {
                var label = Rect(parent,"Yazı",width,46,y).gameObject.AddText();
                label.font = ui.UiFont;
                label.fontSize = size;
                label.alignment = TextAnchor.MiddleCenter;
                label.text = value;
                label.raycastTarget = false;
                return label;
            }
            void Action(string name, float y, UnityEngine.Events.UnityAction click)
            {
                var item = Rect(panel,name,266,48,y).gameObject;
                var image = item.AddComponent<Image>();
                image.color = new Color(.42f,.29f,.17f);
                var button = item.AddComponent<Button>();
                button.targetGraphic = image;
                button.onClick.AddListener(click);
                Label(item.transform,name,0,21,260);
            }
            aim = true;
            marker = Label(root,"•",0,19,30);
            dot = marker.rectTransform;
            ring = Rect(root,"Halka",54,54,0).gameObject.AddComponent<Image>();
            ring.sprite = Ring();
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.color = new Color(1,.82f,.42f);
            ring.raycastTarget = false;
            Progress(0);
            Focus(false);
            prompt = Label(root,"",62,21,920);
            prompt.rectTransform.anchorMin = prompt.rectTransform.anchorMax = new Vector2(.5f,0);
            prompt.gameObject.AddComponent<Shadow>();
            hint = Label(root,"",33,16,940);
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(.5f,0);
            hint.gameObject.AddComponent<Shadow>();
            panel = Rect(root,"Duraklat",340,238,0);
            panel.gameObject.AddComponent<Image>().color = new Color(.068f,.051f,.04f,.94f);
            Label(panel,"Duraklatıldı",72,29,320);
            Action("Devam Et",5,Toggle);
            Action("Ana Menüye Dön",-58,ui.LeaveHouse);
            Pause(false);
        }

        public static void SetPrompt(string value) { if (prompt) prompt.text = value; }
        /// <summary>Elde tepsi varken yazı tepsinin üstüne çıkar.</summary>
        internal static void LiftPrompt(bool up) { if (prompt) prompt.rectTransform.anchoredPosition = new Vector2(0,(lifted = up) ? 232 : cells ? 88 : 62); }
        static bool lifted, cells;
        /// <summary>Alt sırada mal gözleri varken yazı onların üstünde durur.</summary>
        internal static void OverCells(bool on) { if (on == cells) return; cells = on; LiftPrompt(lifted); }
        public static void SetHint(string value)
        {
            if (!hint) return;
            hint.text = value;
            hint.enabled = !Paused && !string.IsNullOrEmpty(value);
        }

        static Image ring;
        static Sprite ringSprite;
        static Sprite Ring()
        {
            if (ringSprite) return ringSprite;
            const int N = 96;
            var tex = new Texture2D(N,N,TextureFormat.RGBA32,false);
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float r = new Vector2(x-N/2f+.5f,y-N/2f+.5f).magnitude;
                tex.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(5.5f-Mathf.Abs(r-40))));
            }
            tex.Apply(false,true);
            return ringSprite = Sprite.Create(tex,new Rect(0,0,N,N),new Vector2(.5f,.5f));
        }

        /// <summary>Basılı tutulan işin ilerlemesi (0–1).</summary>
        internal static void Progress(float part)
        {
            if (!ring) return;
            ring.enabled = part > 0;
            ring.fillAmount = part;
        }

        // Motorda bakış noktası gösterilmez.
        static bool aim = true;
        internal static void Aim(bool on) { aim = on; Focus(false); Refresh(); }

        internal static void Focus(bool active)
        {
            marker.fontSize = active ? 28 : 19;
            marker.color = active ? Color.white : new Color(1,1,1,.62f);
        }
        /// <summary>Esc'yi duraklatmadan önce dinleyen (düzenleme ekranı).</summary>
        internal static System.Action Escape;
        internal static void Toggle()
        {
            if (modal) cancelModal?.Invoke();
            else if (Escape != null) Escape();
            else Pause(!paused);
        }
        static void Pause(bool value)
        {
            paused = value;
            panel.gameObject.SetActive(paused);
            Refresh();
        }

        // Kariyer sayfası açıkken Esc sayfayı kapatır (cancel null ise sayfa yalnızca düğmesiyle kapanır).
        internal static void OpenModal(System.Action cancel, bool keepLiving = false)
        {
            modal = true;
            live = keepLiving;
            cancelModal = cancel;
            Refresh();
        }

        internal static void CloseModal()
        {
            modal = live = false;
            cancelModal = null;
            if (root) Refresh();
        }

        static void Refresh()
        {
            bool stop = Paused;
            dot.gameObject.SetActive(!stop && aim);
            prompt.gameObject.SetActive(!stop);
            hint.enabled = !stop && !string.IsNullOrEmpty(hint.text);
            Cursor.lockState = stop ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = stop;
        }

        internal static void Show() { root.gameObject.SetActive(true); Refresh(); }
        internal static void Hide() => root.gameObject.SetActive(false);
        internal static void Clear()
        {
            Hide();
            Object.Destroy(root.gameObject);
            paused = modal = live = false;
            cancelModal = Escape = null;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
