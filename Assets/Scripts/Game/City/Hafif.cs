using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    /// <summary>Bisiklet ve elektrikli scooter: modelleri LightRides'ta kurulur, burada yürür.</summary>
    internal sealed class Hafif : Vehicle
    {
        readonly LightRide it;
        readonly bool bike;
        readonly GameObject beam;
        readonly Material lensOff;
        readonly BoxCollider hit;
        float crank;

        static Vector3 P(float x, float y, float z) => new(x, y, z);

        // Binenin kökü kalçasının altıdır; ayakta duran scooter'da tahtaya basar.
        internal override Vector3 SeatAt => bike ? P(0, it.Seat.y - .455f, it.Seat.z) : it.Seat;
        internal override Vector3 PegAt => bike ? P(.16f, .30f, -.06f) : it.Seat;
        internal override Vector3 EyeAt => SeatAt + (bike ? P(0, 1.24f, .02f) : P(0, 1.52f, .0f));
        internal override float Gaze => bike ? 22 : 25;
        internal override float Lens => 82;
        internal override float Nose => Size(Model).half;
        internal override float Wide => Size(Model).wide;
        internal override bool Stands => !bike;
        // Bisiklette ayaklar pedalı izler; scooter'da sol ayak önde, sağ ayak arkada tahtaya basar.
        internal override (Vector3 left, Vector3 right)? Steps
        {
            get
            {
                if (!bike) return (P(-.035f, 0, .15f), P(.045f, 0, -.15f));
                Vector3 Foot(Transform pedal) => Lean.InverseTransformPoint(pedal.position) + P(0, -.055f, -.05f) - SeatAt;
                return (Foot(it.PedalL), Foot(it.PedalR));
            }
        }

        internal Hafif(Transform parent, int model, RideLook look) : base(model, look)
        {
            bike = Spec.Kind == RideKind.Bicycle;
            Root = Shapes.Root(parent, Spec.Name);
            Lean = Shapes.Root(Root, "Gövde");
            int paint = Motor.PaintOf(model, look), band = Motor.StripeOf(model, look);
            it = bike ? LightRides.Bicycle(Lean, paint, band) : LightRides.Scooter(Lean, paint, band);
            Steer = it.Steer;
            lensOff = it.Lens.sharedMaterial;
            beam = Beam(Steer, it.Steer.InverseTransformPoint(it.Lens.transform.position) + P(0, .02f, .06f), bike ? 60 : 90, 22, 66);
            if (look.NeonRgb is { } rgb)
            {
                foreach (int s in new[] { -1, 1 })
                    Put(Lean, "Neon", Tube(bike ? new[] { P(s * .032f, .33f, .02f), P(s * .032f, .66f, .36f) } : new[] { P(s * .06f, .112f, .20f), P(s * .06f, .112f, -.28f) }, .007f, 8), Paint(rgb, true));
                Glow(1.1f, bike ? 2 : 1.6f, 1.8f);
            }
            hit = Root.gameObject.AddComponent<BoxCollider>();
            hit.center = P(0, .58f, 0);
            hit.size = P(.42f, 1.1f, Nose * 2);
            StreetBuilder.SetLayer(Root, StreetBuilder.Outside);
            Down(true);
        }

        internal override bool Solid { set { if (hit) hit.enabled = value; } }

        internal override void Roll(float metres)
        {
            float turn = metres / it.Radius * Mathf.Rad2Deg;
            it.Front.Rotate(turn, 0, 0, Space.Self);
            if (!bike || metres > 0) it.Rear.Rotate(turn, 0, 0, Space.Self);
            if (!bike || metres <= 0) return;
            // Pedal tekerin yarısı hızla döner; tabla hep yere paraleldir.
            crank = Mathf.Repeat(crank + turn * .42f, 360);
            it.Crank.localRotation = Quaternion.Euler(crank, 0, 0);
            it.PedalL.localRotation = it.PedalR.localRotation = Quaternion.Euler(-crank, 0, 0);
        }

        internal override void Pose(float handle, float lean, float speed)
        {
            Steer.localRotation = Quaternion.AngleAxis(handle, it.Rake);
            Lean.localRotation = Quaternion.Euler(0, 0, lean);
        }

        internal override Vector3 Hand(int side) => it.Pivot + Steer.localRotation * ((side < 0 ? it.GripL : it.GripR) - it.Pivot) - SeatAt;

        internal override void Lamp(bool on)
        {
            if (beam.activeSelf == on) return;
            beam.SetActive(on);
            it.Lens.sharedMaterial = on ? Paint(0xfff2cc, true) : lensOff;
        }

        internal override void Brake(bool on) { }

        internal override void Down(bool down)
        {
            it.Stand.localRotation = down ? Quaternion.identity : Quaternion.Euler(82, 0, 0);
            if (down) Pose(-18, bike ? 8 : 6, 0);
        }
    }
}
