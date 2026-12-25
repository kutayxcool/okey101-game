using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    /// <summary>
    /// Şehir Hastanesi: Fener Yolu'nun doğusunda. Bayılan burada, yatakta kendine gelir; danışma yol gösterir, doktor muayene edip
    /// toparlar, eczanede su, simit ve ayıltan maden suyu satılır.
    /// </summary>
    internal sealed partial class CityHospital : MonoBehaviour
    {
        internal static CityHospital Current { get; private set; }

        // Yerel eksenler: +X kuzey, +Z yol. Köken kaldırımın iç kenarı, arsanın ortası.
        const float Half = (RichCity.ClinicTo - RichCity.ClinicFrom) / 2, Deep = 18, Edge = RichCity.East + 5.5f, Mid = (RichCity.ClinicFrom + RichCity.ClinicTo) / 2;
        const float DoorX = -3, DoorZ = -6.5f;

        static Vector3 P(float x, float y, float z) => new(x, y, z);
        static Vector2 Local(float x, float z) => new(z - Mid, Edge - x);
        /// <summary>Hastanenin yerelinden evin köküne.</summary>
        internal static Vector3 There(float x, float y, float z) => new(Edge - z, Apartman.StreetY + y, Mid + x);
        internal static bool Over(Vector3 at) { var p = Local(at.x, at.z); return Mathf.Abs(p.x) < Half && p.y < .5f && p.y > -Deep; }
        /// <summary>Binanın içi: motorla girilmez, göğün sesi ve ışığı kısılır.</summary>
        internal static bool Indoors(Vector3 at) { var p = Local(at.x, at.z); return p.x is > -16 and < 7.6f && p.y is < -6.4f and > -17.4f; }

        CareerRunner runner;
        Transform live;
        Bystander desk, doctor, chemist;
        CareerState S => CareerMode.State;

        internal static void Build(Transform root, Transform statik, Transform lamps, CareerRunner owner)
        {
            var at = P(Edge - StreetBuilder.Offset.x, 0, Mid);
            var g = Group(statik, "Hastane", at, -90);
            var night = Group(lamps, "Hastane ışıkları", at, -90);
            var live = Group(root, "Hastane canlı", at, -90);
            var lit = Group(live, "İç ışıklar", default);
            var me = live.gameObject.AddComponent<CityHospital>();
            (me.runner, me.live) = (owner, live);
            Site(g, night, lit, new System.Random(83));
            me.Doors();
            me.People();
            StreetBuilder.SetLayer(live, StreetBuilder.Outside);
            Current = me;
        }

        void OnDestroy() { if (Current == this) Current = null; }

        // ---------- Kayar kapı ----------

        void Doors()
        {
            var frame = Group(live, "Kayar kapı", P(DoorX, .12f, DoorZ));
            var steel = Finish(0x5a6a74, .55f, .4f);
            var pane = Bootstrap.Current.glass;
            foreach (int s in new[] { -1, 1 }) Block(frame, P(s * 1.57f, 1.29f, 0), P(.06f, 2.58f, .26f), steel, 0);
            Block(frame, P(0, 2.545f, 0), P(3.2f, .07f, .26f), steel, 0);
            var slide = frame.gameObject.AddComponent<SlideDoor>();
            slide.Left = Leaf(-1);
            slide.Right = Leaf(1);

            Transform Leaf(int s)
            {
                var leaf = Root(frame, "Kanat", P(s * .775f, 0, 0));
                foreach (int k in new[] { -1, 1 }) Block(leaf, P(k * .74f, 1.25f, 0), P(.06f, 2.46f, .05f), steel, 0);
                foreach (float y in new[] { .06f, 1.05f, 2.45f }) Block(leaf, P(0, y, 0), P(1.42f, y is 1.05f ? .05f : .10f, .05f), steel, 0);
                Block(leaf, P(0, 1.25f, 0), P(1.42f, 2.3f, .012f), pane, 0);
                Box(leaf, P(0, 1.42f, .010f), P(1.42f, .07f, .004f), 0x109898);
                var hit = leaf.gameObject.AddComponent<BoxCollider>();
                hit.center = P(0, 1.25f, 0);
                hit.size = P(1.54f, 2.5f, .06f);
                return leaf;
            }
        }

        // ---------- Kişiler ----------

        void People()
        {
            desk = Stand(live, "Danışma görevlisi", P(-2.4f, .12f, -11.5f), 0, 4, 2, 2, 3);
            Ask(desk, "Danışmaya sor", () => runner.Ui.Toast(S.Weak || S.OverDrunk
                ? "Danışma: “Yüzün solgun. Doktor Bey sağdaki odada, geç bekletmesin.”"
                : "Danışma: “Geçmiş olsun. Doktor sağda, eczane solda, yatan hastalar arkada.”"));
            doctor = Stand(live, "Doktor Nihal", P(-13.2f, .12f, -13.9f), 0, 1, 3, 1, 2);
            Ask(doctor, "Doktor Nihal'a muayene ol", Examine);
            chemist = Stand(live, "Eczacı", P(5.4f, .12f, -9.3f), -90, 6, 4, 2, 4);
            Ask(chemist, "Eczaneden al", () => runner.Ui.CounterPage("Şehir Eczanesi", "Geçmiş olsun, aldığın doğruca çantana girer.", Dishes.Chemist, pack: true));
        }

        static void Ask(Bystander who, string prompt, System.Action use)
        {
            if (!who) return;
            var act = who.gameObject.AddComponent<HouseInteractable>();
            act.Prompt = prompt;
            act.Use = () => { who.Speak(3); use(); };
        }

        void Examine()
        {
            if (!S.CanExamine(out var why)) { runner.Ui.Toast(why); return; }
            int paid = S.Examine();
            runner.MoneyChanged();
            runner.Ui.Toast($"Doktor Nihal: “Serumu taktık, turp gibisin.” Muayene {Interface.Cash(paid)}.");
            CareerMode.Save();
        }

        /// <summary>Bayılanın gözünü açtığı yer: yatağının ayak ucu, yüzü koğuşa dönük.</summary>
        internal static (Vector3 at, float yaw) Bed
        {
            get
            {
                Vector3 at = There(6.4f, .12f, -13.2f), d = There(.6f, .12f, -15.6f) - at;
                return (at, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
            }
        }
    }

    // İki yana kayan cam kapı: biri yaklaşınca açılır.
    internal sealed class SlideDoor : MonoBehaviour
    {
        internal Transform Left, Right;
        internal float Half = .775f, Travel = 1.42f, Front = .14f; // kanadın orta yeri, kayma boyu, duvarın önüne çıkışı
        internal Vector2 Reach = new(2, 2.4f);                      // açıldığı uzaklık: yana ve öne
        internal bool Wheels;                                       // araçla gelene de açılır
        float open, goal, hold;
        AudioSource sound;

        void Update()
        {
            if (HouseHud.Frozen || CareerMode.AtTable || !HouseMode.Walker) return;
            var who = Wheels && CityRides.Riding != null ? CityRides.Current.Machine.Root : HouseMode.Walker.transform;
            var p = transform.InverseTransformPoint(who.position);
            bool near = Mathf.Abs(p.x) < Reach.x && Mathf.Abs(p.z) < Reach.y && Mathf.Abs(p.y) < 1.6f;
            if (near)
            {
                hold = 1.1f;
                if (goal == 0)
                {
                    goal = 1;
                    sound ??= HouseSounds.Source(transform);
                    HouseSounds.Play(sound, HouseSounds.Cue.Creak, .05f);
                }
            }
            else if ((hold -= Time.deltaTime) <= 0) goal = 0;
            open = Mathf.MoveTowards(open, goal, Time.deltaTime * 2.4f);
            float slide = Mathf.SmoothStep(0, 1, open) * Travel;
            // Açılan kanat duvarın içine değil önüne kayar.
            Left.localPosition = new Vector3(-Half - slide, 0, Front);
            Right.localPosition = new Vector3(Half + slide, 0, Front);
        }
    }
}
