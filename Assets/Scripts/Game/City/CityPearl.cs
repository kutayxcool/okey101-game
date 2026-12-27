using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.HouseRoom;

namespace Okey.Game
{
    /// <summary>
    /// Siyah İnci'nin gizli satıcıları: ayaklı bavulla köşe başında dururlar, polis yaklaşınca kapağı kapatıp başka yere bakarlar. Çantası dolu
    /// geçenin yolunu keserler; kavgada yenilince bavul devrilir, ihbar edilince satıcı bavulu kapıp kaçar.
    /// Kurallar CareerState.Pearl.cs'tedir, kavganın sahnesi CityFight'tadır.
    /// </summary>
    internal sealed class CityPearl : MonoBehaviour
    {
        internal enum Step { Behind, Coming, Asking, Back, Fighting }
        internal static CityPearl Current { get; private set; }
        static CareerState S => CareerMode.State;
        const float Near = 64, Gone = 82, Reach = 11, Give = 19, Foot = 17, Car = 24;
        static readonly Vector3 Seat = new(0, 0, -.98f), Ring = new(0, 0, 1.35f);
        static readonly Vector3[] around = { new(-1.15f, 0, -.98f), new(-1.15f, 0, .95f) };

        sealed class Stand
        {
            public Quarter Area;
            public Transform T;
            public Folk Man;
            public Step Now;
            public readonly List<Vector3> Path = new();
            public float Owed, TalkUntil, Fall = -1, Level, Look, Hush = -9, Shut;
            public Transform Lid, Tray;
            public bool Fled, Settled;
        }

        readonly Stand[] all = new Stand[CareerState.QuarterCount];
        readonly (Vector3 at, float yaw)?[] seats = new (Vector3, float)?[CareerState.QuarterCount];
        readonly bool[] told = new bool[CareerState.QuarterCount];
        CareerRunner runner;
        float scan, quiet;

        internal static void Begin(Transform root, CareerRunner runner)
        {
            var me = Group(root, "Siyah İnci", new Vector3(-StreetBuilder.Offset.x, 0, 0)).gameObject.AddComponent<CityPearl>();
            me.runner = runner;
            Current = me;
        }

        /// <summary>Adamın kendisi: siyah takım, konuşulabilir.</summary>
        internal static Folk Dress(Transform parent, int quarter)
        {
            var man = CareerState.PearlMen[quarter];
            int look = Cosmetics.Set(0, Cosmetics.Slot.Outfit, 6);
            var f = Folk.Create(parent, man.Style, look, 830 + quarter);
            if (f == null) return null;
            f.Dress(look);
            f.Frame.name = man.Name;
            var hit = f.Frame.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.center = new Vector3(0, .95f, 0);
            hit.size = new Vector3(.7f, 1.85f, .7f);
            StreetBuilder.SetLayer(f.Frame, StreetBuilder.Outside);
            return f;
        }

        /// <summary>Pusuya gelen isimsiz adam: aynı siyah takım, başka yüz.</summary>
        internal static Folk Thug(Transform parent, int seed)
        {
            int look = Cosmetics.Set(0, Cosmetics.Slot.Outfit, 6);
            var f = Folk.Create(parent, new[] { 0, 3, 1, 4 }[seed % 4], look, 860 + seed % 40);
            if (f == null) return null;
            f.Dress(look);
            f.Frame.name = "Pusudaki adam";
            var hit = f.Frame.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.center = new Vector3(0, .95f, 0);
            hit.size = new Vector3(.7f, 1.85f, .7f);
            StreetBuilder.SetLayer(f.Frame, StreetBuilder.Outside);
            return f;
        }

        internal Folk Man(Quarter q) => all[(int)q]?.Man;
        internal Step? Doing(Quarter q) => all[(int)q]?.Now;
        /// <summary>Tezgâhın yeri, evin yerelinde; yakında kurulu değilse null.</summary>
        internal Vector3? At(Quarter q, Vector3 local) => all[(int)q] is { } o && o.T ? HouseMode.Root.InverseTransformPoint(o.T.TransformPoint(local)) : null;
        internal bool Crowding => System.Array.Exists(all, o => o != null && o.Now is Step.Coming or Step.Asking or Step.Fighting);

        // Tezgâh duvara yaslanır; doluysa duvar boyunca kayar. Müşterilerin ve satıcıların önünü kapatmaz.
        bool Fit(int q, out Vector3 at, out float yaw)
        {
            var man = CareerState.PearlMen[q];
            yaw = man.Yaw;
            var turn = Quaternion.Euler(0, yaw, 0);
            Vector3 fore = turn * Vector3.forward, side = turn * Vector3.right;
            float from = CityHill.Over(new Vector3(man.X, Apartman.StreetY, man.Z)) ? CityHill.High(man.X, man.Z) : .12f;
            Physics.SyncTransforms();
            for (int i = 0; i < 61; i++)
            {
                float slide = (i + 1) / 2 * .4f * (i % 2 == 0 ? 1 : -1);
                at = new Vector3(man.X, from, man.Z) + side * slide;
                if (!Ground(at, out float y)) continue;
                at.y = y;
                if (Physics.Raycast(transform.TransformPoint(at + Vector3.up * 1.1f), transform.rotation * -fore, out var wall, 4, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    at = transform.InverseTransformPoint(wall.point) + fore * 1.36f;
                at.y = y;
                bool free = true;
                foreach (var b in CareerState.Buyers) free &= new Vector2(b.X - at.x, b.Z - at.z).sqrMagnitude > 5.3f;
                foreach (var k in CareerState.Sellers) free &= new Vector2(k.X - at.x, k.Z - at.z).sqrMagnitude > 5.3f;
                for (int c = 0; c < 6 && free; c++)
                    free = Ground(at + side * ((c % 3 - 1) * .9f) + fore * (c < 3 ? .5f : -1.1f), out float g) && Mathf.Abs(g - y) < .06f;
                if (free && !Shut(at, yaw)) return true;
            }
            at = default;
            return false;
        }

        // Bavulun yeri ya da müşterinin duracağı yer dolu mu?
        bool Shut(Vector3 at, float yaw)
        {
            var turn = Quaternion.Euler(0, yaw, 0);
            return Hit(new Vector3(0, 1.12f, -.3f), new Vector3(.8f, .95f, .72f)) || Hit(new Vector3(0, 1, 1.5f), new Vector3(.45f, .8f, .6f));
            bool Hit(Vector3 p, Vector3 half) => Physics.CheckBox(transform.TransformPoint(at + turn * p), half, transform.rotation * turn, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        bool Ground(Vector3 p, out float y)
        {
            bool hit = Physics.Raycast(transform.TransformPoint(p + Vector3.up * 1.2f), Vector3.down, out var h, 2.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            y = hit ? transform.InverseTransformPoint(h.point).y : 0;
            return hit;
        }

        static bool Awake24 { get { float h = S.Data.minute / 60 % 24; return h is >= 9 or < 2; } }

        void Update()
        {
            if (S == null || !HouseMode.Eye || !CareerMode.Active) return;
            var eye = HouseMode.Eye.transform;
            var me = transform.InverseTransformPoint(eye.position);
            if (Time.time > scan)
            {
                scan = Time.time + .5f;
                for (int q = 0; q < all.Length; q++) Watch(q, me, eye);
            }
            foreach (var o in all) if (o != null) Live(o, me, eye);
        }

        void Watch(int q, Vector3 me, Transform eye)
        {
            var o = all[q];
            var man = CareerState.PearlMen[q];
            bool open = S.StandOpen((Quarter)q);
            if (o == null && !open) return;
            var at = seats[q]?.at ?? new Vector3(man.X, 0, man.Z);
            float far = new Vector2(at.x - me.x, at.z - me.z).magnitude;
            bool on = open && me.y is > -4 and < 26 && far < (o == null ? Near : Gone);
            if (o != null && o.Fall >= 0) return;
            // Kavgada ya da yol keserken gece bitse de kaybolmaz.
            if (o != null && o.Now != Step.Behind && far < Gone) return;
            if (on && o == null)
            {
                if (seats[q] == null)
                {
                    if (!Fit(q, out var p, out float yaw))
                    {
                        // Zemini daha açılmamış olabilir: yaklaşınca yeniden bakılır.
                        if (!told[q] && far < 40) { told[q] = true; Debug.Log($"OKEY inci tezgâhı sığmadı {(Quarter)q}"); }
                        return;
                    }
                    seats[q] = (p, yaw);
                    Debug.Log($"OKEY inci tezgâhı {(Quarter)q} {p}");
                }
                all[q] = Make(q);
            }
            else if (!on && o != null) Drop(q);
            // Direkler ve bitkiler yaklaşınca belirir: yeri doluysa bavul yanındaki boş yere kurulur.
            else if (o != null && !o.Settled && far < 42)
            {
                o.Settled = true;
                foreach (var c in o.T.GetComponentsInChildren<Collider>()) c.enabled = false;
                Physics.SyncTransforms();
                bool shut = Shut(at, seats[q].Value.yaw);
                foreach (var c in o.T.GetComponentsInChildren<Collider>()) c.enabled = true;
                if (shut) { seats[q] = null; Drop(q); return; }
            }
            if (all[q] is not { } s) return;
            // Adam geceyarısından sonra ikide gider, dokuzda gelir.
            bool here = Awake24;
            if (here && s.Man == null) Hire(s);
            else if (!here && s.Man != null && (far > 34 || Vector3.Angle(eye.forward, s.T.position - eye.position) > 60)) { s.Man.Free(); s.Man = null; }
        }

        Stand Make(int q)
        {
            var (at, yaw) = seats[q].Value;
            var o = new Stand { Area = (Quarter)q, T = Group(transform, "Siyah İnci tezgâhı", at, yaw), Level = at.y };
            var bench = PatrolKit.Case(o.T, Vector3.zero, 180, out o.Lid);
            foreach (var c in bench.GetComponentsInChildren<Collider>()) DestroyImmediate(c);
            o.Tray = o.Lid.parent;
            var body = bench.gameObject.AddComponent<BoxCollider>();
            body.center = new Vector3(0, .45f, 0);
            body.size = new Vector3(1.1f, .9f, .58f);
            var act = o.T.gameObject.AddComponent<HouseInteractable>();
            var hit = o.T.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.center = new Vector3(0, .95f, .12f);
            hit.size = new Vector3(1.24f, 1.0f, .8f);
            act.Available = () => o.Man != null && o.Now == Step.Behind && o.Fall < 0;
            act.DynamicPrompt = () => Say(o);
            act.Blocked = () => Wait(o);
            act.Use = () => Speak(o);
            StreetBuilder.SetLayer(o.T, StreetBuilder.Outside);
            if (Awake24) Hire(o);
            return o;
        }

        void Hire(Stand o)
        {
            o.Man = Dress(o.T, (int)o.Area);
            if (o.Man == null) return;
            o.Man.Frame.localPosition = Seat;
            o.Man.Frame.localRotation = Quaternion.identity;
            var act = o.Man.Frame.gameObject.AddComponent<HouseInteractable>();
            act.Available = () => o.Now == Step.Behind && o.Fall < 0;
            act.DynamicPrompt = () => Say(o);
            act.Blocked = () => Wait(o);
            act.Use = () => Speak(o);
            var dare = FightMark.Put(o.Man, FoeKind.Pearl, (int)o.Area, CareerState.PearlMen[(int)o.Area].Name, CareerState.PearlMen[(int)o.Area].Level + 1);
            dare.Gear = dare.Level >= 4 ? FightGear.Bat : dare.Level == 3 ? FightGear.Slipper : FightGear.Fists;
            dare.Can = () => o.Now is Step.Behind or Step.Coming && o.Fall < 0;
            dare.Home = () => transform.InverseTransformPoint(o.T.TransformPoint(Seat));
            // Kavgada şehrin uzayında yürür, bitince tezgâhına bağlanır.
            dare.Began = () => { o.Now = Step.Fighting; o.Man.Frame.SetParent(transform, true); };
            dare.Done = end => End(o, end);
        }

        static string Say(Stand o) => $"{CareerState.PearlMen[(int)o.Area].Name}  ·  {(S.PearlOffer ? "anlaşma teklifi var" : "Siyah İnci")}";
        static string Wait(Stand o) => o.Shut > .5f ? "Polis yakında. Bavulu kapattı, seni tanımıyor." : null;

        // Yaya memur ya da devriye arabası yakındaysa bavul kapanır.
        bool Police(Vector3 world)
        {
            if (CityCrowd.Current && CityCrowd.Current.OfficerAt is { } cop && Off(cop) < Foot) return true;
            return CityWatch.Current && CityWatch.Current.Now != CityWatch.Beat.Off && Off(HouseMode.Root.TransformPoint(CityWatch.Current.CarSpot(Vector3.zero))) < Car;
            float Off(Vector3 p) => new Vector2(p.x - world.x, p.z - world.z).magnitude;
        }

        internal bool Hidden(Quarter q) => all[(int)q] is { } o && o.Shut > .5f;

        void Speak(Stand o)
        {
            o.TalkUntil = Time.time + 3;
            runner.Ui.PearlTalk(o.Area);
        }

        void Drop(int q)
        {
            if (all[q] == null) return;
            if (all[q].T) Destroy(all[q].T.gameObject);
            all[q] = null;
        }

        void Live(Stand o, Vector3 me, Transform eye)
        {
            if (o.Fall >= 0) { Topple(o); return; }
            if (o.Man == null || FightMark.Holds(o.Man)) return;
            var frame = o.Man.Frame;
            if (o.Now == Step.Fighting)
            {
                frame.SetParent(o.T, true);
                frame.localPosition = Seat;
                o.Now = Step.Behind;
            }
            float dt = Time.deltaTime, speed = 0;
            var to = eye.position - frame.position;
            float far = new Vector2(to.x, to.z).magnitude;
            bool hush = Time.time < o.Hush;
            if (Time.time > o.Hush - 3.5f && Police(o.T.position)) o.Hush = Time.time + 4;
            o.Shut = Mathf.MoveTowards(o.Shut, hush ? 1 : 0, dt * 3.2f);
            Fold(o);
            bool busy = HouseHud.Paused || CareerMode.AtTable || CityRides.Riding != null || CityBins.Inside || runner.AtWork;
            switch (o.Now)
            {
                case Step.Behind:
                    if (busy || hush || Time.time < quiet || far > Reach || far < 2.2f || !S.TollDue(o.Area) || CityCrowd.Current && CityCrowd.Current.Chased) break;
                    o.Now = Step.Coming;
                    o.Path.Clear();
                    o.Path.AddRange(around);
                    runner.Ui.Toast($"{CareerState.PearlMen[(int)o.Area].Name}: “{Okey.Core.Lang.T("Hop! Bir dakika bekle bakayım.")}”");
                    Debug.Log($"OKEY inci yol kesiyor {o.Area}");
                    break;
                case Step.Coming:
                    if (hush) { Home(o); break; }
                    if (far > Give || CityRides.Riding != null || CareerMode.AtTable) { S.TollAsked(); Home(o); break; }
                    if (busy) break;
                    if (o.Path.Count > 0) speed = Go(o, o.Path[0], 2.3f, dt, true);
                    else if (far > 1.55f) speed = Go(o, o.T.InverseTransformPoint(new Vector3(eye.position.x, frame.position.y, eye.position.z)), 2.5f, dt, false);
                    else
                    {
                        o.Now = Step.Asking;
                        o.TalkUntil = Time.time + 3;
                        S.TollAsked();
                        runner.Ui.TollTalk(o.Area);
                    }
                    break;
                case Step.Asking:
                    // Konuşma kapandıysa yerine döner; kavga çıktıysa Fight durumu değiştirmiştir.
                    if (!HouseHud.Paused) Home(o);
                    break;
                case Step.Back:
                    if (o.Path.Count > 0) speed = Go(o, o.Path[0], 1.7f, dt, true);
                    else { frame.localPosition = Seat; o.Now = Step.Behind; }
                    break;
            }
            // Polis varken duvara dönüp havaya bakar; boştayken yoldan geçene döner, konuşanın yüzüne bakar.
            if (speed == 0 && hush && o.Now == Step.Behind)
                frame.localRotation = Quaternion.RotateTowards(frame.localRotation, Quaternion.Euler(0, 105 + 10 * Mathf.Sin(Time.time * .6f), 0), dt * 200);
            else if (speed == 0)
            {
                var d = o.T.InverseTransformDirection(to);
                float yaw = far < 7 && Mathf.Abs(Mathf.Atan2(d.x, d.z)) < 1.7f || o.Now == Step.Asking ? Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg : 12 * Mathf.Sin(Time.time * .37f + (int)o.Area);
                frame.localRotation = Quaternion.RotateTowards(frame.localRotation, Quaternion.Euler(0, yaw, 0), dt * 170);
            }
            o.Man.Look = hush && o.Now == Step.Behind ? frame.TransformPoint(new Vector3(.5f, 3.4f, 3)) : far < 7 ? eye.position : null;
            o.Man.Talking = Time.time < o.TalkUntil;
            o.Man.Mood = -.35f;
            o.Man.Hands = o.Now is Step.Behind or Step.Asking && speed == 0 ? FolkHands.Fold : FolkHands.Swing;
            o.Owed += dt;
            if (far > 24 && (Time.frameCount + (int)o.Area) % 3 != 0) return;
            o.Man.Tick(o.Owed, speed);
            o.Owed = 0;
        }

        // Kapak: açıkken arkaya yaslanır, kapanırken hızlanıp çarpar.
        static void Fold(Stand o) { if (o.Lid) o.Lid.localRotation = Quaternion.Euler(138 * (1 - o.Shut * o.Shut), 0, 0); }

        void Home(Stand o)
        {
            o.Now = Step.Back;
            o.Path.Clear();
            var p = o.Man.Frame.localPosition;
            if (p.z > .4f) o.Path.Add(around[1]);
            o.Path.Add(around[0]);
            o.Path.Add(Seat);
        }

        // Tezgâhın yerelinde yürür; zemini kaldırıma ve yola göre izler. Dönen: hızı.
        float Go(Stand o, Vector3 goal, float speed, float dt, bool drop)
        {
            var frame = o.Man.Frame;
            var p = frame.localPosition;
            var d = new Vector3(goal.x - p.x, 0, goal.z - p.z);
            float left = d.magnitude;
            if (drop && left < .12f) { o.Path.RemoveAt(0); return speed; }
            d /= Mathf.Max(left, .001f);
            p += d * Mathf.Min(left, speed * dt);
            if (Time.time > o.Look)
            {
                o.Look = Time.time + .1f;
                o.Level = Ground(transform.InverseTransformPoint(o.T.TransformPoint(p)), out float y) ? y - transform.InverseTransformPoint(o.T.position).y : 0;
            }
            p.y = Mathf.MoveTowards(p.y, o.Level, dt * 1.6f);
            frame.localPosition = p;
            frame.localRotation = Quaternion.RotateTowards(frame.localRotation, Quaternion.LookRotation(d), dt * 420);
            return speed;
        }

        // ---------- Kavga ----------

        /// <summary>Semt için kavga: yol kesildiyse olduğu yerde, değilse tezgâhın önünde. skip: hiç dövüşmeden sonucu zar belirler.</summary>
        internal void Fight(Quarter area, bool skip = false)
        {
            if (all[(int)area] is not { } o || o.Man == null || o.Fall >= 0) return;
            if (skip)
            {
                bool won = Random.Range(0, 100) < S.BrawlOdds(area);
                var (money, packs) = Settle(o, won, true);
                if (won) o.Fall = 0;
                runner.Ui.BrawlPage(area, won, true, money, packs);
                return;
            }
            if (o.Now is not (Step.Coming or Step.Asking)) o.Man.Frame.localPosition = Ring;
            CityFight.Current.Start(o.Man.Frame.GetComponent<FightMark>());
        }

        /// <summary>İhbar edilen satıcı bavulu kapıp kaçar; devriye arabası yola çıkar.</summary>
        internal void Bolt(Quarter area)
        {
            CityWatch.Current?.Tip();
            if (all[(int)area] is not { } o || o.Man == null || o.Fall >= 0) return;
            (o.Fall, o.Fled) = (0, true);
            ScreenSound.Play("klik", .8f);
            Debug.Log($"OKEY inci kaçtı {area}");
        }

        (int money, int packs) Settle(Stand o, bool won, bool skipped)
        {
            var got = S.Brawl(o.Area, won, skipped);
            quiet = Time.time + 25;
            CareerMode.Save();
            runner.MoneyChanged();
            Debug.Log($"OKEY inci kavga {o.Area} kazandı={won} geçti={skipped} para={got.money} paket={got.packs}");
            return got;
        }

        // Kazanınca bavul devrilir, bayılan adam CityFight'ta kalır: ayılınca kaçar.
        void End(Stand o, FightEnd end)
        {
            quiet = Time.time + 25;
            if (end == FightEnd.Fled) return;
            var (money, packs) = Settle(o, end == FightEnd.Won, false);
            string area = Okey.Core.Lang.T(CareerState.QuarterNames[(int)o.Area]);
            if (end == FightEnd.Lost) { if (packs > 0) runner.Ui.Toast($"{o.Man.Frame.name} çantandan {packs} paket aldı."); return; }
            o.Fall = 0;
            o.Man = null;
            ScreenSound.Play("kazan1", .8f);
            runner.Ui.Toast($"Tezgâh devrildi: {Interface.Cash(money)}, +1 ün. {area}: Siyah İnci %{S.Grip(o.Area)}");
        }

        // Kapağı kapatır, bavulu eline alır; ayakları arkasından devrilir.
        void Grab(Stand o, float t)
        {
            o.Shut = Mathf.Clamp01(t / .35f);
            Fold(o);
            if (t > .55f && o.Tray && o.Man != null && o.Tray.parent != o.Man.Frame)
            {
                foreach (var l in o.T.GetComponentsInChildren<Light>()) l.enabled = false;
                o.Tray.SetParent(o.Man.Frame, false);
                o.Tray.localScale = Vector3.one * .82f;
                o.Tray.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.right);
                o.Tray.localPosition = new Vector3(.30f, .56f, .06f);
                o.Man.RightGoal = new Vector3(.36f, .80f, .06f);
            }
            float k = Mathf.Clamp01((t - .6f) / .55f);
            if (o.T) o.T.localRotation = Quaternion.Euler(0, seats[(int)o.Area].Value.yaw, 0) * Quaternion.Euler(-86 * k * k, 0, 0);
        }

        // Devrilen tezgâh: sarsılır, yassılır, toz olur; adam arkasına bakmadan kaçar.
        void Topple(Stand o)
        {
            if (HouseHud.Paused) return;
            float was = o.Fall;
            o.Fall += Time.deltaTime;
            if (was == 0)
            {
                foreach (var c in o.T.GetComponentsInChildren<Collider>()) c.enabled = false;
                if (o.Man != null)
                {
                    o.Man.Frame.SetParent(transform, true);
                    o.Man.Hands = FolkHands.Up;
                    o.Man.Mood = -1;
                    o.Man.Look = null;
                }
                if (o.Fled) o.Man.Hands = FolkHands.Swing;
                else PearlDust.At(transform, o.T.position);
                if (!o.Fled && !KiraathanePeople.Quiet) AudioSource.PlayClipAtPoint(CitySounds.Crash, o.T.position + Vector3.up, KiraathanePeople.Volume);
            }
            float t = o.Fall;
            if (o.Fled) Grab(o, t);
            else if (o.T)
            {
                float squash = t < .5f ? 1 - .92f * (t / .5f) * (t / .5f) : .08f;
                o.T.localScale = t < .55f ? new Vector3(1 + (1 - squash) * .25f, squash, 1 + (1 - squash) * .25f) : Vector3.zero;
                if (t >= .55f) { Destroy(o.T.gameObject); o.T = null; }
            }
            if (o.Man != null && (!o.Fled || t > .55f))
            {
                // Kaldırım boyunca, oyuncunun olmadığı yana koşar.
                var frame = o.Man.Frame;
                var side = Quaternion.Euler(0, seats[(int)o.Area].Value.yaw, 0) * Vector3.right;
                var eye = transform.InverseTransformPoint(HouseMode.Eye.transform.position);
                if (Vector3.Dot(frame.localPosition - eye, side) < 0) side = -side;
                var p = frame.localPosition + side * (4.6f * Time.deltaTime);
                if (Ground(p, out float y)) p.y = Mathf.MoveTowards(p.y, y, Time.deltaTime * 2);
                frame.localPosition = p;
                frame.localRotation = Quaternion.RotateTowards(frame.localRotation, Quaternion.LookRotation(side), Time.deltaTime * 700);
                o.Man.Tick(Time.deltaTime, 4.6f);
            }
            else o.Man?.Tick(Time.deltaTime, 0);
            if (t < 7 || t < 14 && o.Man != null && Vector3.Angle(HouseMode.Eye.transform.forward, o.Man.Frame.position - HouseMode.Eye.transform.position) < 50) return;
            o.Man?.Free();
            if (o.T) Destroy(o.T.gameObject);
            all[(int)o.Area] = null;
        }
    }

    /// <summary>Devrilen tezgâhın tozu: açılıp sönen yumaklar.</summary>
    internal sealed class PearlDust : MonoBehaviour
    {
        readonly List<(Transform t, Vector3 v, float size)> puffs = new();
        float age;

        internal static void At(Transform parent, Vector3 at)
        {
            var g = Shapes.Root(parent, "Toz").gameObject.AddComponent<PearlDust>();
            g.transform.position = at;
            for (int i = 0; i < 22; i++)
            {
                float a = i * 2.4f, r = .25f + i * .035f;
                var b = Shapes.Ball(g.transform, new Vector3(Mathf.Cos(a) * r, .15f + i % 4 * .22f, Mathf.Sin(a) * r * .6f), Vector3.one * .1f, i % 5 == 0 ? 0x9a5ac8 : i % 2 == 0 ? 0xd8cdb8 : 0xbfb29a);
                if (b.TryGetComponent<Collider>(out var c)) Destroy(c);
                g.puffs.Add((b, new Vector3(Mathf.Cos(a) * 1.5f, .8f + i % 3 * .35f, Mathf.Sin(a) * 1.2f), .30f + i % 4 * .09f));
            }
            StreetBuilder.SetLayer(g.transform, StreetBuilder.Outside);
        }

        void Update()
        {
            age += Time.deltaTime;
            float k = age / 1.5f;
            var eye = HouseMode.Eye ? HouseMode.Eye.transform.position : transform.position + Vector3.up * 99;
            foreach (var (t, v, size) in puffs)
            {
                t.localPosition += v * (Time.deltaTime * Mathf.Exp(-2.6f * age));
                t.localScale = Vector3.one * (size * 1.5f * Mathf.Sin(Mathf.PI * Mathf.Sqrt(Mathf.Clamp01(k))) * Mathf.InverseLerp(.7f, 2.2f, (t.position - eye).magnitude)); // göze yapışan toz ekranı kaplamaz
            }
            if (k >= 1) Destroy(gameObject);
        }
    }
}
