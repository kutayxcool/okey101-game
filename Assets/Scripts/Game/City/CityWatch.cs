using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;

namespace Okey.Game
{
    /// <summary>
    /// Aranma: kademeyi soğutur, devriye arabasını sürer, üçüncü kademede yolları tutar. Araba boş zamanda oyuncunun çevresinde dolanır, malı
    /// sezerse durur ve memur iner; ikinci kademeden sonra sirenle son görülen yere gelir. Kurallar CareerState.Police.cs'tedir.
    /// </summary>
    internal sealed class CityWatch : MonoBehaviour
    {
        internal enum Beat { Off, Patrol, Brake, Rush, Search, Wait }

        internal static CityWatch Current { get; private set; }
        static CareerState S => CareerMode.State;
        const float Cruise = 6.6f, Hurry = 15.5f, Bend = 4.6f, Lane = 1.5f, BlockAt = 44;

        CareerRunner runner;
        PatrolKit.Cruiser car;
        AudioSource engine, siren;
        readonly System.Random dice = new(4127);
        readonly List<Vector3> path = new();
        readonly List<bool> bends = new();
        float along, speed, next = 25, glance, doubt, since, plan;
        bool sees;
        float tipped;                     // ihbar geldi, araba daha yola çıkamadı
        float points;                     // son bakıştaki aranma puanı: sıçrarsa suç şimdi, burada işlendi
        bool shown;
        float stuck, push;                // trafikle bekleşme süresi; bu ana kadar yolu o açar
        float wary;                       // ihbara geliyor: bu ana kadar gözü açık
        Vector3 last;                     // oyuncunun polisçe son görüldüğü yer
        float pace;                       // oyuncunun yürüyüş hızı
        Vector3 step;

        internal Beat Now { get; private set; }
        internal float Pace => speed;
        internal bool Sees => sees;
        internal float Doubt => doubt;
        internal Vector3 CarAt => car.Root.localPosition;
        internal int Blocks => blocks.Count;
        /// <summary>Sınama: araba gelmesin (false) ya da hemen gelsin (true).</summary>
        internal bool? Send;

        internal static void Begin(Transform root, CareerRunner owner)
        {
            var me = Group(root, "Devriye", new Vector3(-StreetBuilder.Offset.x, 0, 0)).gameObject.AddComponent<CityWatch>();
            me.runner = owner;
            me.Make();
            Current = me;
        }

        void OnDestroy() { if (Current == this) Current = null; }

        void Make()
        {
            car = PatrolKit.Car(transform);
            foreach (var c in car.Root.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
            var hull = car.Root.gameObject.AddComponent<BoxCollider>();
            hull.center = new Vector3(0, .74f, 0);
            hull.size = new Vector3(1.8f, 1.4f, 4.3f);
            car.Root.gameObject.AddComponent<Rigidbody>().isKinematic = true;
            engine = CitySounds.Loop(car.Root.gameObject, CitySounds.Engine(3), 34);
            siren = CitySounds.Loop(car.Root.gameObject, CitySounds.Siren, 80);
            StreetBuilder.SetLayer(car.Root, StreetBuilder.Outside);
            car.Root.gameObject.SetActive(false);
        }

        /// <summary>Trafiğin önünde duracağı gövdeler: araba ve barikatlar, mahallenin uzayında.</summary>
        internal IEnumerable<(Vector3 at, float r)> Bodies
        {
            get
            {
                if (Now != Beat.Off) foreach (int s in new[] { -1, 0, 1 }) yield return (car.Root.localPosition + Shift + car.Root.localRotation * Vector3.forward * (1.6f * s), 1.5f);
                foreach (var b in blocks) foreach (int s in new[] { -1, 1 }) yield return (b.T.localPosition + Shift + b.T.localRotation * new Vector3(1.7f * s, 0, 0), 1.9f);
            }
        }

        // ---------- Yol ----------

        // Köşeleri yayla yuvarlanan, yolun sağından giden nokta dizisi: metrede bir örnek.
        void Lay(Vector3 to)
        {
            var from = car.Root.localPosition;
            var way = RichCity.Route(from.x, from.z, to.x, to.z, true);
            path.Clear();
            bends.Clear();
            along = 0;
            if (way.Count < 2) return;
            Vector3 At(int i) => new(way[i].x, 0, way[i].z);
            var legs = new List<(Vector3 a, Vector3 b)>();
            for (int i = 1; i < way.Count; i++)
            {
                var d = (At(i) - At(i - 1)).normalized;
                var right = new Vector3(d.z, 0, -d.x) * Lane;
                float trim = Mathf.Min(5, (At(i) - At(i - 1)).magnitude * .45f);
                legs.Add((At(i - 1) + right + (i > 1 ? d * trim : Vector3.zero), At(i) + right - (i < way.Count - 1 ? d * trim : Vector3.zero)));
            }
            // Bulunduğu yerden şeride yumuşakça girer.
            Curve(from, Vector3.Lerp(from, legs[0].a, .5f), Vector3.MoveTowards(legs[0].a, legs[0].b, 5), false);
            for (int i = 0; i < legs.Count; i++)
            {
                var a = i == 0 ? path[^1] : legs[i].a;
                float n = (legs[i].b - a).magnitude;
                for (float s = 1; s < n; s++) { path.Add(Vector3.Lerp(a, legs[i].b, s / n)); bends.Add(false); }
                if (i + 1 >= legs.Count) continue;
                // Köşenin tepesi: iki şeridin kesiştiği yer.
                var d = (legs[i].b - legs[i].a).normalized;
                var e = legs[i + 1].a - legs[i].b;
                Curve(legs[i].b, legs[i].b + d * Mathf.Max(0, Vector3.Dot(e, d)), legs[i + 1].a, true);
            }

            void Curve(Vector3 a, Vector3 c, Vector3 b, bool bend)
            {
                int n = Mathf.Max(2, Mathf.CeilToInt((c - a).magnitude + (b - c).magnitude));
                for (int k = 1; k <= n; k++)
                {
                    float t = k / (float)n;
                    path.Add(Vector3.Lerp(Vector3.Lerp(a, c, t), Vector3.Lerp(c, b, t), t));
                    bends.Add(bend);
                }
            }
        }

        Vector3 Sample(float s)
        {
            if (path.Count == 0) return car.Root.localPosition;
            int i = Mathf.Clamp((int)s, 0, path.Count - 1);
            return Vector3.Lerp(path[i], path[Mathf.Min(i + 1, path.Count - 1)], s - i);
        }

        float Left => path.Count - 1 - along;

        void Drive(float top, float dt, Vector3 me)
        {
            float want = top;
            for (int k = 0; k < 10; k += 2) if ((int)along + k < bends.Count && bends[(int)along + k]) want = Mathf.Min(want, Bend + k * .35f + (top > 10 ? 2 : 0));
            want = Mathf.Min(want, Mathf.Sqrt(2 * 4.5f * Mathf.Max(0, Left)));
            // Yolunun üstünde biri ya da araba varsa durur. Karşılıklı bekleşirlerse trafik durur, devriye geçer.
            bool shut = false;
            for (float d = 2; d < 13 && !shut; d += 1)
            {
                var p = Sample(along + d);
                bool car = Time.time > push && CityTraffic.Current && CityTraffic.Current.Near(p + Shift, 1.3f);
                if (!car && Flat(p - me) >= 1.7f) continue;
                shut = true;
                want = Mathf.Min(want, d < 4.2f ? 0 : Mathf.Sqrt(2 * 5 * (d - 4.2f)));
                stuck = car && speed < .4f ? stuck + dt : 0;
            }
            if (!shut) stuck = 0;
            if (stuck > (top > 10 ? .8f : 2)) (stuck, push) = (0, Time.time + 3);
            speed = Mathf.MoveTowards(speed, want, dt * (want < speed ? 10 : top > 10 ? 6 : 3));
            along = Mathf.Min(path.Count - 1, along + speed * dt);
            var at = Sample(along);
            car.Root.localPosition = at;
            var ahead = Sample(along + 1.6f) - at;
            if (ahead.sqrMagnitude > .04f) car.Root.localRotation = Quaternion.RotateTowards(car.Root.localRotation, Quaternion.LookRotation(ahead), dt * (60 + speed * 22));
            car.Roll(speed * dt);
        }

        static float Flat(Vector3 d) => new Vector2(d.x, d.z).magnitude;
        Vector3 Shift => new(transform.localPosition.x, 0, 0);

        // ---------- Akış ----------

        void Update()
        {
            if (S == null || !HouseMode.Eye || !CareerMode.Active) return;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            var eye = HouseMode.Eye.transform;
            var me = transform.InverseTransformPoint(HouseMode.Walker.transform.position);
            var crowd = CityCrowd.Current;
            bool outside = !CareerMode.AtTable && Mathf.Abs(me.y) < 14;
            if (HouseHud.Paused) return;
            pace = Mathf.Lerp(pace, Flat(me - step) / Mathf.Max(dt, .001f), 1 - Mathf.Exp(-8 * dt));
            step = me;
            Look(me, eye, outside);
            bool pressed = sees && Now != Beat.Patrol && Now != Beat.Off || Pressed;
            if (pressed || S.Police.wanted > points + 30) last = me;
            points = S.Police.wanted;
            // Yaya memur hâlâ peşindeyken iz soğumaz.
            if ((pressed || !crowd || !crowd.Chased) && S.Cool(dt, pressed, CityBins.Inside || !outside || Indoors(HouseMode.Walker.transform.localPosition)))
            {
                CareerMode.Save();
                runner.Ui.Toast("İzini kaybettirdin. Bir süre ortalıkta görünme.");
                Debug.Log("OKEY aranma söndü");
            }
            if ((S.Wanted > 0 || shown) && (!crowd || !crowd.Chased)) CityCrowd.Meter(null, 0);
            shown = S.Wanted > 0;
            Hold(me, eye);
            Ride(me, eye, dt, outside);
        }

        // Çatı altı: memur dükkânlara ve evlere girip aramaz.
        bool Indoors(Vector3 local) => runner.Sky.Home.Zone(local + Vector3.up) != SkyZone.Outside || runner.Places.Scene.Sky.Zone(local + Vector3.up) != SkyZone.Outside || CityBazaar.Indoors(local) || CityHill.Indoors(local)
            || CityStation.Indoors(local) || CityHomes.Indoors(local) || CityEstate.Indoors(local) || CraftPlaces.Indoors(local) || CityWorks.Indoors(local) || CityHospital.Indoors(local) || CityGallery.Indoors(local);

        // Arabadaki memurun gözü: aranan her yönden, malı sezen yalnız önünden görür.
        void Look(Vector3 me, Transform eye, bool outside)
        {
            if (Time.time < glance) return;
            glance = Time.time + .15f;
            sees = false;
            if (Now == Beat.Off || !outside || CityBins.Inside) return;
            var to = me - car.Root.localPosition;
            float far = Flat(to), reach = S.Wanted > 0 ? 34 : 15;
            if (far > reach || Vector3.Dot(to.normalized, car.Root.localRotation * Vector3.forward) < (S.Wanted > 0 ? -.8f : -.1f)) return;
            sees = CityCrowd.Sight(car.Root.position + Vector3.up * 1.35f, eye.position);
        }

        void Ride(Vector3 me, Transform eye, float dt, bool outside)
        {
            if (Now == Beat.Off)
            {
                if (Send == false || !outside || Time.time < next && Send != true && S.Wanted < 2) return;
                if (!Enter(me, eye)) { next = Time.time + 1; return; }
                if (Time.time < tipped) Warn();
            }
            var crowd = CityCrowd.Current;
            float far = Flat(me - car.Root.localPosition);
            bool riding = CityRides.Riding != null, loud = S.Wanted >= 2;
            // Aranma kızışınca nerede olursa olsun yönünü değiştirir.
            if (loud && Now is Beat.Patrol or Beat.Brake) { Now = Beat.Rush; plan = 0; }
            switch (Now)
            {
                case Beat.Patrol:
                    float rate = sees ? S.Suspicion(far * .85f, pace > 3.3f || riding) * (Time.time < wary ? 2.8f : 1.5f) : 0;
                    doubt = Mathf.Clamp(doubt + (rate > 0 ? rate : -.14f) * dt, Time.time < wary ? .4f : 0, 1);
                    if (doubt > .02f && crowd && !crowd.Chased) CityCrowd.Meter("Devriye arabası seni süzüyor", doubt);
                    else if (rate == 0 && crowd && !crowd.Chased && crowd.Doubt < .02f && doubt > 0) CityCrowd.Meter(null, 0);
                    if (doubt >= 1) { Now = Beat.Brake; since = Time.time; doubt = 0; break; }
                    if (Left < 6 && !(sees && doubt > .3f && Left > .5f))
                    {
                        // Çağrıldığı yere vardı: biraz bakınır, sonra yoluna gider.
                        wary = Mathf.Min(wary, Time.time + 12);
                        if (far > 95 && !Seen(eye)) { Leave(); return; }
                        Wander(me, 90);
                    }
                    Drive(sees && doubt > .22f ? 2.2f : Cruise, dt, me);
                    break;

                case Beat.Brake:
                    speed = Mathf.MoveTowards(speed, 0, dt * 9);
                    along = Mathf.Min(path.Count - 1, along + speed * dt);
                    car.Root.localPosition = Sample(along);
                    if (speed > .1f) break;
                    if (far < 24 && crowd) crowd.Deploy(Door, false);
                    Now = Beat.Wait;
                    since = Time.time;
                    break;

                case Beat.Rush:
                    if (S.Wanted == 0) { Calm(me); break; }
                    // Çok uzakta kaldıysa bu iş daha yakındaki arabanındır.
                    if (far > 110 && !Seen(eye)) { Leave(); next = 0; return; }
                    // Gördükçe hedefini tazeler; kaybedince son görülen yere kadar sürer.
                    if (Time.time > plan) { plan = Time.time + 1.6f; Lay(sees || Pressed ? me : last); }
                    Drive(Hurry, dt, me);
                    if (sees && far < 13 && !riding || Left < 2 && far < 30 && sees && !riding)
                    {
                        speed = Mathf.MoveTowards(speed, 0, dt * 24);
                        if (speed < 1.5f) { Now = Beat.Wait; since = Time.time; if (crowd) crowd.Deploy(Door, true); }
                    }
                    else if (!sees && Left < 3) { Now = Beat.Search; since = Time.time; Wander(last, 45); }
                    break;

                case Beat.Search:
                    if (S.Wanted == 0) { Calm(me); break; }
                    if (sees || Pressed && far > 26) { Now = Beat.Rush; plan = 0; break; }
                    if (Left < 5) Wander(last, 45);
                    Drive(8.5f, dt, me);
                    break;

                case Beat.Wait:
                    speed = Mathf.MoveTowards(speed, 0, dt * 9);
                    // Memur koşarken araba bekler; oyuncu uzaklaşınca ya da iz kaybolunca yeniden yola çıkar.
                    if (crowd && crowd.Chased && far < 34) { since = Time.time; break; }
                    if (Time.time < since + 3 || crowd && crowd.Duty == CityCrowd.Beat.Talk && crowd.OfficerAt != null) break;
                    if (loud) { Now = Beat.Rush; plan = 0; } else Calm(me);
                    break;
            }
            if (far > 170 && Now != Beat.Rush) { Leave(); return; }
            bool on = Now is Beat.Rush or Beat.Search || Now is Beat.Wait && (loud || crowd && crowd.Chased) || Now == Beat.Brake, quiet = KiraathanePeople.Quiet;
            car.Lights(on, Time.time);
            car.Head(Motor.Dark);
            Sing(siren, Now == Beat.Rush && !quiet, .24f);
            Sing(engine, !quiet, .10f + .012f * speed);
            engine.pitch = .75f + speed / 15;

            void Sing(AudioSource s, bool play, float volume)
            {
                if (play && !s.isPlaying) s.Play(); else if (!play && s.isPlaying) s.Stop();
                s.volume = volume * KiraathanePeople.Volume;
            }
        }

        bool Pressed => CityCrowd.Current && CityCrowd.Current.Pressing || guarded;
        Vector3 Door => car.Root.TransformPoint(new Vector3(Vector3.Dot(HouseMode.Walker.transform.position - car.Root.position, car.Root.right) > 0 ? 1.35f : -1.35f, 0, .3f));

        bool Seen(Transform eye)
        {
            var d = car.Root.position - eye.position;
            return d.magnitude < 70 && Vector3.Angle(eye.forward, d) < 58;
        }

        void Calm(Vector3 me)
        {
            Now = Beat.Patrol;
            doubt = wary = 0;
            Wander(me, 120);
        }

        void Wander(Vector3 around, float reach)
        {
            for (int k = 0; k < 20; k++)
            {
                var n = RichCity.Nodes[dice.Next(RichCity.Nodes.Length)];
                var to = new Vector3(n.x, 0, n.z);
                if (Flat(to - around) > reach + k * 8 || Flat(to - car.Root.localPosition) < 14) continue;
                Lay(to);
                if (path.Count > 12) return;
            }
        }

        /// <summary>Satışı gören biri aradı: devriye arabası sirensiz gelir, buralarda gözü açık dolanır.</summary>
        internal void Tip()
        {
            var me = transform.InverseTransformPoint(HouseMode.Walker.transform.position);
            if (Send == false || Now is not (Beat.Off or Beat.Patrol)) return;
            if (Now == Beat.Off && !Enter(me, HouseMode.Eye.transform)) { next = Time.time + 2; tipped = Time.time + 40; return; }
            Lay(me);
            Warn();
        }
        void Warn() => (doubt, wary, tipped) = (.45f, Time.time + 45, 0);

        // Yolun görünmeyen bir yerinden girer: aranan için daha yakından.
        bool Enter(Vector3 me, Transform eye)
        {
            for (int k = 0; k < 24; k++)
            {
                float a = (float)dice.NextDouble() * 6.283f, far = (S.Wanted >= 2 ? 46 : 58) + (float)dice.NextDouble() * 30;
                RichCity.Nearest(me.x + Mathf.Cos(a) * far, me.z + Mathf.Sin(a) * far, out float x, out float z, true);
                var at = new Vector3(x, 0, z);
                float d = Flat(at - me);
                if (d is < 40 or > 110 || CityTraffic.Current && CityTraffic.Current.Near(at + Shift, 5)) continue;
                var world = transform.TransformPoint(at + Vector3.up);
                if (Vector3.Angle(eye.forward, world - eye.position) < 58 && d < 95 && CityCrowd.Sight(world, eye.position)) continue;
                car.Root.localPosition = at;
                Now = S.Wanted >= 2 ? Beat.Rush : Beat.Patrol;
                (speed, doubt, plan) = (S.Wanted >= 2 ? 10 : 4, 0, 0);
                last = me;
                Lay(me);
                if (path.Count < 8) { Now = Beat.Off; continue; }
                var d0 = path[Mathf.Min(6, path.Count - 1)] - at;
                car.Root.localRotation = Quaternion.LookRotation(new Vector3(d0.x, 0, d0.z) + Vector3.forward * .001f);
                car.Root.gameObject.SetActive(true);
                return true;
            }
            return false;
        }

        void Leave()
        {
            Now = Beat.Off;
            next = Time.time + (S.Police.heat >= 1.5f ? 25 : 45) + (float)dice.NextDouble() * 50;
            car.Lights(false, 0);
            car.Root.gameObject.SetActive(false);
            if (doubt > 0) CityCrowd.Meter(null, 0);
            doubt = wary = 0;
        }

        // ---------- Barikat ----------

        sealed class Block
        {
            public Transform T;
            public Folk Guard;
            public float Side;
            public bool Broken;
        }

        readonly List<Block> blocks = new();
        bool guarded;
        float lookAt, blockNext;

        // Üçüncü kademede oyuncunun çevresindeki araç yolları tutulur: gözünün önünde belirmez, aranma sönünce görünmeden kalkar.
        void Hold(Vector3 me, Transform eye)
        {
            guarded = false;
            if (S.Wanted >= 3 && blocks.Count == 0 && Time.time > blockNext)
            {
                blockNext = Time.time + 2;
                foreach (var (x, z, yaw, half) in RichCity.Around(me.x, me.z, BlockAt))
                {
                    if (blocks.Count == 3) break;
                    var at = new Vector3(x, 0, z);
                    var world = transform.TransformPoint(at + Vector3.up);
                    float d = Flat(at - me);
                    if (d < 24 || Vector3.Angle(eye.forward, world - eye.position) < 55 && CityCrowd.Sight(world, eye.position)) continue;
                    if (CityTraffic.Current && CityTraffic.Current.Near(at + Shift, 4.5f)) continue;
                    blocks.Add(Raise(at, yaw, half));
                }
                if (blocks.Count > 0) { runner.Ui.Toast("Yolları tuttular. Ara sokaklardan git ya da saklan."); Debug.Log($"OKEY barikat {blocks.Count}"); }
            }
            for (int i = blocks.Count - 1; i >= 0; i--)
            {
                var b = blocks[i];
                var d = me - b.T.localPosition;
                float far = Flat(d);
                var world = b.T.position + Vector3.up;
                bool shown = far < 80 && Vector3.Angle(eye.forward, world - eye.position) < 58;
                if (S.Wanted == 0 && (!shown || far > 60) || far > 130) { b.Guard?.Free(); Destroy(b.T.gameObject); blocks.RemoveAt(i); continue; }
                if (S.Wanted > 0) Guard(b, me, eye, far);
                if (b.Guard != null && (far < 40 || Time.frameCount % 4 == 0)) b.Guard.Tick(far < 40 ? Time.deltaTime : Time.deltaTime * 4, 0);
            }
        }

        Block Raise(Vector3 at, float yaw, float half)
        {
            var b = new Block { T = PatrolKit.Block(transform, at, yaw, half + .3f) };
            b.Guard = Folk.Create(b.T, 3, Cosmetics.Set(0, Cosmetics.Slot.Outfit, 1), 905 + blocks.Count);
            if (b.Guard != null)
            {
                OwnDen.Cap(b.Guard);
                b.Guard.Frame.localPosition = new Vector3(-1.5f, 0, .75f);
                b.Guard.Frame.localRotation = Quaternion.Euler(0, 180, 0);
                b.Guard.RightGoal = new Vector3(.34f, 1.28f, .34f);
                var stop = PatrolKit.Paddle(b.Guard.Frame);
                stop.localPosition = new Vector3(.34f, 1.30f, .36f);
                stop.localRotation = Quaternion.Euler(0, 180, 0);
                for (int i = 0; i < 4; i++) b.Guard.Tick(.4f, 0);
            }
            StreetBuilder.SetLayer(b.T, StreetBuilder.Outside);
            return b;
        }

        void Guard(Block b, Vector3 me, Transform eye, float far)
        {
            float side = b.T.InverseTransformPoint(transform.TransformPoint(me)).z;
            bool riding = CityRides.Riding != null;
            // Bariyerin arasından geçen araç yarmış sayılır.
            if (riding && !b.Broken && far < 5 && b.Side < 0 && side >= 0)
            {
                b.Broken = true;
                S.Commit(Crime.Block);
                runner.Ui.Toast("Barikatı yardın! Peşini bırakmazlar.");
            }
            b.Side = side;
            if (b.Guard == null || far > 20 || CityBins.Inside || !CityCrowd.Sight(b.Guard.Frame.position + Vector3.up * 1.6f, eye.position)) { if (b.Guard != null) b.Guard.Look = null; return; }
            guarded = true;
            b.Guard.Look = eye.position;
            // Yanına sokulanın peşine düşer.
            if (far > 7.5f || riding || !CityCrowd.Current || !CityCrowd.Current.Deploy(b.Guard.Frame.position, true)) return;
            b.Guard.Free();
            b.Guard = null;
        }

        /// <summary>Sınama: barikatlardan birinin yeri, kökün uzayında.</summary>
        internal Vector3 BlockSpot(int i, Vector3 local) => HouseMode.Root.InverseTransformPoint(blocks[i].T.TransformPoint(local));
        internal Vector3 CarSpot(Vector3 local) => HouseMode.Root.InverseTransformPoint(car.Root.TransformPoint(local));
    }
}
