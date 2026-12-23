using System.Collections.Generic;
using UnityEngine;
using Okey.Core;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Çiçek Kıraathanesi'nin müdavimleri: okey masasında üç, tavla başında iki kişi; ocakta çaycı Cemal Dayı.
    // Müşteriler masanın altına bağlıdır: oyuncu oraya oturunca masayla birlikte kalkarlar.
    internal static class KiraathanePeople
    {
        // (masa: Kiraathane.Tables sırası, sandalye, karakter: CharacterSetup.Styles sırası, kıyafet rengi)
        static readonly (int table, int chair, int style, int outfit)[] Regulars =
        {
            (1, 0, 1, 0), // Emekli
            (1, 2, 7, 1), // Delikanlı
            (1, 3, 6, 2), // Muhtar
            (4, 0, 5, 5), // Bakkal
            (4, 1, 4, 0), // Hoca
        };

        internal static void Build(Transform live, HouseLayout d)
        {
            var guests = new List<Patron>();
            foreach (var (table, chair, style, outfit) in Regulars)
            {
                var t = d.TeaTables[table];
                var guest = Seat(t, chair, style, outfit, table, guests.Count, Kiraathane.Tables[table].game == RoomRules.Okey);
                if (guest) guests.Add(guest);
            }
            var cemal = new CemalBody(live, TeaMan.Stove, 90, 1);
            d.TeaMan = cemal.Frame.gameObject.AddComponent<TeaMan>();
            d.TeaMan.Init(cemal, guests);
        }

        /// <summary>Masanın verilen sandalyesine bir müşteri oturtur.</summary>
        internal static Patron Seat(Transform table, int chair, int style, int outfit, int tableIndex, int index, bool okey, int look = -1)
        {
            Transform at = null;
            int n = 0;
            foreach (Transform c in table)
                if (c.name == "Sandalye" && n++ == chair) { at = c; break; }
            if (!at) return null;
            // Oturan figürün kökü masanın içindedir; kalçası sandalyenin üstüne gelir.
            var seat = Root(table, "Müşteri", at.localPosition + at.localRotation * new Vector3(0, 0, SeatedFigure.HipDepth - .05f));
            seat.localRotation = at.localRotation;
            if (look < 0) look = Cosmetics.Set(0, Cosmetics.Slot.Outfit, outfit);
            var figure = SeatedFigure.Create(seat, style, false, 1, look);
            if (figure == null) { Object.Destroy(seat.gameObject); return null; }
            figure.Dress(look);
            var guest = seat.gameObject.AddComponent<Patron>();
            guest.Init(figure, tableIndex, index, okey);
            return guest;
        }

        // Kıraathane sesleri: ayarlardan kapatılabilir; oyuncu okey dışında bir masadayken susar.
        internal static bool Quiet
        {
            get
            {
                var app = Bootstrap.Current;
                if (!app || app.settings != null && !app.settings.randomAmbientSfx) return true;
                return CareerMode.AtTable && app.View?.game != RoomRules.Okey;
            }
        }

        internal static AudioSource Source(GameObject at, float range)
        {
            var s = at.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 1;
            s.minDistance = .6f;
            s.maxDistance = range;
            s.rolloffMode = AudioRolloffMode.Linear;
            return s;
        }

        // Oyuncu uzaktayken (evde, sokağın başında) ne çizilirler ne de hareket ederler.
        internal static bool Near(Vector3 local, Component who, ref bool shown)
        {
            bool near = local.sqrMagnitude < 34 * 34;
            if (near != shown)
            {
                shown = near;
                foreach (var r in who.GetComponentsInChildren<Renderer>(true)) r.enabled = near;
            }
            return near;
        }

        internal static float Volume => Bootstrap.Current?.settings != null ? Mathf.Clamp01(Bootstrap.Current.settings.sfxVolume) : 1;
    }

    // Masada oturan müşteri: oynar, çayını yudumlar, konuşurken elini sallar, yanına gelene bakar.
    // Koordinatlar oturma yerinin yerelindedir (+Z masaya doğru); masanın kenarı z = Edge.
    internal sealed class Patron : MonoBehaviour
    {
        const float Top = .768f, Edge = -SeatedFigure.HipDepth + .05f + .32f;
        static readonly Vector3 RightRest = new(.25f, Top + .06f, Edge + .07f), LeftRest = new(-.24f, Top + .06f, Edge + .07f);
        static readonly Vector3 GlassRest = new(-.37f, Top + .047f, Edge + .1f);

        SeatedFigure figure;
        System.Random rng;
        AudioSource sfx;
        NpcChatter chatter;
        AudioSource voice;
        Transform glass, tea;
        bool okey, shown = true;
        float nextLook, nextMove, moveUntil, gestureUntil, sipAt = -10, level = 1;
        Vector2 look = new(0, -24), lookTarget = new(0, -24);
        Vector3 right = RightRest, rightTarget = RightRest;

        internal int Table { get; private set; }
        internal void Dress(int look) => figure.Dress(look);
        internal bool Drinking => Time.time < sipAt + 4.3f;
        internal float SipAge => Time.time - sipAt;

        internal void Init(SeatedFigure seated, int table, int index, bool playsOkey)
        {
            figure = seated;
            Table = table;
            okey = playsOkey;
            rng = new System.Random(index * 7919 + 1923);
            level = R(.4f, 1);
            nextLook = Time.time + R(.3f, 2);
            nextMove = Time.time + R(.5f, 5);
            sfx = KiraathanePeople.Source(gameObject, 7);
            // Çay tabağı ve ince belli bardak.
            Disc(transform, new(GlassRest.x, Top + .004f, GlassRest.z), .09f, .007f, 0xeeeeee);
            glass = Root(transform, "Çay bardağı", GlassRest);
            Disc(glass, new(0, .03f, 0), .046f, .02f, 0xd6dcd8);
            Disc(glass, new(0, -.037f, 0), .04f, .006f, 0xd6dcd8);
            tea = Disc(glass, new(0, -.008f, 0), .043f, .056f, 0x8a2a10);
            Pour(level);
            // Her masada tek sohbet kaynağı.
            if (!transform.parent.GetComponentInChildren<NpcChatter>(true))
            {
                var center = Root(transform.parent, "Sohbet", Vector3.up * 1.2f);
                chatter = center.gameObject.AddComponent<NpcChatter>();
                chatter.Init(index + 40);
                voice = center.GetComponent<AudioSource>();
            }
        }

        // Boş bardak cam rengine döner; doluyken çay yüksekliği içildikçe azalır.
        void Pour(float amount)
        {
            level = Mathf.Clamp01(amount);
            tea.gameObject.SetActive(level > .05f);
            tea.localScale = new Vector3(tea.localScale.x, TeaHeight * Mathf.Max(.05f, level), tea.localScale.z);
            tea.localPosition = new Vector3(0, -.036f + .028f * level, 0);
        }

        float teaHeight;
        float TeaHeight => teaHeight > 0 ? teaHeight : teaHeight = tea.localScale.y;

        internal void Refill() => Pour(1);

        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        void Update()
        {
            if (figure == null) return;
            var eye = HouseMode.Eye;
            if (!eye) return;
            var visitor = transform.InverseTransformPoint(eye.transform.position);
            if (!KiraathanePeople.Near(visitor, this, ref shown)) return;
            float now = Time.time;
            if (voice) voice.mute = KiraathanePeople.Quiet;
            Think(now, visitor);

            float t = 1 - Mathf.Exp(-Time.deltaTime * 5);
            look = Vector2.Lerp(look, lookTarget, 1 - Mathf.Exp(-Time.deltaTime * 3.2f));
            var reach = rightTarget;
            if (now < gestureUntil) reach += new Vector3(.03f * Mathf.Sin(now * 5.1f), .035f * Mathf.Sin(now * 6.7f), .02f * Mathf.Sin(now * 4.3f));
            right = Vector3.Lerp(right, reach, t);
            figure.Pose(look, t);
            figure.MoveRight(right, 1);
            figure.PoseRightFingers(now < moveUntil && now >= gestureUntil ? HandPose.TileGrip : HandPose.Relaxed, t);
            Sip(now - sipAt, t);
        }

        void Think(float now, Vector3 visitor)
        {
            if (Drinking)
            {
                lookTarget = new Vector2(0, -8);
                return;
            }
            if (now >= nextLook)
            {
                var to = visitor - new Vector3(0, 1.25f, -SeatedFigure.HipDepth);
                float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, flat = new Vector2(to.x, to.z).magnitude;
                double roll = rng.NextDouble();
                if (flat < 2.6f && Mathf.Abs(yaw) < 80 && roll < .6) // yanına gelene bakar
                    lookTarget = new Vector2(yaw, Mathf.Atan2(to.y, flat) * Mathf.Rad2Deg);
                else if (roll < .75) lookTarget = new Vector2(R(-12, 12), R(-36, -26));
                else lookTarget = new Vector2(okey ? R(-48, 48) : R(-10, 10), R(-9, -2)); // karşısındakilere
                nextLook = now + R(1.2f, 4);
            }
            if (now >= nextMove)
            {
                double roll = rng.NextDouble();
                if (roll < .5)
                {
                    // Ortaya taş atar ya da pul sürer.
                    rightTarget = new Vector3(R(-.08f, .12f), Top + .055f, Edge + R(.24f, .3f));
                    lookTarget = new Vector2(R(-6, 6), -36);
                    moveUntil = now + R(.8f, 1.3f);
                    Invoke(nameof(Tap), .42f);
                }
                else if (roll < .75)
                {
                    // Konuşurken elini kaldırır.
                    rightTarget = new Vector3(.23f, 1.02f, Edge + .03f);
                    lookTarget = new Vector2(okey ? R(-45, 45) : 0, -5);
                    gestureUntil = moveUntil = now + R(1.4f, 2.6f);
                }
                else if (level > .05f) sipAt = now;
                nextMove = now + R(4.5f, 10);
            }
            if (now >= moveUntil) rightTarget = RightRest;
        }

        // Yudum: sol el bardağı tutar, ağza götürür, yerine bırakır.
        void Sip(float s, float t)
        {
            static float Ramp(float s, float a, float b) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, s));
            float hold = Ramp(s, 0, .6f) * (1 - Ramp(s, 3.6f, 4.2f)), lift = Ramp(s, .7f, 1.6f) * (1 - Ramp(s, 2.6f, 3.5f));
            var tilt = Quaternion.Slerp(Quaternion.identity, figure.Gaze * Quaternion.Euler(-46, 0, 0), lift);
            var rim = figure.Mouth - tilt * new Vector3(0, .045f, -.028f);
            glass.localPosition = Vector3.Lerp(GlassRest, rim, lift);
            glass.localRotation = tilt;
            var grip = glass.localPosition - Vector3.Lerp(new(.028f, .004f, .024f), new(.024f, .010f, .016f), lift);
            figure.MoveLeft(Vector3.Lerp(LeftRest, grip, hold), 1, 34 * hold, 6 * hold);
            figure.PoseLeftFingers(hold > .5f ? HandPose.TeaGrip : HandPose.Relaxed, t);
            if (s > 2.4f && s < 4 && !sipped) { sipped = true; Pour(level - .26f); }
            if (s > 4.2f || s < .5f) sipped = false;
        }
        bool sipped;

        void Tap()
        {
            if (KiraathanePeople.Quiet) return;
            var clip = SoundBank.Pick("Sounds/Tiles", "tas_");
            if (!clip) return;
            sfx.pitch = okey ? R(.92f, 1.08f) : R(.72f, .82f); // tavla pulu daha tok
            sfx.PlayOneShot(clip, (okey ? .34f : .24f) * KiraathanePeople.Volume);
        }

        void OnDisable() => CancelInvoke();
    }

    // Çiçek Kıraathanesi'nde Cemal Dayı: ocakta çay demler, bardak yıkar, sırayla masalara çay götürür.
    // Bütün noktalar kıraathanenin yerelindedir. Oyun masası yolunu kapatırsa ocakta kalır.
    internal sealed class TeaMan : MonoBehaviour
    {
        internal static readonly Vector3 Stove = new(6.05f, 0, 2.55f);
        static readonly Vector3 Sink = new(6.05f, 0, .55f), Counter = new(6.9f, 0, 0);
        static readonly Dictionary<int, Vector3[]> Routes = new()
        {
            [1] = new Vector3[] { new(5.2f, 0, .95f), new(3.2f, 0, .95f), new(-.4f, 0, 1.02f), new(-1.42f, 0, 2.05f) },
            [4] = new Vector3[] { new(5.2f, 0, .95f), new(3.2f, 0, .95f), new(2.62f, 0, -.35f) },
        };
        const float ServeTime = 2.6f;

        internal enum Job { Hearth, Going, Serving, Returning }
        internal Job Doing { get; private set; }
        internal int Served { get; private set; }

        CemalBody body;
        List<Patron> guests;
        AudioSource sfx;
        AudioClip clink;
        readonly List<Vector3> path = new();
        int step, table = -1, turn;
        float timer, chore;
        bool atSink, free = true, poured, shown = true;

        internal void Init(CemalBody cemal, List<Patron> patrons)
        {
            body = cemal;
            guests = patrons;
            sfx = KiraathanePeople.Source(gameObject, 8);
            var hit = gameObject.AddComponent<CapsuleCollider>();
            hit.center = new Vector3(0, .9f, 0);
            hit.height = 1.8f;
            hit.radius = .25f;
            body.ShowTea(false);
            timer = 7;
        }

        float attendUntil;
        /// <summary>Oyuncu konuşuyor: durup yüzünü ona döner.</summary>
        internal void Attend(float seconds) => attendUntil = Time.time + seconds;

        // Oyuncu masaya oturunca ocağa döner. Koridoru kapatan masalarda (2, 4, 5) ocaktan ayrılmaz.
        internal void TableTaken(int seated)
        {
            free = seated is not (2 or 4 or 5);
            body.Frame.localPosition = Stove;
            body.Frame.localRotation = Quaternion.Euler(0, 90, 0);
            body.ShowTea(false);
            body.DropTray();
            path.Clear();
            step = 0;
            atSink = false;
            Doing = Job.Hearth;
            timer = 9;
        }

        void Update()
        {
            var eye = HouseMode.Eye;
            if (body == null || !eye) return;
            var player = transform.parent.InverseTransformPoint(eye.transform.position);
            if (!KiraathanePeople.Near(player, this, ref shown)) return;
            float dt = Time.deltaTime;
            if (Time.time < attendUntil && !CareerMode.AtTable)
            {
                body.TurnTo(new Vector3(player.x, 0, player.z), dt);
                body.Idle(dt);
                return;
            }
            if (step < path.Count && InTheWay(player))
            {
                body.Idle(dt);
                return;
            }
            switch (Doing)
            {
                case Job.Hearth:
                    timer -= dt;
                    if (!body.Walk(path, ref step, dt)) break;
                    body.TurnTo(new Vector3(Counter.x, 0, transform.localPosition.z), dt);
                    body.Serve(dt, .45f + .4f * Mathf.Sin(Time.time * 1.7f)); // demliği tutar, bardak çalkalar
                    chore -= dt;
                    if (timer <= 0 && free && Next()) Leave();
                    else if (chore <= 0)
                    {
                        chore = Random.Range(6f, 11f);
                        atSink = !atSink;
                        Go(atSink ? Sink : Stove);
                    }
                    break;
                case Job.Going:
                    if (!body.Walk(path, ref step, dt)) break;
                    Doing = Job.Serving;
                    timer = ServeTime;
                    poured = false;
                    break;
                case Job.Serving:
                    timer -= dt;
                    var at = Kiraathane.Tables[table].at;
                    body.TurnTo(new Vector3(at.x, 0, at.y), dt * 1.4f);
                    body.Serve(dt, Mathf.Sin(Mathf.Clamp01(1 - timer / ServeTime) * Mathf.PI));
                    if (!poured && timer < ServeTime * .52f)
                    {
                        poured = true;
                        Served++;
                        body.ShowTea(false);
                        foreach (var g in guests) if (g.Table == table && !g.Drinking) g.Refill();
                        if (!KiraathanePeople.Quiet)
                            sfx.PlayOneShot(SoundBank.Pick("Sounds/Ambience", "cay_") ?? (clink ??= CemalDayiNpc.BuildClinkClip()), .3f * KiraathanePeople.Volume);
                    }
                    if (timer > 0) break;
                    Doing = Job.Returning;
                    var back = Routes[table];
                    path.Clear();
                    step = 0;
                    for (int i = back.Length - 2; i >= 0; i--) path.Add(back[i]);
                    path.Add(Stove);
                    break;
                case Job.Returning:
                    if (!body.Walk(path, ref step, dt)) break;
                    Doing = Job.Hearth;
                    body.DropTray();
                    atSink = false;
                    timer = Random.Range(14f, 26f);
                    chore = Random.Range(5f, 9f);
                    break;
            }
        }

        // Sıradaki, içinde müşteri oturan masa.
        bool Next()
        {
            for (int i = 0; i < guests.Count; i++)
            {
                var g = guests[turn++ % guests.Count];
                if (g.Table == table && i < guests.Count - 1 || !g.isActiveAndEnabled) continue;
                table = g.Table;
                return true;
            }
            return false;
        }

        void Leave()
        {
            body.ShowTea(true);
            Doing = Job.Going;
            path.Clear();
            path.AddRange(Routes[table]);
            step = 0;
        }

        void Go(Vector3 to)
        {
            path.Clear();
            path.Add(to);
            step = 0;
        }

        // Önünde oyuncu varsa durup bekler.
        bool InTheWay(Vector3 player)
        {
            if (CareerMode.AtTable) return false;
            var to = player - transform.localPosition;
            to.y = 0;
            var way = path[step] - transform.localPosition;
            way.y = 0;
            return to.magnitude < .85f && Vector3.Dot(to.normalized, way.normalized) > .15f;
        }
    }
}
