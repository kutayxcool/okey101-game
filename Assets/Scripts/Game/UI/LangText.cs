using UnityEngine;
using UnityEngine.UI;
using Okey.Core;

namespace Okey.Game
{
    /// <summary>Kod Türkçesini yazar, ekranda seçili dil görünür. Oyuncunun kendi yazdığı (Plain) çevrilmez.</summary>
    internal sealed class LangText : Text
    {
        string source = "";
        bool plain;

        internal string Source => source;

        public override string text
        {
            get => base.text;
            set { source = value ?? ""; base.text = plain ? value : Lang.T(value); }
        }

        /// <summary>Yazı harf harf açılırken: tamamı bellidir, görünen kısmı ayrıca verilir.</summary>
        internal void Show(string whole, string visible) { source = whole; base.text = visible; }

        internal void Plain() { plain = true; base.text = source; }

        /// <summary>Dil değişince açık olan bütün yazılar yeniden çevrilir.</summary>
        internal static void RefreshAll()
        {
            foreach (var t in Resources.FindObjectsOfTypeAll<LangText>()) if (t.gameObject.scene.IsValid()) t.text = t.source;
        }
    }

    internal static class LangKit
    {
        internal static Text AddText(this GameObject on) => on.AddComponent<LangText>();

        /// <summary>Çevrilmeden gösterilir: ad, sohbet, yazı kutusu.</summary>
        internal static Text Plain(this Text t) { if (t is LangText l) l.Plain(); return t; }

        /// <summary>Kodun yazdığı Türkçe metin; karşılaştırmalar buna bakar.</summary>
        internal static string Said(this Text t) => t is LangText l ? l.Source : t ? t.text : "";

        /// <summary>Seçili dili yükler ya da kapatır.</summary>
        internal static void Use(bool english)
        {
            if (english == Lang.On) return;
            if (english)
            {
                var table = Resources.Load<TextAsset>("Dil/en");
                if (!table) return;
                Lang.Load(table.text);
                Resources.UnloadAsset(table);
            }
            else Lang.Off();
            LangText.RefreshAll();
        }
    }
}
