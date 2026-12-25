using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    /// <summary>
    /// Fener Taksi: Fener Yolu'nun doğusunda, hastanenin kuzeyindeki durak. Kâhya Rıza mesai verir; arabası olmayan
    /// durağın sarı taksisini alır, kazancın üçte biri durağa kalır. İşin akışı CityJobs'tadır.
    /// </summary>
    internal sealed partial class CityTaxi : MonoBehaviour
    {
        internal static CityTaxi Current { get; private set; }

        // Yerel eksenler: +X kuzey, +Z yol. Köken kaldırımın iç kenarı, arsanın ortası.
        const float Half = (RichCity.CabsTo - RichCity.CabsFrom) / 2, Deep = 13, Edge = RichCity.East + 5.5f, Mid = (RichCity.CabsFrom + RichCity.CabsTo) / 2;

        static Vector3 P(float x, float y, float z) => new(x, y, z);
        internal static Vector3 There(float x, float y, float z) => new(Edge - z, Apartman.StreetY + y, Mid + x);
        internal static bool Over(Vector3 at) => Mathf.Abs(at.z - Mid) < Half && at.x > Edge - .5f && at.x < Edge + Deep;
        /// <summary>Durağın kiralık taksisinin yeri: burnu yola bakar.</summary>
        internal static (float x, float z, float yaw) Bay => (Edge + 6.2f, Mid - .3f, -90);

        internal static void Build(Transform root, Transform statik, Transform lamps, CareerRunner owner)
        {
            var at = P(Edge - StreetBuilder.Offset.x, 0, Mid);
            Site(Group(statik, "Taksi durağı", at, -90), Group(lamps, "Durak ışıkları", at, -90), new System.Random(61));
            var live = Group(root, "Durak canlı", at, -90);
            var me = live.gameObject.AddComponent<CityTaxi>();
            var riza = Stand(live, "Kâhya Rıza", P(2.4f, .12f, -2.6f), 0, 0, 1, 1);
            if (riza)
            {
                var act = riza.gameObject.AddComponent<HouseInteractable>();
                act.DynamicPrompt = () => CityJobs.Current && CityJobs.Current.OnShift ? "Kâhya Rıza: mesaiyi bitir" : "Kâhya Rıza'dan mesai iste";
                act.Use = () => { riza.Speak(3); owner.Ui.CabPage(); };
            }
            StreetBuilder.SetLayer(live, StreetBuilder.Outside);
            Current = me;
        }

        void OnDestroy() { if (Current == this) Current = null; }

        /// <summary>Çalışan arabanın tepe levhası ve damalı şeridi.</summary>
        internal static Transform Dress(Vehicle m)
        {
            var g = Shapes.Root(m.Lean, "Taksi levhası");
            float roof = CareerState.RideModels[m.Model].Shape switch { 0 => 1.24f, 1 => 1.475f, _ => 1.445f };
            Badge(g, roof, m.Wide);
            foreach (var c in g.GetComponentsInChildren<Collider>(true)) Destroy(c);
            StreetBuilder.SetLayer(g, StreetBuilder.Outside);
            return g;
        }
    }
}
