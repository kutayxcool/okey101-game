using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;

namespace Okey.Game
{
    /// <summary>
    /// Sokağın kedileri ve köpekleri: yerlerinin çevresinde dolaşır, oturur, uyur. E ile sevilir; çantada yiyecek varsa günde bir beslenir.
    /// Bir kez beslenen artık tanır: yaklaşınca yanına gelir, köpekler bir süre peşinden yürür.
    /// </summary>
    internal sealed class CityPets : MonoBehaviour
    {
        internal static CityPets Current { get; private set; }

        // x ve z R'dedir, zemin sıfırdır; r: dolaştığı çember. Boya, postun üstüne çarpılan renktir.
        internal static readonly (string name, bool dog, int dye, float x, float y, float z, float r)[] List =
        {
            ("Duman", false, 0x9aa4b4, 106.6f, .12f, 106.2f, 2.2f), ("Limon", false, 0xffc070, 103.4f, .12f, 106.6f, 2.2f),
            ("Çakıl", false, 0xffffff, 10.6f, .12f, 105.6f, 2), ("Zeytin", false, 0x585058, RichCity.HillX - 3.4f, CityHill.Top + .12f, RichCity.HillZ + 5.2f, 3),
            ("Boncuk", false, 0xfff0dc, RichCity.HillX + 4, CityHill.Top + .12f, RichCity.HillZ - 6.5f, 3), ("Fıstık", false, 0xffb888, RichCity.BazaarX - 1.4f, .12f, RichCity.BazaarZ + 18, 1.4f),
            ("Kadife", false, 0x6c6470, RichCity.Home - 4.9f, .12f, -90, 1.2f), ("Mırnav", false, 0xd8c8b8, RichCity.East - 4.8f, .12f, 26, 1.2f),
            ("Karabaş", true, 0xffffff, RichCity.DepotX + 25, 0, RichCity.DepotZ - 5.2f, 4), ("Paşa", true, 0xffd2a0, -33.4f, .12f, 111.4f, 2.6f),
            ("Çomar", true, 0xb8a090, RichCity.HillX - 33, CityHill.Ledge + .12f, RichCity.HillZ - 6, 1.4f), ("Fındık", true, 0xffe0b0, RichCity.West + 4.4f, .12f, -78, 1.2f)
        };

        readonly List<StreetPet> pets = new();
        internal IReadOnlyList<StreetPet> All => pets;

        internal static void Begin(Transform root, CareerRunner runner)
        {
            var me = Group(root, "Sokak hayvanları", new Vector3(-StreetBuilder.Offset.x, 0, 0)).gameObject.AddComponent<CityPets>();
            Current = me;
            for (int i = 0; i < List.Length; i++) me.pets.Add(StreetPet.Make(me.transform, i, runner));
            StreetBuilder.SetLayer(me.transform, StreetBuilder.Outside);
        }

        void Update()
        {
            if (!HouseMode.Eye) return;
            var me = transform.InverseTransformPoint(HouseMode.Eye.transform.position) - Vector3.up * 1.62f;
            foreach (var p in pets) p.Tick(me);
        }
    }

    internal sealed class StreetPet : MonoBehaviour
    {
        static CareerState S => CareerMode.State;
        int id;
        string title;
        bool dog;
        Vector3 home, goal;
        float roam, until, speed, looked, ground, bowl;
        int fed = -1;
        PetRig rig;
        AudioSource voice;
        Transform food;
        BoxCollider hit;
        System.Random rand;
        CareerRunner runner;
        float Next(float a, float b) => a + (float)rand.NextDouble() * (b - a);
        internal string Title => title;
        internal bool Awake => gameObject.activeSelf;
        // Tanıdığının, kediyse miyavlayanın da peşine düşer.
        bool Follows => S.PetFriend(id) || !dog && S.Feels(Trip.Meow);

        internal static StreetPet Make(Transform root, int id, CareerRunner runner)
        {
            var (name, dog, dye, x, y, z, r) = CityPets.List[id];
            var t = Shapes.Root(root, "Sokak hayvanı " + name);
            var p = t.gameObject.AddComponent<StreetPet>();
            (p.id, p.title, p.dog, p.home, p.roam, p.runner) = (id, name, dog, new Vector3(x, y, z), r, runner);
            p.rand = new System.Random(id * 131 + 7);
            var body = new Creature(t, dog);
            foreach (var skin in t.GetComponentsInChildren<SkinnedMeshRenderer>()) skin.material.color = new Color32((byte)(dye >> 16), (byte)(dye >> 8), (byte)dye, 255);
            p.rig = new PetRig(body, dog, p.rand);
            p.voice = HouseSounds.Source(t);
            p.hit = t.gameObject.AddComponent<BoxCollider>();
            p.hit.isTrigger = true;
            p.hit.center = dog ? new(0, .40f, .05f) : new(0, .22f, 0);
            p.hit.size = dog ? new(.5f, .84f, 1.05f) : new(.42f, .48f, .62f);
            var act = t.gameObject.AddComponent<HouseInteractable>();
            act.DynamicPrompt = () => p.Dish >= 0 ? $"{name}  ·  besle ({Lang.T(Dishes.All[p.Dish].Name)})" : $"{name}  ·  sev";
            act.Use = p.Touch;
            t.localPosition = p.home;
            t.localRotation = Quaternion.Euler(0, id * 73 % 360, 0);
            p.ground = y;
            p.Settle(id % 3 == 0 ? PetMood.Sleep : PetMood.Sit, 4 + id);
            p.rig.Snap(t);
            t.gameObject.SetActive(false);
            return p;
        }

        // Bugün beslenmediyse ve çantada uygun bir şey varsa verilecek yiyecek.
        int Dish => fed == S.Data.day ? -1 : S.PetFood();

        internal void Touch()
        {
            int dish = Dish;
            if (dish >= 0)
            {
                bool known = S.PetFriend(id);
                int fame = S.Data.fame;
                if (S.FeedPet(id) < 0) return;
                fed = S.Data.day;
                CareerMode.Save();
                rig.Happy = 9;
                Settle(PetMood.Sit, 9);
                if (!food) { food = Shapes.Ball(transform.parent, default, new Vector3(.13f, .07f, .11f), 0xc88a4a); }
                food.localPosition = transform.localPosition + transform.localRotation * new Vector3(.05f, .035f, dog ? .62f : .34f);
                food.gameObject.SetActive(true);
                bowl = Time.time + 6;
                string line = known ? $"{title} karnını doyurdu." : $"{title} karnını doyurdu. Artık seni tanıyor.";
                runner.Ui.Toast(S.Data.fame > fame ? line + " (+1 ün)" : line);
            }
            else { rig.Happy = 4.5f; if (rig.Mood == PetMood.Walk) Settle(PetMood.Sit, 5); }
            if (dog) Say(Voice.Bark, .22f, 1.1f);
            else { Say(Voice.Purr, .45f); if (rig.Mood != PetMood.Sleep) Say(Voice.Meow, .18f, 1.05f); }
        }

        void Say(Voice what, float gain, float pitch = 1)
        {
            if (KiraathanePeople.Quiet) return;
            voice.pitch = pitch;
            voice.PlayOneShot(PetSounds.Clip(what), gain * Bootstrap.Current.settings.sfxVolume);
        }

        void Settle(PetMood next, float seconds) { rig.Mood = next; until = Time.time + seconds; speed = 0; }

        /// <summary>me: oyuncunun ayağı, aynı uzayda.</summary>
        internal void Tick(Vector3 me)
        {
            var at = transform.localPosition;
            float far = (me - at).magnitude;
            bool near = far < 42;
            if (near != gameObject.activeSelf)
            {
                gameObject.SetActive(near);
                if (near) { transform.localPosition = home; ground = home.y; Settle(rand.Next(3) == 0 ? PetMood.Sleep : PetMood.Sit, Next(3, 9)); rig.Snap(transform); }
                else if (food) food.gameObject.SetActive(false);
            }
            if (!near) return;
            if (food && food.gameObject.activeSelf && Time.time > bowl) food.gameObject.SetActive(false);
            rig.Happy = Mathf.Max(0, rig.Happy - Time.deltaTime);
            if (rig.Mood == PetMood.Walk) Walk(me, far);
            else if (Time.time > until || Follows && rig.Happy <= 0 && far is > 2.2f and < 7 && Time.time > looked) Decide(me, far);
            rig.Pose(transform, me, far < 4.5f, Time.deltaTime);
        }

        void Decide(Vector3 me, float far)
        {
            looked = Time.time + 1.2f;
            // Tanıdığına gelir; yerinden çok uzaklaşmaz.
            float leash = dog ? 13 : 6;
            if (Follows && far is > 2.2f and < 7)
            {
                var side = (transform.localPosition - me); side.y = 0;
                var to = me + side.normalized * (dog ? 1.5f : 1.1f);
                if ((to - home).sqrMagnitude < leash * leash && Clear(to)) { Go(to); if (rand.Next(3) == 0) Say(dog ? Voice.Bark : Voice.Meow, .16f); return; }
            }
            if (Time.time < until) return;
            if (rand.Next(5) == 0) { Settle(PetMood.Sleep, Next(14, 30)); return; }
            for (int i = 0; i < 4; i++)
            {
                float a = Next(0, 6.283f), d = roam * Mathf.Sqrt((float)rand.NextDouble());
                var to = home + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
                if ((to - transform.localPosition).sqrMagnitude > .5f && Clear(to)) { Go(to); return; }
            }
            Settle(PetMood.Sit, Next(5, 12));
        }

        void Go(Vector3 to) { goal = to; rig.Mood = PetMood.Walk; until = Time.time + 12; }

        // Yolda duvar, yolun sonunda da aynı yükseklikte zemin var mı? Kaldırımdan yola inilmez.
        bool Clear(Vector3 to)
        {
            var from = transform.localPosition;
            float high = dog ? .45f : .28f;
            Vector3 a = transform.parent.TransformPoint(from + Vector3.up * high), b = transform.parent.TransformPoint(new Vector3(to.x, from.y + high, to.z));
            var way = b - a;
            if (Physics.SphereCast(a, dog ? .24f : .16f, way.normalized, out _, way.magnitude + .25f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            for (int i = 1; i <= 3; i++) if (!Ground(Vector3.Lerp(from, to, i / 3f), out float y) || Mathf.Abs(y - from.y) > .07f) return false;
            return true;
        }

        bool Ground(Vector3 p, out float y)
        {
            y = 0;
            if (!Physics.Raycast(transform.parent.TransformPoint(new Vector3(p.x, transform.localPosition.y + .8f, p.z)), Vector3.down, out var h, 1.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            y = transform.parent.InverseTransformPoint(h.point).y;
            return true;
        }

        void Walk(Vector3 me, float far)
        {
            var at = transform.localPosition;
            var to = goal - at;
            to.y = 0;
            float top = dog ? far > 3.5f && S.PetFriend(id) ? 2.3f : 1.2f : .75f;
            speed = Mathf.MoveTowards(speed, top, Time.deltaTime * 3);
            float step = speed * Time.deltaTime;
            if (to.magnitude <= step + .05f || Time.time > until || dog && far < .9f) { Settle(rand.Next(4) == 0 ? PetMood.Stand : PetMood.Sit, Next(4, 10)); return; }
            float yaw = Quaternion.LookRotation(to).eulerAngles.y;
            transform.localRotation = Quaternion.Euler(0, Mathf.LerpAngle(transform.localEulerAngles.y, yaw, 1 - Mathf.Exp(-7 * Time.deltaTime)), 0);
            rig.Phase += step * (dog ? 7.2f : 15.5f);
            at += to.normalized * step;
            if ((Time.frameCount + id) % 4 == 0 && Ground(at, out float y) && Mathf.Abs(y - at.y) < .3f) ground = y;
            at.y = Mathf.Lerp(at.y, ground, 1 - Mathf.Exp(-12 * Time.deltaTime));
            transform.localPosition = at;
        }
    }
}
