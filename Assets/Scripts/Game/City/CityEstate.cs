using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    /// <summary>
    /// RichCity Emlak: taksi durağının karşısındaki ofis. Perihan Hanım üç evi ve devren satılık üç işyerini gösterir. Satılan işyerinin
    /// kasası müdürünün yanında durur. Yerel çerçeve: köken kaldırımın iç kenarı, +Z yola (doğuya) bakar.
    /// </summary>
    internal sealed partial class CityEstate : MonoBehaviour
    {
        internal static CityEstate Current { get; private set; }
        const float Half = (RichCity.EstateTo - RichCity.EstateFrom) / 2, Deep = 12, Edge = RichCity.East - 5.5f, Mid = (RichCity.EstateFrom + RichCity.EstateTo) / 2;

        static Vector3 P(float x, float y, float z) => new(x, y, z);
        static Vector2 Local(Vector3 at) => new(Mid - at.z, at.x - Edge);
        internal static Vector3 There(float x, float y, float z) => new(Edge + z, Apartman.StreetY + y, Mid - x);
        internal static bool Over(Vector3 at) { var p = Local(at); return Mathf.Abs(p.x) < Half && p.y < .5f && p.y > -Deep; }
        internal static bool Indoors(Vector3 at) { var p = Local(at); return Mathf.Abs(p.x) < 6.6f && p.y < -1.7f && p.y > -11.4f; }

        CareerRunner runner;
        Transform lit;
        readonly FirmTill[] tills = new FirmTill[3];
        internal FirmTill Till(FirmKind kind) => tills[(int)kind];

        internal static void Build(Transform root, Transform statik, Transform lamps, CareerRunner owner)
        {
            var at = P(Edge - StreetBuilder.Offset.x, 0, Mid);
            var live = Group(root, "Emlak ofisi canlı", at, 90);
            var me = live.gameObject.AddComponent<CityEstate>();
            me.runner = owner;
            Site(Group(statik, "Emlak ofisi", at, 90), Group(lamps, "Emlak ofisi ışıkları", at, 90), me.lit = Group(live, "İç ışıklar", default), new System.Random(67));
            me.Door(live);
            me.Agent(live);
            StreetBuilder.SetLayer(live, StreetBuilder.Outside);
            // İşyerlerinin tabelası ve kasası, müdürlerinin yanında.
            var tills = Root(root, "İşyeri kasaları");
            me.tills[(int)FirmKind.Cabs] = FirmTill.Put(tills, FirmKind.Cabs, CityTaxi.There(2.84f, .12f, -7.3f), 180, CityTaxi.There(-6.2f, .12f, -.55f), -90, owner);
            me.tills[(int)FirmKind.Station] = FirmTill.Put(tills, FirmKind.Station, CityStation.There(-2.75f, .17f, -13.62f), 180, CityStation.There(8.6f, .12f, -12.55f), 90, owner);
            me.tills[(int)FirmKind.Gallery] = FirmTill.Put(tills, FirmKind.Gallery, CityGallery.There(12.4f, .12f, -16.7f), 0, CityGallery.There(12.6f, .12f, -2.6f), 0, owner);
            StreetBuilder.SetLayer(tills, StreetBuilder.Outside);
            Current = me;
        }

        void OnDestroy() { if (Current == this) Current = null; }

        void Door(Transform live)
        {
            var frame = Group(live, "Ofis kapısı", P(0, .12f, -1.7f), 0);
            var slide = frame.gameObject.AddComponent<SlideDoor>();
            (slide.Half, slide.Travel, slide.Reach) = (.4f, .80f, new Vector2(1.6f, 2.2f));
            Transform Leaf(int s)
            {
                var leaf = Root(frame, s < 0 ? "Sol kanat" : "Sağ kanat", P(s * .4f, 0, .14f));
                Block(leaf, P(0, 1.16f, 0), P(.72f, 2.16f, .018f), Bootstrap.Current.glass, 0x90b8cd);
                foreach (int k in new[] { -1, 1 })
                {
                    Box(leaf, P(k * .375f, 1.16f, 0), P(.045f, 2.28f, .05f), 0x1f4a3c);
                    Box(leaf, P(0, 1.16f + k * 1.12f, 0), P(.75f, .05f, .05f), 0x1f4a3c);
                }
                Box(leaf, P(-s * .29f, 1.05f, .045f), P(.03f, .55f, .03f), 0xeac16a);
                Blocker(leaf, P(0, 1.16f, 0), P(.79f, 2.3f, .06f));
                return leaf;
            }
            slide.Left = Leaf(-1);
            slide.Right = Leaf(1);
        }

        void Agent(Transform live)
        {
            var agent = Stand(live, "Perihan Hanım", P(3.4f, .12f, -9.5f), 0, 2, 3, 2, 3);
            void Ask(GameObject at)
            {
                var act = at.AddComponent<HouseInteractable>();
                act.Prompt = "Perihan Hanım'la konuş";
                act.Use = () => { if (agent) agent.Speak(3); runner.Ui.EstatePanel(); };
            }
            if (agent) Ask(agent.gameObject);
            var desk = Root(live, "Danışman masası", P(3.4f, 1.05f, -8.2f)).gameObject;
            var hit = desk.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.size = P(2.1f, .7f, 1.1f);
            Ask(desk);
        }

        void Update()
        {
            var eye = HouseMode.Eye;
            bool near = eye && (eye.transform.position - transform.position).sqrMagnitude < 45 * 45;
            if (lit.gameObject.activeSelf != near) lit.gameObject.SetActive(near);
        }
    }

    /// <summary>Devren satılık işyerinin tabelası; alınınca yerini müdürün yanındaki kasa alır. Kasa doldukça ibresi yükselir, arızada kırmızı yanar.</summary>
    internal sealed class FirmTill : MonoBehaviour
    {
        FirmKind kind;
        CareerRunner runner;
        Transform safe, board, dial;
        Renderer lamp;
        AudioSource voice;
        CareerState S => CareerMode.State;
        internal Vector3 Spot => safe.position;
        internal bool Owned => safe.gameObject.activeSelf;

        static Vector3 P(float x, float y, float z) => new(x, y, z);

        internal static FirmTill Put(Transform root, FirmKind kind, Vector3 at, float yaw, Vector3 sign, float turn, CareerRunner owner)
        {
            var spec = CareerState.Firms[(int)kind];
            var g = Root(root, spec.Name + " kasası");
            var me = g.gameObject.AddComponent<FirmTill>();
            (me.kind, me.runner) = (kind, owner);
            me.Safe(Group(g, "Kasa", at - StreetBuilder.Offset, yaw));
            me.Sale(Group(g, "Devren tabelası", sign - StreetBuilder.Offset, turn), spec);
            me.voice = HouseSounds.Source(me.safe);
            me.Refresh();
            return me;
        }

        // Çelik kasa: kalın kapak, kollu kilit, doluluk ibresi, durum lambası.
        void Safe(Transform s)
        {
            safe = s;
            var steel = Finish(0x3a4a44, .45f, .35f);
            var brass = Finish(0xc9a155, .6f, .6f);
            Soft(s, P(0, .46f, 0), P(.62f, .84f, .54f), .03f, steel, "Gövde");
            Soft(s, P(0, .46f, .285f), P(.52f, .72f, .05f), .02f, Finish(0x2c3a35, .5f, .35f), "Kapak");
            foreach (int k in new[] { -1, 1 }) Disc(s, P(k * .24f, .02f, .2f), .07f, .04f, 0x1c1f1e);
            foreach (float y in new[] { .24f, .68f }) Box(s, P(-.275f, y, .30f), P(.03f, .12f, .03f), 0xc9a155);
            var knob = Group(s, "Çark", P(.10f, .40f, .325f));
            for (int i = 0; i < 4; i++) Box(knob, Vector3.zero, P(.22f, .022f, .022f), 0xc9a155).localEulerAngles = P(0, 0, i * 45);
            var hub = Disc(knob, P(0, 0, .008f), .07f, .03f, 0xc9a155);
            hub.localEulerAngles = P(90, 0, 0);
            hub.GetComponent<Renderer>().sharedMaterial = brass;
            var face = Disc(s, P(-.12f, .64f, .316f), .17f, .012f, 0xf4efe0);
            face.localEulerAngles = P(90, 0, 0);
            for (int i = 0; i <= 4; i++)
            {
                float a = (i * 60 - 120) * Mathf.Deg2Rad;
                Box(s, P(-.12f - .068f * Mathf.Sin(a), .64f + .068f * Mathf.Cos(a), .3235f), P(.008f, .008f, .004f), i == 4 ? 0xa8231b : 0x2b2f33);
            }
            dial = Root(s, "İbre", P(-.12f, .64f, .327f));
            Box(dial, P(0, .030f, 0), P(.010f, .064f, .005f), 0xa8231b);
            lamp = Ball(s, P(.13f, .66f, .315f), Vector3.one * .06f, 0x5bc46b, true).GetComponent<Renderer>();
            Blocker(s, P(0, .46f, 0), P(.64f, .9f, .6f));
            var act = s.gameObject.AddComponent<HouseInteractable>();
            act.DynamicPrompt = () =>
            {
                var f = S.FirmOf(kind);
                if (f == null) return "";
                return f.trouble > 0 ? $"Arızayı gidert  ·  {Interface.Cash(CareerState.FixPrice(f))}" : f.till > 0 ? $"Kasayı al  ·  {Interface.Cash(f.till)}" : "Defterlere bak";
            };
            act.Use = Use;
        }

        void Sale(Transform b, FirmSpec spec)
        {
            board = b;
            var tr = new System.Globalization.CultureInfo("tr-TR");
            // Ayaklı A tabela: iki yüzü de okunur.
            foreach (int s in new[] { -1, 1 })
            {
                var leaf = Group(b, "Yüz", P(0, 0, s * .17f), s > 0 ? 0 : 180);
                leaf.localRotation *= Quaternion.Euler(-11, 0, 0);
                Soft(leaf, P(0, .56f, 0), P(.74f, 1.08f, .035f), .015f, Finish(0x6b4a30, .3f), "Çerçeve");
                Box(leaf, P(0, .56f, .0195f), P(.66f, 1.0f, .006f), 0xf6f0de);
                Box(leaf, P(0, .93f, .0235f), P(.66f, .22f, .006f), 0xa8231b);
                Sign(leaf, "DEVREN", P(0, .93f, .030f), .12f, Color.white, 180);
                Sign(leaf, "SATILIK", P(0, .72f, .026f), .12f, Rgb(0x2b2f33), 180);
                Sign(leaf, spec.Name.ToUpper(tr), P(0, .54f, .026f), .066f, Rgb(0x2b2f33), 180);
                Sign(leaf, Interface.Cash(spec.Price), P(0, .37f, .026f), .11f, Rgb(0xa8231b), 180);
                Sign(leaf, "RICHCITY EMLAK", P(0, .17f, .026f), .055f, Rgb(0x1f6a50), 180);
            }
            Blocker(b, P(0, .55f, 0), P(.74f, 1.1f, .42f));
            var act = b.gameObject.AddComponent<HouseInteractable>();
            act.Prompt = $"{spec.Name}  ·  {Interface.Cash(spec.Price)}";
            act.Use = () => runner.Ui.EstatePanel(10 + (int)kind);
        }

        void Use()
        {
            var f = S.FirmOf(kind);
            if (f == null) return;
            if (f.trouble > 0)
            {
                if (!S.FixFirm(f)) { runner.Ui.Toast("Tamir parası çıkışmıyor."); return; }
                HouseSounds.Play(voice, HouseSounds.Cue.Scrape, .5f);
                runner.Ui.Toast("Usta çağrıldı, arıza giderildi. Yarın kasa tam dolar.");
            }
            else if (f.till > 0)
            {
                long got = S.CollectTill(f, false);
                HouseSounds.Play(voice, HouseSounds.Cue.Jingle, .7f);
                runner.Ui.Toast($"{CareerState.Firms[(int)kind].Name} kasasından {Interface.Cash(got)} aldın.");
            }
            else { runner.Ui.EstatePanel(10 + (int)kind); return; }
            runner.MoneyChanged();
            CareerMode.Save();
            Refresh();
        }

        float next;
        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + .5f;
            Refresh();
        }

        internal void Refresh()
        {
            var f = S.FirmOf(kind);
            bool own = f != null;
            if (safe.gameObject.activeSelf != own) safe.gameObject.SetActive(own);
            if (board.gameObject.activeSelf == own) board.gameObject.SetActive(!own);
            if (!own) return;
            dial.localEulerAngles = P(0, 0, 240 * Mathf.Clamp01((float)f.till / CareerState.TillLimit(f)) - 120);
            lamp.sharedMaterial = Paint(f.trouble > 0 ? 0xff4a3a : 0x5bc46b, true);
        }
    }
}
