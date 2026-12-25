using System.Collections;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.PlaceKit;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    /// <summary>
    /// Yan işlerin yürüyen hâli: paket servis (al, taşı, doğru zile bas) ve taksicilik (yolcuyu al, sarsmadan götür, laf yetiştir).
    /// Kurallar Okey.Core'daki CourierJob ile CabRide'dadır. İşler kayda girmez: oyundan çıkınca yarım kalan iş düşer.
    /// Taksicilik CityJobs.Cab.cs'te, gösterge ve sayfalar Interface.Jobs.cs'tedir.
    /// </summary>
    internal sealed partial class CityJobs : MonoBehaviour
    {
        internal static CityJobs Current { get; private set; }
        /// <summary>Hedef iğnesi işindir: varınca silinmez.</summary>
        internal static bool Owns => Current && Current.goalName != null && CityMap.GoalName == Current.goalName;

        CareerRunner runner;
        CareerState S => CareerMode.State;

        internal static void Begin(Transform root, CareerRunner owner)
        {
            var j = root.gameObject.AddComponent<CityJobs>();
            j.runner = owner;
            // Evin kökündeki parçalar semt değişince gizlenir; işlerin kişileri ve halkaları onunla aynı yerde ama şehrin içinde durur.
            j.ground = Root(root, "İşler");
            j.ground.SetPositionAndRotation(HouseMode.Root.position, HouseMode.Root.rotation);
            Current = j;
        }

        Transform ground;

        void Start() { if (CityRides.Current) CityRides.Current.Hit += Bumped; }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            StreetKit.Doors.Clear();
        }

        // ---------- Kapılar ----------

        internal readonly struct Door
        {
            internal readonly Vector3 Wall, At;            // kapının dibi ve önünde durulan yer, evin kökünde
            internal readonly float Yaw;                   // kapının baktığı yön
            internal Door(Vector3 wall, Vector3 at, float yaw) => (Wall, At, Yaw) = (wall, at, yaw);
        }

        List<Door> doors;
        List<(float x, float z)> steps;

        /// <summary>Yoldan yürünüp önünde durulabilen apartman kapıları.</summary>
        internal List<Door> Doors
        {
            get
            {
                if (doors != null) return doors;
                doors = new List<Door>();
                steps = new List<(float, float)>();
                Physics.SyncTransforms();
                foreach (var (at, face) in StreetKit.Doors)
                {
                    var wall = HouseMode.Root.InverseTransformPoint(at);
                    if (Mathf.Abs(wall.y - Apartman.StreetY) > .6f) continue;
                    var front = wall + face * 1.25f;
                    front.y = Apartman.StreetY + .12f;
                    RichCity.Nearest(front.x, front.z, out float px, out float pz, true);
                    var road = new Vector3(px - front.x, 0, pz - front.z);
                    if (road.magnitude is < 2.5f or > 10 || Vector3.Dot(road.normalized, face) < .6f) continue;
                    if (doors.Exists(d => (d.At - front).sqrMagnitude < 9)) continue;
                    var foot = HouseMode.Root.TransformPoint(front);
                    if (Physics.CheckCapsule(foot + Vector3.up * .45f, foot + Vector3.up * 1.4f, .30f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (!Physics.Raycast(foot + Vector3.up, Vector3.down, out var ground, 1.4f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(ground.point.y - foot.y) > .16f) continue;
                    doors.Add(new Door(wall, front, Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg));
                    steps.Add((front.x, front.z));
                }
                Debug.Log($"OKEY iş kapıları {doors.Count}/{StreetKit.Doors.Count}");
                return doors;
            }
        }
        List<(float x, float z)> Steps { get { _ = Doors; return steps; } }

        Door DoorAt((float x, float z) p)
        {
            var best = Doors[0];
            foreach (var d in Doors) if (Far(d) < Far(best)) best = d;
            return best;
            float Far(Door d) => (d.At.x - p.x) * (d.At.x - p.x) + (d.At.z - p.z) * (d.At.z - p.z);
        }

        // ---------- Teklifler ----------

        readonly CourierJob[] offers = new CourierJob[3];
        int offered = -1;

        /// <summary>Üç saatte bir ve her teslimattan sonra yenilenen üç iş: tek kapı, iki kapı, üç kapı.</summary>
        internal CourierJob[] Offers
        {
            get
            {
                int seed = S.Data.day * 64 + (int)(S.Data.minute / 180) + S.Jobs.done[0] * 9973 + S.Jobs.skipped * 31;
                if (seed == offered) return offers;
                offered = seed;
                for (int i = 0; i < 3; i++) offers[i] = CourierJob.Make(seed, i, Steps);
                return offers;
            }
        }
        /// <summary>Üç kapılı iş kalfaya verilir.</summary>
        internal bool Locked(int size) => size == 2 && S.JobRank(JobKind.Courier) == 0;
        internal int PayOf(CourierJob j) => S.JobPay(JobKind.Courier, j.Pay);

        /// <summary>Kendi yapmayanın payı neye göre hesaplanır: taksi ve balıkta ortalama bir işin parası.</summary>
        internal int Usual(JobKind kind) => S.JobPay(kind, kind == JobKind.Taxi ? 190 : 170);

        /// <summary>Geç tuşu: işi başkası yapar, yarısı gelir. Dönen: söylenecek söz.</summary>
        internal string Skip(JobKind kind, int full)
        {
            if (!S.CanSkip(out var why)) return why;
            int pay = S.SkipJob(kind, full);
            runner.MoneyChanged();
            CareerMode.Save();
            string who = kind == JobKind.Courier ? "Çırak paketi götürdü" : kind == JobKind.Taxi ? "Rıza'nın oğlu direksiyona geçti" : "Dursun Reis senin yerine tuttu";
            return $"{Lang.T(who)}: {Interface.Cash(pay)}. {string.Format(Lang.T("Bugün {0} hakkın kaldı."), S.SkipsLeft)}";
        }

        // ---------- Paket servis ----------

        internal CourierJob Parcel { get; private set; }
        internal int Stop { get; private set; } = -1;      // -1: paket daha alınmadı
        internal float State { get; private set; }         // paketin sağlamlığı, 0–100
        internal float Left { get; private set; }          // kalan süre, saniye
        internal bool Late => Left <= 0;
        /// <summary>Kapıdaki panonun dizilişi: aynı kapıda hep aynı.</summary>
        internal int BellSeed => Mathf.RoundToInt(Parcel.Metres * 7) + Stop * 131;
        int miss, earned, tips;
        bool ringing, told;
        Vector3 stood;
        float step;
        Transform mark, box, pack;

        internal void Take(CourierJob job)
        {
            if (Parcel != null || OnShift) return;
            Parcel = job;
            (Stop, State, Left, miss, earned, tips, told, ringing) = (-1, 100, job.Seconds, 0, 0, 0, false, false);
            var from = RichCity.Spots[(int)job.Cargo.From];
            Aim(job.Cargo.Name, from.X, from.Z);
            // Alınacak paketler kapının önünde, halkanın içinde bekler.
            var at = new Vector3(from.X, Apartman.StreetY + .12f, from.Z);
            Mark(at, 0, true, $"Paketi al: {Lang.T(job.Cargo.Name)}", PickUp);
            runner.Ui.Toast($"İş senin: {Lang.T(job.Cargo.Name)}, {Lang.T(from.Name)} önünden alınacak.");
        }

        internal void Drop(string why = null)
        {
            if (Parcel == null) return;
            Parcel = null;
            ForgetGoal();
            Clear();
            if (why != null) runner.Ui.Toast(why);
        }

        void Clear()
        {
            foreach (var t in new[] { mark, box, pack }) if (t) Destroy(t.gameObject);
            mark = box = pack = null;
        }

        void PickUp()
        {
            if (Parcel == null || Stop >= 0) return;
            Stop = 0;
            ScreenSound.Play("adim", .6f);
            runner.Ui.Toast($"Paket sende. {Lang.T(Parcel.Cargo.Line)}");
            Next();
        }

        void Next()
        {
            miss = 0;
            var d = DoorAt(Parcel.Doors[Stop]);
            Aim(Parcel.Names[Stop], d.At.x, d.At.z);
            Mark(d.At, d.Yaw, false, "Zile bas", () => runner.Ui.BellPage(null));
        }

        // Yerdeki altın halka ve üstünde E çalışan görünmez kutu.
        void Mark(Vector3 at, float yaw, bool goods, string prompt, System.Action use)
        {
            if (mark) Destroy(mark.gameObject);
            mark = Root(ground, "İş yeri", at);
            mark.localRotation = Quaternion.Euler(0, yaw, 0);
            var path = new List<Vector3>();
            for (int i = 0; i < 32; i++) path.Add(new Vector3(Mathf.Cos(i * Mathf.PI / 16), 0, Mathf.Sin(i * Mathf.PI / 16)) * .72f);
            Put(mark, "Halka", Tube(path, .022f, 6, true), Paint(0xffb52a, true), new Vector3(0, .02f, 0));
            if (goods)
            {
                Carton(Root(mark, "Koli", new Vector3(.12f, .17f, .10f)), .46f, .34f, .40f);
                Carton(Root(mark, "Koli", new Vector3(-.22f, .12f, -.24f)), .34f, .24f, .30f);
                Carton(Root(mark, "Koli", new Vector3(.10f, .45f, .08f)), .30f, .22f, .26f);
            }
            foreach (var c in mark.GetComponentsInChildren<Collider>()) Destroy(c);
            // Kapıda kutu kapının üstünde, pakette yığının çevresindedir.
            var spot = Root(mark, "Etkileşim", goods ? new Vector3(0, .5f, 0) : new Vector3(0, 1.15f, -1.05f));
            var hit = spot.gameObject.AddComponent<BoxCollider>();
            hit.size = goods ? new Vector3(.95f, 1.1f, .95f) : new Vector3(1.9f, 2.3f, .5f);
            hit.isTrigger = true;
            var act = spot.gameObject.AddComponent<HouseInteractable>();
            act.Prompt = prompt;
            act.Available = () => !ringing;
            act.Use = use;
            StreetBuilder.SetLayer(mark, StreetBuilder.Outside);
        }

        // Koli: karton gövde, bant ve beyaz etiket.
        static void Carton(Transform p, float w, float h, float d)
        {
            Soft(p, default, new Vector3(w, h, d), .012f, Finish(0xb98a56, .12f), "Karton");
            Soft(p, default, new Vector3(w + .004f, h + .004f, .055f), .004f, Finish(0xd8c08a, .45f), "Bant");
            Soft(p, new Vector3(w * .24f, h * .12f, -d / 2 - .002f), new Vector3(w * .34f, h * .34f, .004f), .001f, Finish(0xf2f0e6, .2f), "Etiket");
            for (int i = 0; i < 3; i++) Box(p, new Vector3(w * .24f, h * (.20f - i * .07f), -d / 2 - .006f), new Vector3(w * .24f, h * .025f, .002f), 0x2a2c30);
        }

        void Carry(float dt, bool still)
        {
            var riding = CityRides.Riding;
            bool carrying = Stop >= 0;
            if (carrying && !still && !ringing)
            {
                Left -= dt;
                if (Late && !told)
                {
                    told = true;
                    runner.Ui.Toast("Süre doldu: yine de götür, ama bahşiş yok, ücretin üçte biri kesilir.");
                }
            }
            // Yayayken kucakta, araçta sırt çantasında ya da bagajda.
            bool foot = carrying && riding == null, back = carrying && riding != null && !CityRides.Current.Machine.Car;
            if (foot && !box)
            {
                box = Root(HouseMode.Eye.transform, "Kucaktaki paket");
                Carton(box, .36f, .24f, .28f);
                foreach (var c in box.GetComponentsInChildren<Collider>()) Destroy(c);
                StreetBuilder.SetLayer(box, StreetBuilder.Outside);
            }
            if (box)
            {
                bool seen = foot && !HouseHud.Paused && !runner.Busy;
                if (box.gameObject.activeSelf != seen) box.gameObject.SetActive(seen);
                var here = HouseMode.Walker.transform.position;
                step = Mathf.Lerp(step, (here - stood).magnitude / Mathf.Max(dt, .001f) / 3, Mathf.Min(1, dt * 6));
                stood = here;
                float sway = Mathf.Sin(Time.time * 7) * Mathf.Clamp01(step);
                box.localPosition = new Vector3(.012f * sway, -.42f + .012f * Mathf.Abs(sway), .60f);
                box.localRotation = Quaternion.Euler(-14, 3 * sway, 0);
            }
            if (back != pack) { if (pack) Destroy(pack.gameObject); pack = back ? Satchel() : null; }
            if (pack && CityRides.Current.Driver is { } who && who.Bone("Spine") is { } spine)
            {
                var turn = who.Frame.rotation * Quaternion.Euler(who.Bend, 0, 0);
                pack.SetPositionAndRotation(spine.position + turn * new Vector3(0, .24f, -.33f), turn);
            }
        }

        // Kurye çantası: kırmızı, yansıtıcı şeritli.
        Transform Satchel()
        {
            var g = Root(CityRides.Current.Machine.Root, "Kurye çantası");
            Soft(g, default, new Vector3(.40f, .42f, .34f), .03f, Finish(0xc8281e, .35f), "Çanta");
            Soft(g, new Vector3(0, .205f, 0), new Vector3(.41f, .03f, .35f), .012f, Finish(0x2a2c30, .3f), "Kapak");
            Soft(g, new Vector3(0, -.06f, 0), new Vector3(.408f, .05f, .348f), .010f, Finish(0xe8ecec, .8f), "Şerit");
            StreetKit.Sign(g, "PAKET", new Vector3(0, .06f, -.178f), .12f, Color.white, 0);
            foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c);
            StreetBuilder.SetLayer(g, StreetBuilder.Outside);
            return g;
        }

        void Bumped(float speed)
        {
            if (Parcel != null && Stop >= 0)
            {
                float hurt = Parcel.Shake(speed);
                if (hurt > .5f)
                {
                    State = Mathf.Max(0, State - hurt);
                    if (State < 15) runner.Ui.Toast($"{Lang.T(Parcel.Cargo.Name)} paramparça. Götürsen de para etmez.");
                }
            }
            if (Fare != null && phase == Phase.Drive) Fare.Bump(speed);
        }

        // ---------- Kapıda ----------

        static readonly string[] grumbles =
        {
            "“Yanlış zil! Bebek yeni uyumuştu.”", "“O üst katta oturur, ben değilim.”", "“Kargo mu? Ben bir şey ısmarlamadım.”", "“Zile basıp kaçan sen misin?”", "“Bir daha basarsan aşağı inerim.”"
        };
        static readonly string[] thanks =
        {
            "“Eline sağlık, tam vaktinde.”", "“Oh be, gözüm yoldaydı.”", "“Sağ ol evladım, bir çay içer misin?”", "“Mahallenin en hızlı kuryesi sensin.”", "“Buyur, üstü kalsın.”"
        };
        static readonly string[] sour = { "“Nerede kaldın? Ağaç olduk.”", "“Bunun içi şangırdıyor.”", "“Al paranı, bir daha seni göndermesinler.”" };

        /// <summary>Zil panosunda bir ada basıldı.</summary>
        internal void Ring(string name)
        {
            if (Parcel == null || ringing) return;
            if (name != Parcel.Names[Stop])
            {
                miss++;
                ScreenSound.Play("hata", .5f);
                runner.Ui.BellPage(grumbles[Random.Range(0, grumbles.Length)]);
                return;
            }
            runner.Ui.CloseCareerPage();
            StartCoroutine(Hand());
        }

        IEnumerator Hand()
        {
            ringing = true;
            var d = DoorAt(Parcel.Doors[Stop]);
            var post = Root(ground, "Kapıdaki", d.Wall);
            post.localRotation = Quaternion.Euler(0, d.Yaw, 0);
            var voice = KiraathanePeople.Source(post.gameObject, 25);
            voice.PlayOneShot(CitySounds.Doorbell, .8f * KiraathanePeople.Volume);
            runner.Ui.Toast("“Kim o?”   “Kargo!”");
            yield return new WaitForSeconds(1.5f);
            HouseSounds.Play(voice, HouseSounds.Cue.Creak, .5f);
            var hall = Ajar(post);
            var who = Resident(post, Stop + Parcel.Metres.GetHashCode());
            if (who != null) who.Frame.localPosition = new Vector3(0, .24f, .16f);
            for (float t = 0; t < .7f; t += Time.deltaTime)
            {
                if (who != null) { who.Frame.localPosition = new Vector3(0, .24f, Mathf.Lerp(.16f, .42f, t / .7f)); Face(who); who.Tick(Time.deltaTime, .4f); }
                yield return null;
            }
            if (Parcel == null) { Destroy(post.gameObject); ringing = false; yield break; }
            bool late = Late;
            int share = PayOf(Parcel) / Parcel.Doors.Length;
            var (pay, tip) = CourierJob.Settle(share, State, late, miss);
            bool last = Stop == Parcel.Doors.Length - 1, happy = pay > 0 && !late && State >= 80 && miss == 0;
            string rank = S.EarnJob(JobKind.Courier, pay + tip, last ? 1 : 0);
            earned += pay;
            tips += tip;
            runner.MoneyChanged();
            CareerMode.Save();
            ScreenSound.Play(pay > 0 ? "para" : "kaybet", .7f);
            string line = happy ? thanks[Random.Range(0, thanks.Length)] : State < 50 ? sour[1] : late ? sour[0] : pay == 0 ? sour[2] : thanks[Random.Range(0, 3)];
            runner.Ui.Toast(pay == 0 ? $"{Lang.T(line)}   Para yok." : tip > 0 ? $"{Lang.T(line)}   {Interface.Cash(pay)}, bahşiş {Interface.Cash(tip)}" : $"{Lang.T(line)}   {Interface.Cash(pay)}");
            if (who != null) (who.Talking, who.Mood) = (true, happy ? 1 : pay == 0 ? -1 : .2f);
            if (last)
            {
                Parcel = null;
                ForgetGoal();
                Clear();
                Result("Paket teslim", line, earned, tips, happy ? 5 : pay == 0 ? 1 : late ? 2 : 4, rank);
            }
            else { Stop++; Next(); }
            ringing = false;
            for (float t = 0; t < 3.2f; t += Time.deltaTime)
            {
                if (who != null)
                {
                    if (t > 1.8f) who.Talking = false;
                    if (t > 2.6f) who.Frame.localPosition = new Vector3(0, .24f, Mathf.Lerp(.42f, .10f, (t - 2.6f) / .6f));
                    Face(who);
                    who.Tick(Time.deltaTime, t > 2.6f ? .4f : 0);
                }
                yield return null;
            }
            HouseSounds.Play(voice, HouseSounds.Cue.Creak, .4f);
            who?.Free();
            Destroy(hall.gameObject);
            Destroy(post.gameObject, 1.5f);
        }

        // Açılan kapı: kanadın yerinde loş bir antre, ucunda yanan lamba; kanadın kenarı yana yaslanmış görünür.
        static Transform Ajar(Transform post)
        {
            var g = Root(post, "Antre");
            Box(g, new Vector3(0, 1.18f, .082f), new Vector3(.90f, 1.88f, .008f), 0x231811);
            Box(g, new Vector3(0, .34f, .088f), new Vector3(.90f, .20f, .006f), 0x4a3222);
            Box(g, new Vector3(-.16f, 1.72f, .088f), new Vector3(.12f, .15f, .006f), 0xffcf8a, true);
            Box(g, new Vector3(-.16f, .90f, .088f), new Vector3(.26f, .92f, .006f), 0x3a281b);
            Box(g, new Vector3(.41f, 1.18f, .10f), new Vector3(.07f, 1.88f, .05f), 0x5b3a24);
            foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c);
            StreetBuilder.SetLayer(g, StreetBuilder.Outside);
            return g;
        }

        static void Face(Folk f) => f.Look = HouseMode.Eye.transform.position;

        internal static Folk Resident(Transform p, int seed)
        {
            int n = Mathf.Abs(seed), style = n % 8, look = Cosmetics.Set(0, Cosmetics.Slot.Outfit, n / 8 % 5);
            if (n % 5 < 2) look = Cosmetics.Set(look, Cosmetics.Slot.Hair, 1 + n % 4);
            var f = Folk.Create(p, style, look, n % 97);
            if (f == null) return null;
            foreach (var c in f.Frame.GetComponentsInChildren<Collider>(true)) Destroy(c);
            StreetBuilder.SetLayer(f.Frame, StreetBuilder.Outside);
            return f;
        }

        // ---------- Her karede ----------

        void Update()
        {
            if (CareerMode.AtTable || !HouseMode.Walker) return;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            bool still = HouseHud.Paused || runner.Busy;
            if (Parcel != null) Carry(dt, still);
            if (OnShift) Cab(dt, still);
            KeepGoal();
            // Nezarete düşen ya da bayılan işi de kaybeder.
            if (!RichCity.Joined(S.Place) || !S.Running) { Drop(); if (OnShift) EndShift(true); }
        }
    }
}
