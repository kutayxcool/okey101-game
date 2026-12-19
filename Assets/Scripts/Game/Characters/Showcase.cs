using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // "Karakterim" vitrini: kahvehaneden uzakta ayakta duran tam boy karakter, yanında sehpa
    // (çay, sigara paketi, küllük, tesbih) ve seçili şekilde üflenen duman.
    internal sealed class Showcase : MonoBehaviour
    {
        static readonly Vector3 Stage = new(0, -40f, 0);
        public static readonly Vector3 CameraPosition = Stage + new Vector3(.92f, 1.02f, 2.75f); // Kamera -z'ye bakar: ekranın sağı dünya -x.
        public static readonly Quaternion CameraRotation = Quaternion.Euler(4f, 180f, 0);

        Transform model, seat;
        Rosary rosary;
        Cigarette cigarette;
        int avatar = -1, look = -1;
        float nextPuff;
        Quaternion facing;
        bool fog;
        Color ambient;

        public static Showcase Open()
        {
            var root = new GameObject("Vitrin").AddComponent<Showcase>();
            root.transform.position = Stage;
            root.fog = RenderSettings.fog;
            root.ambient = RenderSettings.ambientLight;
            RenderSettings.fog = false; // Kahvehanenin sisi vitrini boğmasın.
            RenderSettings.ambientLight = new Color(.16f, .14f, .12f);
            root.BuildStage();
            return root;
        }

        public void Close()
        {
            RenderSettings.fog = fog;
            RenderSettings.ambientLight = ambient;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        void BuildStage()
        {
            var t = transform;
            Disc(t, new(0, -.02f, 0), 4.2f, .04f, 0x2a1d14);
            Disc(t, new(0, -.005f, 0), 2.6f, .012f, 0x5a2a1e);
            for (int i = 0; i < 18; i++)
            {
                // Arkada koyu ahşap lambri.
                float a = Mathf.Lerp(-80f, 80f, i / 17f) * Mathf.Deg2Rad;
                var plank = Box(t, new(Mathf.Sin(a) * 2.3f, 1.4f, -Mathf.Cos(a) * 2.3f), new(.42f, 2.8f, .05f), i % 2 == 0 ? 0x3b2618 : 0x33200f);
                plank.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
            }
            Light(t, "Ana", new(-1.2f, 2.9f, 2.0f), new(0, 1.0f, 0), 30f, 48f, new Color(1f, .86f, .68f), true);
            Light(t, "Dolgu", new(1.8f, 1.6f, 2.2f), new(.3f, .9f, 0), 10f, 70f, new Color(.72f, .8f, 1f), false);
            Light(t, "Arka", new(.4f, 2.6f, -1.6f), new(0, 1.3f, 0), 14f, 55f, new Color(1f, .78f, .5f), false);

            var sun = Root(t, "Işık Yön").gameObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.25f;
            sun.color = new Color(1f, .9f, .78f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(28f, 160f, 0);
            seat = Root(t, "VitrinKoltuğu");
            // Oyun içi sehpanın ayağı koltuğa göre (-.77, 0, -1.66); karakterin sağına gelsin.
            seat.localPosition = new Vector3(-.62f + .77f, 0, .25f + 1.66f);
            new Tea(seat);
            cigarette = new Cigarette(seat);
            rosary = new Rosary(seat);
        }

        static void Light(Transform parent, string name, Vector3 local, Vector3 target, float intensity, float angle, Color color, bool shadows)
        {
            var go = Root(parent, "Işık " + name, local).gameObject;
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.intensity = intensity;
            l.range = 7f;
            l.spotAngle = angle;
            l.color = color;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            go.transform.rotation = Quaternion.LookRotation(parent.TransformPoint(target) - go.transform.position);
        }

        public void Show(int avatar, int look)
        {
            if (avatar != this.avatar || !model)
            {
                if (model) { model.gameObject.SetActive(false); Destroy(model.gameObject); }
                model = null;
                this.avatar = avatar;
                this.look = -1;
                var entries = RoomArt.Current ? RoomArt.Current.characters : null;
                if (entries != null && (uint)avatar < entries.Length && entries[avatar])
                {
                    model = Instantiate(entries[avatar], transform, false).transform;
                    model.localPosition = Vector3.zero;
                    var bones = Bones();
                    if (bones.TryGetValue("LeftToes", out var toes) && bones.TryGetValue("LeftFoot", out var foot))
                    {
                        var forward = Vector3.ProjectOnPlane(toes.position - foot.position, Vector3.up);
                        if (forward.sqrMagnitude > 1e-6f)
                            model.rotation = Quaternion.FromToRotation(forward.normalized, Vector3.forward) * model.rotation;
                    }
                    // Kollar A duruşundan biraz indirilir; kıyafet daha doğal görünür.
                    foreach (var side in new[] { ("Left", 1f), ("Right", -1f) })
                        if (bones.TryGetValue(side.Item1 + "UpperArm", out var arm))
                            arm.rotation = Quaternion.AngleAxis(side.Item2 * 22f, Vector3.forward) * arm.rotation;
                    facing = model.rotation;
                }
                            }
            if (look == this.look) return;
            this.look = look;
            if (model) Cosmetics.Apply(model, Bones(), look);
            Cosmetics.ApplyProps(seat, rosary, cigarette, look);
            nextPuff = 0;
        }

        Dictionary<string, Transform> Bones()
        {
            var bones = new Dictionary<string, Transform>();
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) bones[t.name] = t;
            return bones;
        }

        void Update()
        {
            if (model)
                model.rotation = Quaternion.AngleAxis(Mathf.Sin(Time.time * .45f) * 32f, Vector3.up) * facing;
            if (cigarette != null && Time.time >= nextPuff)
            {
                nextPuff = Time.time + 2.4f;
                var origin = transform.position + new Vector3(-.5f, 1.12f, .4f); // Kamera yüksekliğinde, ekranın ortasında görünsün.
                cigarette.Ring(origin, CameraPosition - origin, false); // Kameraya doğru gelir; şekil ekranda yerinde büyür.
            }
        }
    }
}
