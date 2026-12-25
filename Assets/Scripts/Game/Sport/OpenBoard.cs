using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    /// <summary>Salonun kapı yanındaki kara tahtası: hafta içi sıradaki turnuvayı, hafta sonu günün turnuvasını yazar. E ile tablo açılır.</summary>
    internal sealed class OpenBoard : MonoBehaviour
    {
        TextMesh head, body, foot;
        Transform lamps;
        int shown = -1;
        static CareerState S => CareerMode.State;

        internal static void Create(Transform hall, CareerRunner runner)
        {
            // Pencerelerle kapı arasındaki dolu duvar.
            var g = Group(hall, "Turnuva tahtası", new Vector3(1.40f, 1.62f, SportHall.HalfZ - .035f), 180);
            var wood = SportKit.Wood(0x6a3a1e);
            Block(g, Vector3.zero, new(1.62f, 1.10f, .02f), Finish(0x1c2a24, .12f), 0x1c2a24);
            foreach (int k in new[] { -1, 1 })
            {
                Soft(g, new(0, k * .575f, .008f), new(1.74f, .06f, .05f), .012f, wood);
                Soft(g, new(k * .84f, 0, .008f), new(.06f, 1.21f, .05f), .012f, wood);
            }
            Soft(g, new(0, -.615f, .045f), new(1.5f, .02f, .08f), .006f, wood);
            foreach (var (x, c) in new[] { (-.42f, 0xf4f0e4), (-.30f, 0xf2c94a), (.36f, 0xe88a7a) }) Soft(g, new(x, -.597f, .05f), new(.075f, .016f, .016f), .006f, Finish(c, .1f));
            var b = g.gameObject.AddComponent<OpenBoard>();
            var chalk = new Color(.94f, .92f, .84f);
            b.head = Sign(g, "", new(0, .36f, .018f), .115f, new Color(1, .82f, .38f), 180);
            b.body = Sign(g, "", new(0, -.02f, .018f), .098f, chalk, 180);
            b.foot = Sign(g, "", new(0, -.42f, .018f), .082f, new Color(.62f, .86f, .72f), 180);
            // Turnuva günü çerçevenin çevresinde renkli ampuller yanar.
            b.lamps = Root(g, "Ampuller");
            int[] tone = { 0xff5a4a, 0xffc84a, 0x5ad88a, 0x5ab8ff };
            for (int i = 0; i < 13; i++) Ball(b.lamps, new(-.84f + i * .14f, .66f, .03f), Vector3.one * .042f, tone[i % 4], true);
            for (int i = 0; i < 8; i++) foreach (int k in new[] { -1, 1 }) Ball(b.lamps, new(k * .92f, .54f - i * .15f, .03f), Vector3.one * .042f, tone[(i + (k > 0 ? 2 : 0)) % 4], true);
            var hit = g.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.size = new(1.75f, 1.3f, .16f);
            var it = g.gameObject.AddComponent<HouseInteractable>();
            it.DynamicPrompt = () => S.OpenToday ? S.Cup.over ? "Turnuva tablosuna bak" : S.Cup.joined ? $"Turnuva: sıradaki maçın {S.OpenRival}" : $"{S.OpenTitle}: tabloya bak, kayıt ol" : "Hafta sonu turnuvaları";
            it.Use = () => { if (!runner.Busy) runner.Ui.OpenPage(); };
        }

        void Update()
        {
            if (S == null) return;
            int key = S.Data.day * 16 + (S.OpenToday ? 8 : 0) + (S.Cup.joined ? 4 : 0) + (S.Cup.over ? 3 : S.Cup.round);
            if (key == shown) return;
            shown = key;
            bool today = S.OpenToday;
            lamps.gameObject.SetActive(today && !S.Cup.over);
            head.text = Lang.T(today ? S.OpenTitle.ToUpper(ScreenKit.Turkish) : "TURNUVALAR");
            body.text = Lang.T(!today ? "Cumartesi: bilardo\nPazar: dart" : S.Cup.over ? "Kupa sahibini buldu" : S.Cup.joined ? CareerState.OpenRounds[S.Cup.round] : "Sekiz kişi, üç tur") + (today && S.Cup.over ? "\n" + S.OpenChampion : "");
            foot.text = Lang.T("Birinciye " + Interface.Cash(CareerState.OpenMoney[0]));
        }
    }
}
