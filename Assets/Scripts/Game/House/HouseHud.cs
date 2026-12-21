using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    internal static class HouseHud
    {
        static RectTransform root, panel, dot;
        static Text prompt, hint, marker;
        public static bool Paused { get; private set; }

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
                var label = Rect(parent,"Yazı",width,46,y).gameObject.AddComponent<Text>();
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
            marker = Label(root,"•",0,19,30);
            dot = marker.rectTransform;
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
        public static void SetHint(string value)
        {
            if (!hint) return;
            hint.text = value;
            hint.enabled = !Paused && !string.IsNullOrEmpty(value);
        }

        internal static void Focus(bool active)
        {
            marker.fontSize = active ? 28 : 19;
            marker.color = active ? Color.white : new Color(1,1,1,.62f);
        }
        internal static void Toggle() => Pause(!Paused);
        static void Pause(bool paused)
        {
            Paused = paused;
            panel.gameObject.SetActive(paused);
            dot.gameObject.SetActive(!paused);
            prompt.gameObject.SetActive(!paused);
            hint.enabled = !paused && !string.IsNullOrEmpty(hint.text);
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;
        }

        internal static void Hide() => root.gameObject.SetActive(false);
        internal static void Clear()
        {
            Hide();
            Object.Destroy(root.gameObject);
            Paused = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
