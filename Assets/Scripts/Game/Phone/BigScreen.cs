using System;
using Okey.Core.Mobile;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Okey.Game
{
    /// <summary>Mobil oyunların büyük ekranı: evdeki bilgisayar ve ana menü aynı monitörü açar.</summary>
    internal sealed class BigScreen : MonoBehaviour
    {
        internal const float Width = 1720, Height = 930;
        internal MobileCasino App { get; private set; }
        internal bool OwnKeys; // Esc'yi kendisi dinler; evde bunu kariyerin sayfa düzeni yapar

        /// <summary>1920×1080 birimlik, oranı ne olursa olsun tamamı görünen ekran üstü tuval.</summary>
        internal static RectTransform Canvas(string name, int order)
        {
            var o = new GameObject(name, typeof(RectTransform));
            var c = o.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            c.pixelPerfect = false;
            c.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2; // EkranSimge
            var s = o.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            o.AddComponent<GraphicRaycaster>();
            return (RectTransform)o.transform;
        }

        internal static BigScreen Open(MobileWallet wallet, MobileCasino.Bank bank, Action leave, Action changed, float w = Width, float h = Height)
        {
            var root = Canvas("Büyük ekran", 250);
            var dark = root.gameObject.AddComponent<Image>();
            dark.color = new Color(.02f, .015f, .03f, .94f);
            // Monitör kasası
            ScreenKit.Plate(root, 0, 0, w + 72, h + 72, ScreenKit.Hex("17171C"), 24);
            var rim = ScreenKit.Plate(root, 0, 0, w + 60, h + 60, ScreenKit.Hex("050507"), 20);
            ScreenKit.Rim(rim.transform, new Color(1, 1, 1, .12f), 20, 2);
            ScreenKit.Plate(root, 0, -h / 2 - 18, 8, 8, ScreenKit.Hex("4AE08A"), 4);
            var glass = ScreenKit.Node(root, 0, 0, w, h, "Ekran");
            glass.gameObject.AddComponent<RectMask2D>();
            var b = root.gameObject.AddComponent<BigScreen>();
            b.App = MobileCasino.Open(glass, w, h, wallet, bank, leave, changed);
            return b;
        }

        void Update()
        {
            if (OwnKeys && Keyboard.current?.escapeKey.wasPressedThisFrame == true) App.Back();
        }

        internal void Close()
        {
            App.Shut();
            Destroy(gameObject);
        }
    }
}
