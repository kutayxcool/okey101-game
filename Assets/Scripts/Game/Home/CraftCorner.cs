using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    /// <summary>
    /// Mutfaktaki ocak başı: bakır tencere, eldeki katkıların kavanozları ve hazır paketler. E ile üretim sayfası açılır.
    /// Kavanozlar ve paketler gerçek stoğu gösterir. Kurallar CareerState.Craft.cs'tedir.
    /// </summary>
    internal sealed class CraftCorner : MonoBehaviour
    {
        static CareerState S => CareerMode.State;
        Transform goods;
        Light glow;
        float checkAt;
        long shown = -1;

        static Vector3 P(float x, float y, float z) => new(x, y, z);
        static readonly int[] wraps = { 0x2f7a46, 0x6b4226, 0xd05a88, 0xd8842a, 0x8a6a2e };

        /// <summary>at: tezgâhın üstü; ön yüz +z'ye bakar.</summary>
        internal static CraftCorner Build(Transform parent, Vector3 at, float yaw, CareerRunner runner, System.Func<string> blocked = null)
        {
            var g = Root(parent, "Ocak başı", at);
            g.localRotation = Quaternion.Euler(0, yaw, 0);
            var me = g.gameObject.AddComponent<CraftCorner>();
            Soft(g, P(0, .012f, 0), P(.66f, .024f, .44f), .008f, Finish(0x8a5a34, .35f));
            // İki gözlü küçük ocak.
            Soft(g, P(-.17f, .045f, .02f), P(.27f, .045f, .30f), .010f, Finish(0x24272a, .6f, .3f));
            for (int i = 0; i < 3; i++) Disc(g, P(-.25f + i * .08f, .045f, .175f), .034f, .02f, 0xc9ced2).localEulerAngles = P(90, 0, 0);
            foreach (int k in new[] { 0, 60, 120 }) Box(g, P(-.17f, .073f, 0), P(.20f, .008f, .012f), 0x101214).localEulerAngles = P(0, k, 0);
            // Bakır tencere: içi kalaylı, iki kulplu; içinde kaynayan pekmez rengi, tahta kaşık.
            var pot = Turned(new Vector2(0, 14), new Vector2(92, 18), new Vector2(98, 92), new Vector2(110, 98), new Vector2(107, 92), new Vector2(103, 12), new Vector2(88, 0), new Vector2(0, 0));
            Put(g, "Bakır tencere", pot, Finish(0xc07040, .74f, .55f), P(-.17f, .078f, 0));
            Disc(g, P(-.17f, .142f, 0), .19f, .008f, 0x6b2a14);
            foreach (int s in new[] { -1, 1 })
                Put(g, "Kulp", Tube(new[] { P(s * .105f, 0, -.03f), P(s * .145f, .012f, -.022f), P(s * .145f, .012f, .022f), P(s * .105f, 0, .03f) }, .006f, 8), Finish(0xb98d45, .6f, .35f), P(-.17f, .148f, 0));
            Put(g, "Kaşık", Tube(new[] { P(-.16f, .15f, .02f), P(-.05f, .30f, -.05f) }, .008f, 8), Finish(0x9a6a3c, .3f));
            // Boynu eğik küçük lamba: tencereyi ve kavanozları aydınlatır.
            var steel = Finish(0x2f5a50, .55f, .2f);
            Disc(g, P(-.29f, .031f, -.185f), .07f, .014f, 0x2f5a50);
            Put(g, "Lamba boynu", Tube(new[] { P(-.29f, .03f, -.185f), P(-.29f, .26f, -.19f), P(-.26f, .37f, -.17f), P(-.20f, .40f, -.11f), P(-.17f, .385f, -.075f) }, .006f, 8), steel);
            Put(g, "Lamba başlığı", Turned(new Vector2(62, -10), new Vector2(58, 0), new Vector2(26, 42), new Vector2(12, 52), new Vector2(0, 54), new Vector2(0, 48), new Vector2(22, 38), new Vector2(54, -2)), steel, P(-.17f, .335f, -.06f));
            Ball(g, P(-.17f, .338f, -.06f), P(.05f, .05f, .05f), 0xffe6b0, true);
            me.glow = HouseRoom.Lamp(g, P(-.10f, .32f, .10f), .50f, new Color(1, .82f, .56f), 1.5f);
            me.glow.shadows = LightShadows.None;
            me.goods = Root(g, "Malzeme");

            var hit = Root(g, "Üretim", P(0, .18f, .03f));
            var box = hit.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = P(.72f, .42f, .52f);
            var act = hit.gameObject.AddComponent<HouseInteractable>();
            act.DynamicPrompt = () => S.StockCount > 0 ? $"Ocağın başına geç  ·  zulada {S.StockCount} paket" : "Ocağın başına geç";
            if (blocked != null) act.Blocked = blocked;
            act.Use = () => { (HandWork.Surface, HandWork.Clear) = (g, true); runner.Ui.CraftPage(CraftPlace.Kitchen); };
            StreetBuilder.SetLayer(g, parent.gameObject.layer);
            return me;
        }

        void Update()
        {
            if (S == null || Time.time < checkAt) return;
            checkAt = Time.time + .6f;
            long key = 17;
            for (int i = 0; i < CareerState.Extras.Length; i++) key = key * 3 + Mathf.Min(2, S.Shelf(i));
            foreach (var p in S.Stock) key = key * 31 + p.recipe * 7 + (p.count + 5) / 6;
            if (key == shown) return;
            shown = key;
            for (int i = goods.childCount - 1; i >= 0; i--) Destroy(goods.GetChild(i).gameObject);
            // Kavanozlar: en çok sekiz, iki sıra; doluluğu eldeki miktarı gösterir.
            int n = 0;
            for (int i = 0; i < CareerState.Extras.Length && n < 8; i++)
            {
                int have = S.Shelf(i);
                if (have == 0) continue;
                Jar(P(.035f + n % 4 * .083f, .024f, -.165f + n / 4 * .082f), CareerState.Extras[i].Color, Mathf.Min(1, .35f + have * .16f));
                n++;
            }
            if (n == 0) for (int i = 0; i < 3; i++) Jar(P(.06f + i * .10f, .024f, -.14f), 0xf0ece0, .1f);
            // Hazır mal: ailesinin renginde kâğıda sarılı, iplikle bağlı paketler.
            int k = 0;
            foreach (var p in S.Stock)
                for (int j = 0; j < (p.count + 5) / 6 && k < 9; j++, k++)
                {
                    int tone = wraps[S.RecipeBook[p.recipe].brew];
                    var at = P(.05f + k % 3 * .10f, .052f + k / 3 % 3 * .056f, .10f);
                    Soft(goods, at, P(.092f, .052f, .11f), .006f, Finish(tone, .3f));
                    Box(goods, at, P(.094f, .054f, .010f), 0xf0e0b0);
                    Box(goods, at, P(.010f, .054f, .112f), 0xf0e0b0);
                    if (p.grade >= 2) Ball(goods, at + P(0, .029f, 0), P(.026f, .010f, .026f), p.grade == 3 ? 0xe8b23a : 0xc0c8d0);
                }
            StreetBuilder.SetLayer(goods, gameObject.layer);
        }

        void Jar(Vector3 at, int rgb, float full)
        {
            const float High = .105f, Wide = .072f;
            Disc(goods, at + P(0, High * .5f * full + .003f, 0), Wide * .88f, High * full, rgb);
            var glass = Disc(goods, at + P(0, High / 2, 0), Wide, High, 0xdfeef0);
            if (Bootstrap.Current.glass) glass.GetComponent<Renderer>().sharedMaterial = Bootstrap.Current.glass;
            Disc(goods, at + P(0, High + .008f, 0), Wide * 1.04f, .018f, 0x8a5a32);
        }
    }
}
