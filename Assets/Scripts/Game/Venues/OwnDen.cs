using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Kahvehanenin gizli katı: masalara oturan kumarbazlar, krupiyeler, kapıdaki gözcü, masaları okey masasına
    // çeviren kol ve polis baskını. Kararlar Venue'dedir; burası onu görünür kılar.
    internal sealed class OwnDen : MonoBehaviour
    {
        static Vector3 P(float x, float y, float z) => new(x, y, z);
        const float Deep = OwnShop.Under;

        sealed class Chair
        {
            public DecorBody Table;
            public Transform Mark;
            public Folk Folk;               // null: boş
            public Transform Chips;
            public float NextLook, NextMove;
        }
        sealed class Cop { public Folk Folk; public List<Vector3> Path; public int Step; public float Speed, Yaw, Pace; public bool Going; }

        OwnShop shop;
        CareerRunner runner;
        Venue V => shop.V;
        readonly List<Chair> chairs = new();                       // oyuncular, dolma sırasıyla
        readonly List<(DecorBody table, Folk folk)> dealers = new();
        readonly List<(DecorBody table, Transform cover)> covers = new();
        readonly List<Cop> police = new();
        System.Random rng;
        Folk lookout;
        string lookoutName;
        Transform live, lever, beacon;
        Light red;
        AudioSource siren, hum;
        float nextStep, downSince, hide;                           // hide: 0 kumar, 1 okey masası
        int guests, tables;
        bool down;
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        internal static OwnDen Begin(OwnShop shop, CareerRunner runner)
        {
            var d = shop.gameObject.AddComponent<OwnDen>();
            d.shop = shop;
            d.runner = runner;
            d.rng = new System.Random(77);
            d.live = Root(shop.transform, "Gizli kat hayatı");
            d.siren = KiraathanePeople.Source(Root(d.live, "Siren", P(6, 2, 14)).gameObject, 60);
            d.siren.loop = true;
            d.hum = KiraathanePeople.Source(Root(d.live, "Uğultu", P(0, Deep + 1.6f, -6)).gameObject, 12);
            d.hum.loop = true;
            d.Arrange();
            return d;
        }

        /// <summary>Eşya değişti ya da dükkân yeniden kuruldu: sandalyeler ve örtüler baştan çıkarılır.</summary>
        // Rulet masasının sayı tabelası da ortada kalmaz.
        static void Board(DecorBody b, bool on) { if (b.transform.Find("Masa/SayıTabelası") is { } t) t.gameObject.SetActive(on); }

        internal void Arrange()
        {
            Empty();
            foreach (var (_, c) in covers) if (c) Destroy(c.gameObject);
            covers.Clear();
            chairs.Clear();
            var gamble = new List<DecorBody>();
            foreach (var b in shop.Bodies) if (DecorShop.IsGamble(b.Item.id)) gamble.Add(b);
            // Önce her masaya ikişer kişi, sonra kalanlar: masalar dengeli dolsun.
            foreach (var order in new[] { new[] { 1, 2 }, new[] { 0, 3 } })
                foreach (var b in gamble) foreach (int i in order) if (i < b.Chairs.Count) chairs.Add(new Chair { Table = b, Mark = b.Chairs[i] });
            foreach (var b in gamble) covers.Add((b, DecorKit.OkeyCover(live, b)));
            hide = V.D.denHidden ? 1 : 0;
            foreach (var b in gamble) Board(b, hide < .5f);
            Flip();
            Lever();
        }

        // Merdivenin ağzındaki pirinç kol: masaları çevirir.
        void Lever()
        {
            if (lever) Destroy(lever.gameObject);
            if (beacon) Destroy(beacon.gameObject);
            if (!shop.Den) return;
            lever = HouseRoom.Group(live, "Masa kolu", P(-6.25f, Deep + 1.42f, -1.62f), 90);
            Soft(lever, P(0, 0, .015f), P(.16f, .36f, .03f), .01f, Finish(0x2a180e, .6f));
            Soft(lever, P(0, 0, .032f), P(.12f, .32f, .012f), .005f, Brass);
            Soft(lever, P(0, 0, .042f), P(.022f, .22f, .012f), .004f, Finish(0x101010, .3f));
            var arm = Root(lever, "Kol", P(0, 0, .04f));
            Put(arm, "Çubuk", Tube(new[] { P(0, 0, 0), P(0, 0, .13f) }, .010f, 8), Brass);
            Ball(arm, P(0, 0, .15f), Vector3.one * .05f, 0xa01820);
            StreetKit.Sign(lever, "MASALAR", P(0, .215f, .02f), .032f, new Color(1, .84f, .5f), 180);
            var box = lever.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = P(0, 0, .09f);
            box.size = P(.30f, .5f, .22f);
            var act = lever.gameObject.AddComponent<HouseInteractable>();
            act.DynamicPrompt = () => V.D.denHidden ? "Kumar masalarını geri çevir" : "Masaları gizle";
            act.Blocked = () => V.DenTables == 0 ? "Burada kumar masası yok" : V.Raided ? "Polis içeride" : null;
            act.Hold = () => .7f;
            act.Use = () => { if (V.HideDen(!V.D.denHidden)) runner.Ui.Toast(V.D.denHidden ? "Masalar çevrildi. Aşağıda okey oynanıyor." : "Masalar yine kumar masası."); };
            beacon = Root(live, "İkaz", P(-6.2f, Deep + 2.45f, -1.0f));
            Ball(beacon, Vector3.zero, P(.09f, .12f, .12f), 0xd81a1a, true);
            red = HouseRoom.Lamp(beacon, P(.35f, -.1f, 0), 0, new Color(1, .12f, .08f), 8);
            beacon.gameObject.SetActive(false);
        }

        void OnDisable() { if (shop) Empty(); }

        void Empty()
        {
            foreach (var c in chairs) Clear(c);
            foreach (var (_, f) in dealers) f.Free();
            dealers.Clear();
            foreach (var c in police) c.Folk.Free();
            police.Clear();
            lookout?.Free();
            lookout = null;
            down = false;
        }

        static void Clear(Chair c)
        {
            c.Folk?.Free();
            c.Folk = null;
            if (c.Chips) Destroy(c.Chips.gameObject);
        }

        // ---------- Kare kare ----------

        void Update()
        {
            var cam = HouseMode.Eye;
            if (!cam || !shop) return;
            var eye = shop.transform.InverseTransformPoint(cam.transform.position);
            bool close = Mathf.Abs(eye.x) < 40 && Mathf.Abs(eye.z) < 60;
            if (close && !HouseHud.Frozen) Watch(eye);
            else if (!close && lookout != null) Empty();
            if (!shop.Den) return;
            Alarm(eye);
            if (HouseHud.Frozen) return;
            Flip();
            // Kitaplık açılınca ya da merdivende aşağısı dolmaya başlar.
            bool near = V.Present && (eye.y < -.2f || shop.Bookcase && shop.Bookcase.Open);
            if (near != down)
            {
                down = near;
                downSince = Time.time;
                if (!down) { foreach (var c in chairs) Clear(c); foreach (var (_, f) in dealers) f.Free(); dealers.Clear(); }
            }
            Police(eye);
            float buzz = down && guests > 0 && !KiraathanePeople.Quiet ? Mathf.Clamp01(guests / 14f) * .30f * KiraathanePeople.Volume : 0;
            if (buzz > 0 && !hum.isPlaying) { hum.clip = Resources.Load<AudioClip>("Sounds/Ambience/kalabalik_dongu"); hum.volume = 0; hum.Play(); }
            hum.volume = Mathf.MoveTowards(hum.volume, buzz, Time.deltaTime * .25f);
            if (hum.volume <= 0 && buzz <= 0 && hum.isPlaying) hum.Stop();
            if (!down) return;
            // Masalar çevrilince oyuncular okey oynuyormuş gibi oturmaya devam eder.
            if (!V.D.denHidden && !V.Raided) { guests = V.DenRuns ? Mathf.Min(V.DenGuests, chairs.Count) : 0; tables = V.DenRuns ? V.DenServed : 0; }
            Fill(cam);
            float dt = Time.deltaTime;
            foreach (var c in chairs) if (c.Folk != null) Play(c, eye, dt);
            for (int i = 0; i < dealers.Count; i++)
            {
                var (table, f) = dealers[i];
                bool cards = hide < .5f;
                f.Hands = cards ? FolkHands.Work : FolkHands.Fold;
                f.Bend = cards ? 6 : 0;
                f.Look = (cam.transform.position - f.Frame.position).sqrMagnitude < 5 ? cam.transform.position : table.transform.TransformPoint(P(Mathf.Sin(Time.time * .4f + i * 2) * .8f, .8f, -.7f));
                f.Talking = cards && (int)(Time.time * .4f + i * 3) % 5 == 0;
                f.Tick(dt, 0);
            }
        }

        // Kareye en çok iki kişi: merdiven inilirken kurulur, göz önünde kimse belirmez.
        void Fill(Camera cam)
        {
            if (Time.time < nextStep) return;
            bool fresh = Time.time < downSince + 5;
            nextStep = Time.time + (fresh ? 0 : 1.5f);
            bool Seen(Vector3 at) => !fresh && Vector3.Angle(cam.transform.forward, at - cam.transform.position) < 62;
            int done = 0;
            // Krupiyeler: ilk masaların arkasında ayakta.
            var staffed = new List<DecorBody>();
            foreach (var (b, _) in covers) if (staffed.Count < tables) staffed.Add(b);
            for (int i = dealers.Count - 1; i >= 0; i--)
                if (!staffed.Contains(dealers[i].table) && !Seen(dealers[i].folk.Frame.position)) { dealers[i].folk.Free(); dealers.RemoveAt(i); }
            foreach (var b in staffed)
            {
                if (done > 1 || dealers.Exists(d => d.table == b)) continue;
                var spot = b.transform.Find("Krupiye yeri");
                if (!spot || Seen(spot.position)) continue;
                int n = dealers.Count;
                var f = Folk.Create(live, new[] { 7, 2, 3, 0, 5, 1 }[n % 6], Cosmetics.Set(Cosmetics.Set(0, Cosmetics.Slot.Outfit, Cosmetics.BlackSuit), Cosmetics.Slot.Hair, n % 6 == 1 ? 3 : 0), 40 + n);
                if (f == null) return;
                f.Frame.SetPositionAndRotation(spot.position, spot.rotation);
                f.Hands = FolkHands.Work;
                for (int i = 0; i < 6; i++) f.Tick(.1f, 0);
                dealers.Add((b, f));
                done++;
            }
            int want = guests;
            for (int i = 0; i < chairs.Count && done < 2; i++)
            {
                var c = chairs[i];
                bool sits = i < want && c.Table && staffed.Contains(c.Table);
                if (sits == (c.Folk != null) || Seen(c.Mark.position)) continue;
                if (!sits) { Clear(c); continue; }
                int style = new[] { 0, 1, 7, 3, 4, 6, 5, 2 }[(i * 5 + (int)(V.D.clock / 1440)) % 8];
                int look = Cosmetics.Set(0, Cosmetics.Slot.Outfit, i % 3 == 0 ? Cosmetics.BlackSuit : (i * 7 + 2) % 6);
                if (style == 2) look = Cosmetics.Set(look, Cosmetics.Slot.Hair, 1 + i % 5);
                c.Folk = Folk.Create(live, style, look, i * 31 + 5);
                if (c.Folk == null) return;
                c.Folk.Frame.SetPositionAndRotation(c.Mark.position, c.Mark.rotation);
                c.Folk.Sitting = true;
                c.Folk.Hands = FolkHands.Table;
                for (int k = 0; k < 12; k++) c.Folk.Tick(.1f, 0);
                c.Chips = Root(c.Mark, "Fişler");
                c.Chips.localPosition = P(0, .772f, .52f);
                for (int s = 0; s < 3; s++)
                    for (int k = 0, high = 2 + rng.Next(8); k < high; k++) HouseArt.Put(c.Chips, HouseArt.Plain, HouseArt.Tone(HouseArt.Plain, s + i), P(-.06f + s * .06f, .003f + k * .006f, s % 2 * .04f), .050f, .0058f, k * 37 % 360);
                Weld(c.Chips, 0);
                done++;
            }
        }

        void Play(Chair c, Vector3 eye, float dt)
        {
            var f = c.Folk;
            float now = Time.time;
            if (c.Chips && c.Chips.gameObject.activeSelf != hide < .5f) c.Chips.gameObject.SetActive(hide < .5f);
            if (now > c.NextLook)
            {
                c.NextLook = now + R(1.2f, 4);
                double roll = rng.NextDouble();
                var cam = HouseMode.Eye.transform.position;
                f.Look = (cam - f.Frame.position).sqrMagnitude < 7 && roll < .4 ? cam : roll < .8 ? c.Table.transform.TransformPoint(P(R(-.4f, .4f), .8f, R(-.2f, .3f))) : f.Frame.TransformPoint(P(R(-2, 2), 1.2f, 2));
                f.Talking = rng.NextDouble() < .16;
            }
            if (now > c.NextMove)
            {
                double roll = rng.NextDouble();
                f.Hands = roll < .72 || V.Raided ? FolkHands.Table : roll < .9 ? FolkHands.Point : FolkHands.Fist;
                c.NextMove = now + (f.Hands == FolkHands.Table ? R(2, 7) : R(.8f, 1.6f));
            }
            f.Tick(dt, 0);
        }

        // Örtüler: masa kendi ekseninde döner, üstte okey ıstakaları kalır.
        void Flip()
        {
            float to = V.D.denHidden ? 1 : 0;
            if (hide != to && down) hide = Mathf.MoveTowards(hide, to, Time.deltaTime / .8f); else if (!down) hide = to;
            float k = Mathf.SmoothStep(0, 1, hide);
            foreach (var (b, c) in covers)
            {
                if (!b || !c) continue;
                bool on = hide > .02f;
                if (c.gameObject.activeSelf != on) { c.gameObject.SetActive(on); Board(b, !on); }
                if (!on) continue;
                c.SetPositionAndRotation(b.transform.position + Vector3.up * (.13f * Mathf.Sin(Mathf.PI * k) + .018f - .3f * (1 - k)), b.transform.rotation * Quaternion.Euler(180 * (1 - k), 0, 0));
            }
        }

        // ---------- Gözcü ----------

        void Watch(Vector3 eye)
        {
            Worker who = null;
            foreach (var w in V.Crew) if (w.Job == StaffJob.Lookout) who = w;
            if (who == null || !V.D.open) { if (lookout != null) { lookout.Free(); lookout = null; } return; }
            if (lookout == null || lookoutName != who.Data.name)
            {
                lookout?.Free();
                lookoutName = who.Data.name;
                lookout = Folk.Create(live, OwnLife.Body(who.Data).style, Cosmetics.Set(Cosmetics.Set(0, Cosmetics.Slot.Outfit, 3), Cosmetics.Slot.Hair, OwnLife.Body(who.Data).hair), who.Data.face);
                if (lookout == null) return;
                lookout.Frame.localPosition = P(-7.55f, 0, .62f);
                lookout.Frame.localRotation = Quaternion.Euler(0, 24, 0);
                var hit = lookout.Frame.gameObject.AddComponent<CapsuleCollider>();
                hit.isTrigger = true;
                hit.center = P(0, .95f, 0);
                hit.height = 1.9f;
                hit.radius = .3f;
                var talk = lookout.Frame.gameObject.AddComponent<HouseInteractable>();
                talk.DynamicPrompt = () => $"{who.Data.name} · gözcü";
                talk.Use = () => runner.Ui.Toast($"{who.Data.name.Split(' ')[0]}: " + (V.RaidComing ? "Geliyorlar! Aşağıyı topla!" : V.D.heat > 60 ? "Ekip arabası iki kere geçti. Bu gece dikkat." : V.D.heat > 30 ? "Köşede bir sivil var, gözüm onda." : "Ortalık sakin, sen keyfine bak."));
            }
            bool alarm = V.RaidComing;
            lookout.Hands = alarm ? FolkHands.Point : FolkHands.Fold;
            lookout.Talking = alarm;
            var cam = HouseMode.Eye.transform.position;
            lookout.Look = (cam - lookout.Frame.position).sqrMagnitude < 10 ? cam : shop.transform.TransformPoint(P(Mathf.Sin(Time.time * .23f) * 16, 1.4f, 20));
            lookout.Tick(Time.deltaTime, 0);
            shop.Sun(lookout.Frame);
        }

        // ---------- Baskın ----------

        bool alarmed;
        void Alarm(Vector3 eye)
        {
            bool on = V.Present && !CareerMode.AtTable && (V.RaidComing || V.Raided);
            if (on != alarmed)
            {
                alarmed = on;
                if (on)
                {
                    siren.clip = MachineSounds.Clip(MachineSounds.Cue.Siren);
                    siren.volume = .26f * KiraathanePeople.Volume;
                    siren.Play();
                }
                else { siren.Stop(); runner.Ui.CareerAlarm(null); }
                if (beacon) beacon.gameObject.SetActive(on);
            }
            if (!on) return;
            siren.mute = KiraathanePeople.Quiet;
            if (red) red.intensity = Mathf.Repeat(Time.time, .8f) < .4f ? 5 : .6f;
            int left = Mathf.Max(0, Mathf.CeilToInt(V.RaidIn / CareerMode.MinutesPerSecond));
            runner.Ui.CareerAlarm(V.Raided ? V.D.denHidden ? "POLİS AŞAĞIDA   ·   Okey masalarına bakıyorlar" : "POLİS AŞAĞIDA   ·   Masalar ortada kaldı!"
                : V.D.denHidden ? $"POLİS GELİYOR   ·   {left}   ·   Masalar gizli, sakin ol" : $"POLİS GELİYOR   ·   {left}   ·   Merdivenin ağzındaki kolu çek");
        }

        const float ShaftX = -7.13f;
        static readonly Vector3[] steps = { P(-5.9f, 0, -7.3f), P(ShaftX, 0, -7.3f), P(ShaftX, 0, -6.72f), P(ShaftX, Deep, -1.45f), P(ShaftX, Deep, -1.0f) };
        static readonly (Vector3 at, float yaw)[] beats = { (P(-5.05f, Deep, -1.05f), 150), (P(-5.75f, Deep, -1.5f), 195), (P(-6.05f, Deep, -.85f), 120) };

        void Police(Vector3 eye)
        {
            bool visible = V.Present;
            if ((V.RaidComing && V.RaidIn < 6 || V.Raided) && police.Count == 0 && visible)
            {
                float seconds = V.Raided ? .1f : Mathf.Max(.5f, V.RaidIn / CareerMode.MinutesPerSecond);
                for (int i = 0; i < 3; i++)
                {
                    var f = Folk.Create(live, i == 1 ? 1 : 3, Cosmetics.Set(0, Cosmetics.Slot.Outfit, 1), 900 + i);
                    if (f == null) return;
                    Cap(f);
                    var c = new Cop { Folk = f, Yaw = beats[i].yaw, Path = new List<Vector3>(shop.Life.Nav.Path(P(shop.DoorX, 0, 1.6f), steps[0])) };
                    for (int k = 1; k < steps.Length; k++) c.Path.Add(steps[k]);
                    c.Path.Add(beats[i].at);
                    f.Frame.localPosition = P(shop.DoorX, 0, 1.6f + i * .8f);
                    c.Pace = Mathf.Clamp(ShopNav.Length(f.Frame.localPosition, c.Path) / seconds, 1.7f, 3.0f);
                    if (V.Raided) { c.Step = c.Path.Count; f.Frame.localPosition = beats[i].at; }
                    police.Add(c);
                }
                if (shop.Bookcase) shop.Bookcase.Swing(true);
            }
            if (police.Count == 0) return;
            if (shop.Bookcase && !shop.Bookcase.Open) shop.Bookcase.Swing(true);
            bool over = !V.RaidComing && !V.Raided;
            for (int i = police.Count - 1; i >= 0; i--)
            {
                var c = police[i];
                var f = c.Folk;
                if (over && !c.Going)
                {
                    c.Going = true;
                    c.Path = new List<Vector3>();
                    if (f.Frame.localPosition.y < -1) for (int k = steps.Length - 1; k >= 0; k--) c.Path.Add(steps[k]);
                    c.Path.AddRange(shop.Life.Nav.Path(steps[0], P(shop.DoorX, 0, 8.4f)));
                    c.Path.Add(P(24, 0, 8.8f));
                    c.Step = 0;
                    c.Pace = 1.5f;
                }
                var at = f.Frame.localPosition;
                if (c.Step < c.Path.Count)
                {
                    var d = c.Path[c.Step] - at;
                    if (d.magnitude < .06f) c.Step++;
                    else
                    {
                        var flat = new Vector3(d.x, 0, d.z);
                        if (flat.sqrMagnitude > .001f) f.Frame.localRotation = Quaternion.RotateTowards(f.Frame.localRotation, Quaternion.LookRotation(flat), Time.deltaTime * 320);
                        c.Speed = Mathf.MoveTowards(c.Speed, c.Pace, Time.deltaTime * 6);
                        f.Frame.localPosition = Vector3.MoveTowards(at, c.Path[c.Step], c.Speed * Time.deltaTime);
                    }
                    f.Hands = FolkHands.Swing;
                    f.Look = null;
                }
                else
                {
                    if (c.Going || !visible) { f.Free(); police.RemoveAt(i); continue; }
                    c.Speed = 0;
                    f.Frame.localRotation = Quaternion.RotateTowards(f.Frame.localRotation, Quaternion.Euler(0, c.Yaw + 22 * Mathf.Sin(Time.time * .8f + i), 0), Time.deltaTime * 160);
                    f.Hands = i == 0 ? FolkHands.Point : FolkHands.Fold;
                    f.Talking = i == 0;
                    f.Look = eye.y < -1 && (HouseMode.Eye.transform.position - f.Frame.position).sqrMagnitude < 14 ? HouseMode.Eye.transform.position : f.Frame.TransformPoint(P(Mathf.Sin(Time.time + i) * 2, 1, 3));
                }
                f.Tick(Time.deltaTime, c.Speed);
                shop.Sun(f.Frame);
            }
        }

        // Polis şapkası ve kemeri.
        internal static void Cap(Folk f)
        {
            var head = f.Bone("Head");
            if (!head) return;
            PoliceCap(f.Frame, head);
        }

        internal static void PoliceCap(Transform frame, Transform head)
        {
            var h = Root(frame, "Şapka");
            h.position = head.position + Vector3.up * .295f;
            h.localScale = Vector3.one * 1.56f;
            Disc(h, P(0, -.01f, 0), .215f, .05f, 0x141c33);
            Put(h, "Tepe", capTop = capTop ? capTop : Turned(new Vector2(0, 62), new Vector2(120, 58), new Vector2(138, 42), new Vector2(108, 8)), Finish(0x141c33, .4f));
            Block(h, P(0, -.028f, .115f), P(.17f, .008f, .075f), Finish(0x08090c, .85f), 0x08090c).localEulerAngles = P(14, 0, 0);
            Disc(h, P(0, .012f, .112f), .034f, .008f, 0xd2a142).localEulerAngles = P(90, 0, 0);
            h.SetParent(head, true);
        }
        static Mesh capTop;

        // ---------- Denemeler ----------

        internal int Players { get { int n = 0; foreach (var c in chairs) if (c.Folk != null) n++; return n; } }
        internal int Dealers => dealers.Count;
        internal int Officers => police.Count;
        internal bool Covered => hide > .98f;
        internal Transform Handle => lever;
    }
}
