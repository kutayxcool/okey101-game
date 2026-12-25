using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;
using static Okey.Game.StreetKit;

namespace Okey.Game
{
    /// <summary>
    /// Altın Galeri: Altın Cadde'nin güneyinde, sıfır kilometre üç arabanın döner tablalarda durduğu cam salon. Satılan araba
    /// tablasından kalkar, kapının önünde teslim edilir. Yerel çerçeve: köken kaldırımın iç kenarı, +Z yola (kuzeye) bakar.
    /// </summary>
    internal sealed partial class CityGallery : MonoBehaviour
    {
        internal static CityGallery Current { get; private set; }
        internal const int First = 7;       // galerideki ilk model; ardındaki ikisi de buradadır
        const float Half = (RichCity.GalleryTo - RichCity.GalleryFrom) / 2, Deep = 18, Edge = RichCity.South - 6.4f, Mid = (RichCity.GalleryFrom + RichCity.GalleryTo) / 2;
        static readonly (float x, float z, float face)[] stages = { (-9.4f, -8.6f, 64), (-3.6f, -11.6f, 23), (3.6f, -9.4f, -38) };

        static Vector3 P(float x, float y, float z) => new(x, y, z);
        static Vector2 Local(float x, float z) => new(x - Mid, z - Edge);
        internal static Vector3 There(float x, float y, float z) => new(Mid + x, Apartman.StreetY + y, Edge + z);
        internal static bool Over(Vector3 at) { var p = Local(at.x, at.z); return Mathf.Abs(p.x) < Half && p.y < .5f && p.y > -Deep; }
        /// <summary>Salonun içi: araçla girilmez.</summary>
        internal static bool Indoors(Vector3 at) { var p = Local(at.x, at.z); return Mathf.Abs(p.x) < 13.4f && p.y < -4.6f && p.y > -17.4f; }

        CareerRunner runner;
        Transform live;
        readonly Transform[] shown = new Transform[3];
        readonly TextMesh[] cards = new TextMesh[3];
        CareerState S => CareerMode.State;

        internal static void Build(Transform root, Transform statik, Transform lamps, CareerRunner owner)
        {
            var at = P(Mid - StreetBuilder.Offset.x, 0, Edge);
            var g = Group(statik, "Altın Galeri", at, 0);
            var night = Group(lamps, "Altın Galeri ışıkları", at, 0);
            var live = Group(root, "Altın Galeri canlı", at, 0);
            var me = live.gameObject.AddComponent<CityGallery>();
            (me.runner, me.live) = (owner, live);
            Site(g, night, Group(live, "İç ışıklar", default), new System.Random(61));
            me.Cars();
            me.People();
            StreetBuilder.SetLayer(live, StreetBuilder.Outside);
            Current = me;
            me.Refresh();
        }

        void OnDestroy() { if (Current == this) Current = null; }

        /// <summary>Satın alınan arabanın teslim yeri: çıkışın önü, orası doluysa galerinin kaldırımı.</summary>
        internal static (float x, float z, float yaw) Handover(int model)
        {
            System.Collections.Generic.IEnumerable<(float, float, float)> Places()
            {
                var a = There(10.4f, 0, -1.9f);
                yield return (a.x, a.z, 0);
                for (float x = 5; x > -12; x -= .5f) { var b = There(x, 0, 1.25f); yield return (b.x, b.z, 90); }
            }
            return CityRides.Spot(model, null, Places());
        }

        // Tabladaki arabalar ve bilgi ekranları; tablalar ağır ağır döner.
        void Cars()
        {
            for (int i = 0; i < stages.Length; i++)
            {
                int model = First + i;
                var m = CareerState.RideModels[model];
                var (x, z, face) = stages[i];
                var stand = shown[i] = Group(live, "Vitrin arabası", P(x, .262f, z), face - 32);
                var car = Vehicle.Make(stand, model);
                car.Pose(-16, 0, 0);
                foreach (var c in stand.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                var hit = stand.gameObject.AddComponent<BoxCollider>();
                hit.center = P(0, .72f, 0);
                hit.size = P(car.Wide * 2, 1.4f, car.Nose * 2);
                var act = stand.gameObject.AddComponent<HouseInteractable>();
                act.DynamicPrompt = () => $"{m.Name}  ·  {Interface.Cash(m.Price)}";
                act.Use = () => runner.Ui.YardPanel(model);
                float a = face * Mathf.Deg2Rad;
                var info = Group(live, "Bilgi yazısı", P(x + 3 * Mathf.Sin(a), 0, z + 3 * Mathf.Cos(a)), face);
                Sign(info, m.Name, P(0, 1.235f, .052f), .078f, new Color(1, .84f, .54f), 180);
                cards[i] = Sign(info, "", P(0, 1.10f, .052f), .088f, Color.white, 180);
                var ask = Root(info, "Ekran", P(0, 1.1f, 0)).gameObject;
                var box = ask.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = P(.62f, .6f, .3f);
                var read = ask.AddComponent<HouseInteractable>();
                read.DynamicPrompt = act.DynamicPrompt;
                read.Use = act.Use;
            }
        }

        void People()
        {
            var seller = Stand(live, "Galerici Selin", P(9.6f, .12f, -15.6f), 0, 3, 5, 2, 3);
            if (!seller) return;
            var act = seller.gameObject.AddComponent<HouseInteractable>();
            act.Prompt = "Galerici Selin'le konuş";
            act.Use = () => { seller.Speak(3); runner.Ui.YardPanel(First, -1, true); };
            // Tezgâhın önünden de konuşulur.
            var desk = Root(live, "Galeri tezgâhı", P(9.6f, 1.1f, -14.4f)).gameObject;
            var hit = desk.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.size = P(2.7f, .7f, .9f);
            var over = desk.AddComponent<HouseInteractable>();
            over.Prompt = act.Prompt;
            over.Use = act.Use;
        }

        /// <summary>Oyuncunun aldığı araba tablasından kalkar, ekranında "SATILDI" yazar.</summary>
        internal void Refresh()
        {
            for (int i = 0; i < shown.Length; i++)
            {
                bool sold = S.RideOf(First + i) != null;
                shown[i].gameObject.SetActive(!sold);
                cards[i].text = sold ? "SATILDI" : Interface.Cash(CareerState.RideModels[First + i].Price);
            }
        }

        void Update()
        {
            var eye = HouseMode.Eye;
            if (!eye || (eye.transform.position - live.position).sqrMagnitude > 60 * 60) return;
            for (int i = 0; i < shown.Length; i++) if (shown[i].gameObject.activeSelf) shown[i].Rotate(0, (i == 1 ? -7 : 7) * Time.deltaTime, 0, Space.Self);
        }
    }
}
