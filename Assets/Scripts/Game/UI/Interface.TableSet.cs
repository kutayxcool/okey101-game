using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Masa Takımım: ıstaka, taş, örtü ve kart sırtı seçimi; sağda canlı masa köşesi.
    public sealed partial class Interface
    {
        SetShowcase setShowcase;

        internal void TableSetPage() => TableSetPage(prefs.avatar, prefs.look);

        // Karakter sayfasındaki kaydedilmemiş seçimler de buradan geçer, yolda kaybolmaz.
        void TableSetPage(int avatar, int look)
        {
            if (cameraDrift) { cameraDrift.Active = false; cameraDrift.Focused = false; }
            CloseShowcase();
            Panel("Masa Takımım", "K E N D İ   T A K I M I N");
            PanelAt(-352);
            var before = new int[4];
            for (int i = 0; i < 4; i++) before[i] = TableSet.Get((TableSet.Part)i);
            Action(card, "← Geri", 282, () =>
            {
                for (int i = 0; i < 4; i++) TableSet.Set((TableSet.Part)i, before[i]);
                CharacterPage(avatar, look);
            }, x: -176, w: 96, bg: Walnut, h: 32, accentHex: null, fontSize: 13);
            setShowcase = SetShowcase.Open();
            Camera.transform.SetPositionAndRotation(SetShowcase.CameraPosition, SetShowcase.CameraRotation);
            Camera.fieldOfView = 50f;
            const float Size = 44, Gap = 7;
            var rims = new Image[4][];
            var values = new Text[4];
            void Refresh()
            {
                for (int i = 0; i < 4; i++)
                {
                    int now = TableSet.Get((TableSet.Part)i);
                    values[i].text = TableSet.Options[i][now];
                    for (int k = 0; k < rims[i].Length; k++) rims[i][k].color = k == now ? ScreenKit.Hex("FFD27A") : new Color(1, 1, 1, .16f);
                }
                setShowcase.Refresh();
            }
            for (int i = 0; i < 4; i++)
            {
                var part = (TableSet.Part)i;
                float y = 146 - i * 89;
                Label(card, TableSet.PartNames[i], -118, y, 17, 190, MutedCream, 30, FontStyle.Bold).alignment = TextAnchor.MiddleLeft;
                values[i] = Label(card, "", 104, y, 16, 214, Cream, 30, FontStyle.Bold);
                values[i].alignment = TextAnchor.MiddleRight;
                int n = TableSet.Options[i].Length;
                rims[i] = new Image[n];
                for (int k = 0; k < n; k++)
                {
                    int pick = k;
                    float x = -213 + Size / 2 + k * (Size + Gap + 2);
                    rims[i][k] = ScreenKit.Plate(card, x, y - 41, Size + 8, Size + 8, Color.white, 12);
                    var art = ScreenKit.Node(rims[i][k].transform, 0, 0, Size, Size, "Örnek").gameObject.AddComponent<RawImage>();
                    art.texture = TableSet.Swatch(part, k);
                    art.raycastTarget = false;
                    var b = rims[i][k].gameObject.AddComponent<Button>();
                    rims[i][k].raycastTarget = true;
                    b.transition = Selectable.Transition.None;
                    b.navigation = new Navigation { mode = Navigation.Mode.None };
                    b.onClick.AddListener(() => { TableSet.Set(part, pick); ScreenSound.Play("klik", .5f); Refresh(); });
                }
            }
            Refresh();
            Action(card, "Kaydet ve Dön", -232, () =>
            {
                prefs.avatar = avatar;
                prefs.look = Cosmetics.WithRack(look, TableSet.Get(TableSet.Part.Rack));
                TableSet.Save();
                Toast("Masa takımın hazır. Bir sonraki masada seni bekliyor.");
                Menu();
            }, x: 0, w: 260, bg: Pine, h: 46, accentHex: Gold, fontSize: 18);
            Label(card, "Istakanı masadaki herkes görür, gerisi yalnız senin ekranında değişir.", 0, -286, 12, 440, "93775C", 20);
        }

        void CloseSetShowcase()
        {
            if (setShowcase) setShowcase.Close();
            setShowcase = null;
        }
    }
}
