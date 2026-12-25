using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Salondaki kupa vitrini: her raf bir başarım dalıdır, kazanılan her başarım yerine kupasını koyar.
    internal sealed class TrophyCase : MonoBehaviour
    {
        const float Wide = .96f, Deep = .34f, High = 1.92f, Foot = .40f, Step = .232f, Slot = .083f;
        const int Lit = 1;   // vitrinin kendi katmanı: içindeki ışıklar yalnız onu aydınlatır, odanın ışık payını yemez
        static readonly int[] metals = { 0xb06a34, 0xb9c2cc, 0xe0ae3c };
        static Mesh cup, coin, stem, stand;
        Transform prizes;
        int shown = -1;
        static CareerState S => CareerMode.HomeState;

        internal static TrophyCase Build(Transform p, CareerRunner runner)
        {
            Vector3 P(float x, float y, float z) => new(x, y, z);
            var g = Group(p, "Kupa vitrini", Vector3.zero);
            var wood = Finish(0x3f2415, .55f);
            var trim = Finish(0x5c3620, .6f);
            var felt = Finish(0x2a6b50, .08f);
            // Altta iki kapaklı dolap, üstte ışıklı camlı kısım.
            Soft(g, P(0, .035f, 0), P(Wide - .04f, .07f, Deep - .03f), .006f, Finish(0x24140b, .4f));
            Soft(g, P(0, Foot / 2 + .03f, 0), P(Wide, Foot - .06f, Deep), .012f, wood);
            foreach (int x in new[] { -1, 1 })
            {
                Soft(g, P(x * Wide / 4, Foot / 2 + .03f, Deep / 2 + .006f), P(Wide / 2 - .05f, Foot - .13f, .018f), .010f, trim);
                Soft(g, P(x * Wide / 4, Foot / 2 + .03f, Deep / 2 + .015f), P(Wide / 2 - .13f, Foot - .21f, .010f), .008f, wood);
                Ball(g, P(x * .055f, Foot / 2 + .06f, Deep / 2 + .028f), Vector3.one * .024f, 0xd2a142).GetComponent<Renderer>().sharedMaterial = Gold;
                Soft(g, P(x * (Wide / 2 - .022f), (Foot + High) / 2, 0), P(.044f, High - Foot, Deep), .008f, wood);
                // Köşelerde ince yaldız.
                Soft(g, P(x * (Wide / 2 - .046f), (Foot + High) / 2 - .02f, Deep / 2 - .006f), P(.006f, High - Foot - .12f, .006f), .002f, Gold);
            }
            Soft(g, P(0, Foot + .012f, .004f), P(Wide + .03f, .030f, Deep + .03f), .008f, trim);
            Soft(g, P(0, High - .012f, .004f), P(Wide + .05f, .050f, Deep + .05f), .012f, trim);
            Soft(g, P(0, High + .030f, .002f), P(Wide - .02f, .040f, Deep - .02f), .010f, wood);
            Soft(g, P(0, (Foot + High) / 2, -Deep / 2 + .010f), P(Wide - .06f, High - Foot, .012f), .002f, felt, "Çuha");
            // Üst kenarın altında sıcak ışık şeridi.
            Box(g, P(0, High - .044f, Deep / 2 - .045f), P(Wide - .12f, .010f, .022f), 0xffe2a8, true);
            var glass = Bootstrap.Current.glass;
            for (int r = 0; r < CareerBadges.Groups.Length; r++)
            {
                float y = Shelf(r);
                if (r < CareerBadges.Groups.Length - 1) Soft(g, P(0, y - .008f, -.006f), P(Wide - .09f, .014f, Deep - .035f), .003f, trim, "Raf");
                // Rafın alnında dalın adı.
                Soft(g, P(0, y - .012f, Deep / 2 - .018f), P(.27f, .034f, .006f), .002f, Brass);
                StreetKit.Sign(g, CareerBadges.Groups[r].ToUpper(ScreenKit.Turkish), P(0, y - .012f, Deep / 2 - .0142f), .0185f, new Color(.10f, .05f, .02f), 180);
            }
            foreach (int x in new[] { -1, 1 })
            {
                var pane = Box(g, P(x * (Wide / 4 - .013f), (Foot + High) / 2 - .008f, Deep / 2 - .003f), P(Wide / 2 - .035f, High - Foot - .09f, .004f), 0xffffff);
                pane.name = "Cam";
                pane.GetComponent<Renderer>().sharedMaterial = glass;
                Box(g, P(x * .013f, 1.05f, Deep / 2 + .006f), P(.008f, .10f, .012f), 0xd2a142).GetComponent<Renderer>().sharedMaterial = Gold;
            }
            Weld(g, 0);
            // Her iki rafın önünde küçük, gölgesiz bir ışık.
            for (int i = 0; i < 3; i++) Lamp(g, P(0, High - .16f - i * Step * 2, Deep / 2 - .06f), .20f, new Color(1, .86f, .64f), 1.1f).Only(1 << Lit);
            Shine(g);
            StreetKit.Blocker(g, P(0, High / 2, 0), P(Wide, High, Deep));
            var hit = Root(g, "Vitrine bak", P(0, 1.1f, .06f)).gameObject.AddComponent<BoxCollider>();
            hit.size = P(Wide, 1.6f, Deep + .1f);
            hit.isTrigger = true;
            var act = hit.gameObject.AddComponent<HouseInteractable>();
            act.DynamicPrompt = () => $"Kupa vitrini, {S.BadgeCount} / {CareerBadges.All.Length}";
            act.Use = () => { if (!runner.Busy) runner.Ui.CareerBadgePage(); };
            var c = g.gameObject.AddComponent<TrophyCase>();
            c.Refresh();
            return c;
        }

        static void Shine(Transform t)
        {
            foreach (var r in t.GetComponentsInChildren<Renderer>(true)) r.gameObject.Layer(Lit);
        }

        static float Shelf(int row) => Foot + .030f + (CareerBadges.Groups.Length - 1 - row) * Step;

        /// <summary>Raflardaki kupaları kazanılanlara eşitler.</summary>
        internal void Refresh()
        {
            int now = S.BadgeCount + S.City.titles * 1000;
            if (shown == now) return;
            shown = now;
            if (prizes) Destroy(prizes.gameObject);
            prizes = Group(transform, "Kupalar", Vector3.zero);
            if (!stand) stand = Turned(new(0, 14), new(21, 14), new(23, 11), new(24, 0), new(0, 0));
            if (!stem) stem = Turned(new(0, 34), new(4, 34), new(4, 22), new(9, 17), new(13, 14), new(0, 14));
            if (!coin) coin = Turned(new(0, 5), new(22, 5), new(25, 3), new(25, -3), new(22, -5), new(0, -5));
            if (!cup) cup = Turned(new(0, 66), new(17, 66), new(24, 88), new(26, 90), new(26, 87), new(23, 72), new(18, 52), new(9, 42), new(5, 36), new(5, 24), new(12, 17), new(15, 14), new(0, 14));
            var dark = Finish(0x1c100a, .5f);
            for (int i = 0; i < CareerBadges.All.Length; i++)
            {
                var b = CareerBadges.All[i];
                int k = i % CareerBadges.PerGroup;
                // Sıra karşıdan bakana göre soldan sağadır; ikili sıra derinlik verir.
                var at = new Vector3((4.5f - k) * Slot, Shelf(b.Group), k % 2 == 0 ? .055f : -.035f);
                var t = Root(prizes, b.Name, at);
                Put(t, "Kaide", stand, dark);
                if (!S.HasBadge(i)) continue;
                var metal = Finish(metals[b.Tier], .82f, .5f);
                if (b.Tier == 2)
                {
                    Put(t, "Kupa", cup, metal);
                    foreach (int x in new[] { -1, 1 })
                        Put(t, "Kulp", Handle(x), metal);
                    continue;
                }
                Put(t, "Ayak", stem, metal);
                var disc = Put(t, "Madalya", coin, metal, new Vector3(0, .058f, 0));
                disc.localRotation = Quaternion.Euler(90, 0, 0);
                if (b.Tier == 1) disc.localScale = new Vector3(1.12f, 1, 1.12f);
                var inner = Put(t, "Göbek", coin, Finish(b.Tier == 1 ? 0x8f9aa6 : 0x7e4520, .7f, .4f), new Vector3(0, .058f, 0));
                inner.localRotation = Quaternion.Euler(90, 0, 0);
                inner.localScale = new Vector3(.62f, 1.25f, .62f);
            }
            // Şehir şampiyonasının kupaları vitrinin üstünde durur; en çok üçü yan yana sığar.
            int cups = Mathf.Min(3, S.City.titles);
            for (int i = 0; i < cups; i++) TitleStage.CityCup(prizes, new Vector3((i - (cups - 1) / 2f) * .30f, High + .050f, 0), .56f);
            Weld(prizes, 0);
            Shine(prizes);
        }

        static readonly Mesh[] handles = new Mesh[2];
        static Mesh Handle(int side)
        {
            ref var m = ref handles[side > 0 ? 1 : 0];
            if (!m) m = Tube(Smooth(4, new Vector3(side * .024f, .082f, 0), new Vector3(side * .036f, .080f, 0), new Vector3(side * .038f, .066f, 0), new Vector3(side * .028f, .054f, 0), new Vector3(side * .017f, .053f, 0)), .0026f, 7);
            return m;
        }
    }
}
