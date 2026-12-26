using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;

namespace Okey.Game
{
    /// <summary>Molaya gelen motorcular: üç motor, üç kişi. Kurallar CareerState.Bikers.cs'tedir.</summary>
    internal sealed class CityBikers : MonoBehaviour
    {
        internal static CityBikers Current { get; private set; }
        static CareerState S => CareerMode.State;
        const float Near = 74, Gone = 92;

        sealed class Man
        {
            public Folk F;
            public BuyerMood Mood;
            public Vector3 Seat;
            public float Yaw, Owed;
        }

        // Grubun yereli: motorlar yan yana, burunları +z; insanlar motorların önünde yarım halka.
        static readonly (Vector3 at, float yaw, int model, int paint)[] bikes = { (new(-1.75f, 0, -.5f), 14, 2, 16), (new(0, 0, -.7f), 4, 1, 1), (new(1.75f, 0, -.5f), -10, 2, 10) };
        static readonly (Vector3 at, float yaw, int style, int outfit, int hair)[] people =
        {
            (new(0, 0, 1.25f), 0, 3, 6, 0), (new(-1.35f, 0, 1.0f), 48, 2, 6, 5), (new(1.4f, 0, .95f), -42, 0, 6, 0)
        };

        CareerRunner runner;
        Transform camp;
        readonly Man[] men = new Man[3];
        readonly (Vector3 at, float yaw)?[] seats = new (Vector3, float)?[CareerState.BikerStops.Length];
        readonly bool[] told = new bool[CareerState.BikerStops.Length];
        int place = -1;
        float scan, moved = -9, talkUntil;
        Vector3 last;

        internal static void Begin(Transform root, CareerRunner runner)
        {
            var me = Group(root, "Motorcular", new Vector3(-StreetBuilder.Offset.x, 0, 0)).gameObject.AddComponent<CityBikers>();
            me.runner = runner;
            Current = me;
        }

        internal bool Shown => camp;
        internal Vector3? At(Vector3 local) => camp ? HouseMode.Root.InverseTransformPoint(camp.TransformPoint(local)) : null;
        internal Vector3 Face => men[0] != null && men[0].F.Frame ? men[0].F.Frame.position + Vector3.up * 1.55f : HouseMode.Eye.transform.position + HouseMode.Eye.transform.forward * 2;

        /// <summary>Aldıkları malı hemen orada denerler; hâli üçünde birden görünür.</summary>
        internal void Taste(int trips) { foreach (var m in men) m?.Mood.Feel(trips); }

        // Yazılı yerin çevresinde, üç motorun ve üç kişinin sığdığı ilk düz boşluk.
        bool Fit(int stop, out Vector3 at, out float yaw)
        {
            var spot = CareerState.BikerStops[stop];
            Physics.SyncTransforms();
            for (int k = 0; k < 70; k++)
            {
                float turn = k * 2.4f, r = .75f * Mathf.Sqrt(k);
                at = new Vector3(spot.X + r * Mathf.Cos(turn), .12f, spot.Z + r * Mathf.Sin(turn));
                if (!Ground(at, out float y)) continue;
                at.y = y;
                bool lonely = true;
                foreach (var b in CareerState.Buyers) lonely &= new Vector2(b.X - at.x, b.Z - at.z).sqrMagnitude > 14;
                foreach (var b in CareerState.Sellers) lonely &= new Vector2(b.X - at.x, b.Z - at.z).sqrMagnitude > 14;
                if (!lonely) continue;
                for (int j = 0; j < 4; j++)
                {
                    yaw = spot.Yaw + j * 90;
                    var q = Quaternion.Euler(0, yaw, 0);
                    bool flat = true;
                    for (int c = 0; c < 9 && flat; c++) flat = Ground(at + q * new Vector3((c % 3 - 1) * 2.3f, 0, (c / 3 - 1) * 1.7f + .2f), out float g) && Mathf.Abs(g - y) < .05f;
                    if (!flat || Physics.CheckBox(transform.TransformPoint(at + q * new Vector3(0, 1.15f, .2f)), new Vector3(2.55f, 1.05f, 2.0f), transform.rotation * q, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    return true;
                }
            }
            (at, yaw) = (default, 0);
            return false;
        }

        bool Ground(Vector3 p, out float y)
        {
            bool hit = Physics.Raycast(transform.TransformPoint(p + Vector3.up * 1.2f), Vector3.down, out var h, 2.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            y = hit ? transform.InverseTransformPoint(h.point).y : 0;
            return hit;
        }

        void Update()
        {
            if (S == null || !HouseMode.Eye || !CareerMode.Active) return;
            var eye = HouseMode.Eye.transform;
            var me = transform.InverseTransformPoint(eye.position);
            if ((me - last).magnitude > 12) moved = Time.time;
            last = me;
            if (Time.time > scan)
            {
                scan = Time.time + .6f;
                Watch(me, eye);
            }
            if (camp) Live(eye);
        }

        void Watch(Vector3 me, Transform eye)
        {
            int now = S.BikersOut ? S.BikerPlace : -1;
            int show = camp ? place : now;
            if (show < 0) return;
            var spot = CareerState.BikerStops[show];
            float far = new Vector2(spot.X - me.x, spot.Z - me.z).magnitude;
            bool on = now == show && me.y is > -4 and < 26 && far < (camp ? Gone : Near);
            if (on == (bool)camp) return;
            // Gözün önünde belirmez, kaybolmaz.
            var to = transform.TransformPoint(new Vector3(spot.X, 1.2f, spot.Z)) - eye.position;
            if (far < 60 && Time.time - moved > 1 && Vector3.Angle(eye.forward, to) < 55 || HouseHud.Paused && camp && far < 12) return;
            if (!on) { Clear(); return; }
            if (seats[show] == null)
            {
                // Zemini daha açılmamış olabilir: yaklaşınca yeniden bakılır.
                if (!Fit(show, out var at, out float yaw))
                {
                    if (!told[show] && far < 40) { told[show] = true; Debug.Log($"OKEY motorcular sığmadı {spot.Name}"); }
                    return;
                }
                seats[show] = (at, yaw);
                Debug.Log($"OKEY motorcular {spot.Name} {at} {yaw}");
            }
            place = show;
            Make();
        }

        internal void Clear()
        {
            if (camp) Destroy(camp.gameObject);
            camp = null;
            for (int i = 0; i < men.Length; i++) men[i] = null;
        }

        void Make()
        {
            var (at, yaw) = seats[place].Value;
            camp = Group(transform, "Motorcu molası", at, yaw);
            foreach (var (p, turn, model, paint) in bikes)
            {
                var g = Group(camp, "Motor", p, turn);
                Vehicle.Make(g, model, new RideLook { Paint = paint, Plate = "" }).Down(true);
                foreach (var c in g.GetComponentsInChildren<Collider>()) c.enabled = false;
                StreetKit.Blocker(g, new Vector3(0, .6f, 0), new Vector3(.75f, 1.2f, 2.0f));
                Helmet(g, model == 1 ? 0xb5402e : 0x20242a);
            }
            for (int i = 0; i < people.Length; i++)
            {
                var (p, turn, style, outfit, hair) = people[i];
                int look = Cosmetics.Set(Cosmetics.Set(0, Cosmetics.Slot.Outfit, outfit), Cosmetics.Slot.Hair, hair);
                var f = Folk.Create(camp, style, look, 910 + i);
                if (f == null) continue;
                f.Dress(look);
                f.Frame.name = CareerState.BikerNames[i];
                f.Frame.localPosition = p;
                f.Frame.localRotation = Quaternion.Euler(0, turn, 0);
                if (i == 0) Bandana(f, 0xb5302a);
                var hit = f.Frame.gameObject.AddComponent<BoxCollider>();
                hit.isTrigger = true;
                hit.center = new Vector3(0, .95f, 0);
                hit.size = new Vector3(.7f, 1.85f, .7f);
                var act = f.Frame.gameObject.AddComponent<HouseInteractable>();
                string name = CareerState.BikerNames[i];
                act.DynamicPrompt = () => S.BikerRoom > 0 ? $"{name}  ·  toptan mal alıyorlar" : $"{name}  ·  konuş";
                act.Use = () => { talkUntil = Time.time + 3; runner.Ui.BikerTalk(); };
                var mood = f.Frame.gameObject.AddComponent<BuyerMood>();
                mood.Begin(f, p);
                men[i] = new Man { F = f, Mood = mood, Seat = p, Yaw = turn };
            }
            StreetBuilder.SetLayer(camp, StreetBuilder.Outside);
        }

        // Başa sıkı sıkı bağlı bandana: ense düğümü ve iki ucu arkada.
        static Mesh cloth;
        static void Bandana(Folk f, int color)
        {
            var head = f.Bone("Head");
            if (!head) return;
            var h = Group(f.Frame, "Bandana", Vector3.zero);
            h.position = head.position + Vector3.up * .252f;
            h.localScale = Vector3.one * 1.56f;
            var m = PlaceKit.Finish(color, .15f);
            cloth = cloth ? cloth : PlaceKit.Turned(new Vector2(0, 104), new Vector2(48, 98), new Vector2(86, 74), new Vector2(106, 38), new Vector2(112, 6), new Vector2(110, -6), new Vector2(104, -8));
            PlaceKit.Put(h, "Bez", cloth, m);
            PlaceKit.Soft(h, new Vector3(0, .004f, -.115f), new Vector3(.034f, .026f, .024f), .008f, m);
            foreach (int s in new[] { -1, 1 })
            {
                var end = PlaceKit.Soft(h, new Vector3(s * .020f, -.034f, -.122f), new Vector3(.024f, .072f, .006f), .003f, m);
                end.localEulerAngles = new Vector3(14, 0, s * 16);
            }
            foreach (int i in new[] { -2, -1, 0, 1, 2 })
            {
                float a = i * .42f;
                Shapes.Ball(h, new Vector3(Mathf.Sin(a) * .109f, .018f, Mathf.Cos(a) * .109f), new Vector3(.014f, .014f, .006f), 0xf2ead8).localRotation = Quaternion.Euler(0, a * Mathf.Rad2Deg, 0);
            }
            foreach (var c in h.GetComponentsInChildren<Collider>()) Destroy(c);
            h.SetParent(head, true);
        }

        // Selenin üstünde duran kask.
        static void Helmet(Transform g, int color)
        {
            var h = Group(g, "Kask", new Vector3(0, .99f, -.42f));
            var shell = Shapes.Ball(h, Vector3.zero, new Vector3(.25f, .24f, .28f), color);
            var glass = Shapes.Ball(h, new Vector3(0, .005f, .035f), new Vector3(.215f, .13f, .235f), 0x0c1016);
            foreach (var t in new[] { shell, glass }) if (t.TryGetComponent<Collider>(out var c)) Destroy(c);
        }

        void Live(Transform eye)
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < men.Length; i++)
            {
                var m = men[i];
                if (m == null) continue;
                var frame = m.F.Frame;
                var d = frame.position - eye.position;
                float far = d.magnitude;
                m.Owed += dt;
                if (far > 24 && (Time.frameCount + i) % 3 != 0) continue;
                bool close = far < 4.5f && !CareerMode.AtTable;
                if (!m.Mood.Busy)
                {
                    float yaw = m.Yaw;
                    if (close) { var to = camp.InverseTransformDirection(-d); yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; }
                    var e = frame.localEulerAngles;
                    frame.localRotation = Quaternion.Euler(e.x, Mathf.MoveTowardsAngle(e.y, yaw, m.Owed * 150), e.z);
                }
                // Yalnızken sırayla kendi aralarında konuşurlar.
                int speaker = (int)(Time.time / 4.2f) % 4;
                m.F.Look = close ? eye.position : men[(i + 1) % 3] is { } mate ? mate.F.Frame.position + Vector3.up * 1.5f : null;
                m.F.Talking = Time.time < talkUntil ? i == 0 : !close && speaker == i;
                m.F.Mood = .35f;
                m.F.Hands = i == 0 ? FolkHands.Fold : m.F.Talking ? FolkHands.Point : FolkHands.Swing;
                m.F.Tick(m.Owed, 0);
                m.Owed = 0;
            }
        }
    }
}
