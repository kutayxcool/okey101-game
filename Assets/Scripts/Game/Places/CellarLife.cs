using System.Collections;
using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    /// <summary>
    /// Alt katın akışı: yalnızca oyuncu oradayken açık durur, kapıda ün ve saat aranır, bazı geceler polis basar.
    /// </summary>
    [DefaultExecutionOrder(-50)] // zemin, oyuncu yürümeden önce açılır
    internal sealed class CellarLife : MonoBehaviour
    {
        const float RaidSeconds = 34;
        internal static CellarLife Instance { get; private set; }
        internal Bystander DoorGuard, Lender;
        internal Transform Porthole, Escape;
        internal bool Raiding { get; private set; }

        CareerRunner runner;
        GameObject[] below, above;
        Transform crowd, lights;
        List<ReelMachine> machines;
        readonly System.Random luck = new();
        AudioSource band, siren;
        bool deep, greeted, wired, warned;
        float glow;
        static CareerState S => CareerMode.State;

        internal void Init(CareerRunner owner, Transform people, Transform lamps, GameObject[] cellar, GameObject[] upstairs, List<ReelMachine> all)
        {
            Instance = this;
            runner = owner;
            crowd = people;
            lights = lamps;
            below = cellar;
            above = upstairs;
            machines = all;
        }

        internal void Music(Transform stage) => band = SalonBand.Play(stage);

        static Vector3 Eye => HouseMode.Root.InverseTransformPoint(HouseMode.Eye.transform.position) - Beylerbeyi.Offset;

        void Start()
        {
            // Kapıların etkileşimi (HouseInteraction.Bind) kuruluştan sonra eklenir; kilit onun üstüne gelir.
            Show(below, false);
        }

        static void Show(GameObject[] parts, bool on)
        {
            foreach (var g in parts) if (g && g.activeSelf != on) g.SetActive(on);
        }

        void Wire()
        {
            wired = true;
            var door = Porthole.GetComponent<HouseInteractable>();
            var use = door.Use;
            var say = door.DynamicPrompt;
            bool Shut() => Mathf.Abs(Mathf.DeltaAngle(0, Porthole.localEulerAngles.y)) < 1;
            door.DynamicPrompt = () => Shut() && !S.IsOpen(CareerVenue.Cellar) ? S.ClosedReason(CareerVenue.Cellar) : say();
            door.Use = () =>
            {
                if (Shut() && !S.IsOpen(CareerVenue.Cellar)) runner.Ui.Toast("Koruma: " + S.ClosedReason(CareerVenue.Cellar));
                else use();
            };
            var out_ = Escape.gameObject.AddComponent<HouseInteractable>();
            out_.DynamicPrompt = () => Raiding ? "Kayıkhaneye kaç!" : "Kayıkhane kapısı, kilitli";
            out_.Use = () => { if (Raiding) escaped = true; else runner.Ui.Toast("Kapı kilitli. Üstünde “personel harici girilmez” yazıyor."); };
        }

        void Update()
        {
            if (!HouseMode.Eye || CareerMode.AtTable) return;
            if (!wired && Porthole.GetComponent<HouseInteractable>()) Wire();
            var p = Eye;
            bool strip = p.x > -.1f && p.x < 1.62f && p.z > 5.45f && p.z < 13.1f;
            Show(below, p.y < 1.0f || strip);
            Show(above, p.y > -1.2f);
            // Geçit loş, salon aydınlıktır.
            glow = Mathf.MoveTowards(glow, p.y < -1.1f && p.x > 2.9f && !Raiding ? 1 : 0, Time.deltaTime * 1.5f);
            runner.Places.Scene.Sky.Buried = Color.Lerp(new Color(.21f, .15f, .12f), new Color(.40f, .27f, .21f), glow);
            if (p.y > 1.2f) { greeted = warned = false; }
            deep = p.y < -1.2f && p.x > 3.1f;
            if (band)
            {
                bool play = deep && !Raiding && !KiraathanePeople.Quiet;
                if (play && !band.isPlaying) band.Play();
                else if (!play && band.isPlaying) band.Pause();
            }
            if (runner.Busy || Raiding || !S.Running) return;
            if (p.y < -1.2f && p.x > 1.55f && p.x < 3 && p.z < 6.6f && !S.CanEnterCellar) { StartCoroutine(ThrowOut()); return; }
            if (p.y < -1.2f && p.x > 1.55f && p.x < 3 && p.z < 7.4f && S.CanEnterCellar && !warned)
            {
                warned = true;
                DoorGuard?.Speak(2.6f);
                runner.Ui.Toast(S.IsOpen(CareerVenue.Cellar) ? $"Koruma: Hoş geldin {Name}. Kapı açık." : "Koruma: " + S.ClosedReason(CareerVenue.Cellar));
            }
            if (deep && !greeted)
            {
                greeted = true;
                bool first = !S.Data.cellarSeen;
                S.EnterCellar(luck);
                CareerMode.Save();
                if (first) runner.Ui.Toast("Beylerbeyi'nin alt katı. En küçük bahis " + Interface.Cash(S.MinStakeAt(CareerVenue.Cellar)) + ".");
                Debug.Log($"OKEY kariyer alt kat giriş saat={S.Clock} baskın={S.Data.raidMinute}");
            }
            if (deep && S.RaidDue) StartCoroutine(Raid());
        }

        static string Name
        {
            get
            {
                string n = Bootstrap.Current.settings.name?.Trim();
                return string.IsNullOrEmpty(n) ? "ustam" : n;
            }
        }

        // ---------- Tefeci ----------

        internal void Lend()
        {
            if (runner.Busy || Raiding) return;
            Lender.Speak(2.4f);
            runner.Ui.CareerLender();
        }

        // ---------- Kapıdan çevrilme ----------

        IEnumerator ThrowOut()
        {
            runner.Hold(true);
            DoorGuard?.Speak(3);
            runner.Ui.Toast($"Koruma: Seni tanımıyorum. “{CareerState.Titles[CareerState.CellarTitle]}” diye anılmadan buraya inilmez.");
            yield return new WaitForSecondsRealtime(2.2f);
            yield return runner.Ui.CareerFade(1, .5f, "Koluna girip seni yukarı çıkardılar…");
            yield return new WaitForSecondsRealtime(1.1f);
            HouseMode.Walker.TeleportView(HouseMode.Root.TransformPoint(Beylerbeyi.Offset + new Vector3(2.4f, 1.62f, 2.2f)), new Vector3(4, 60, 0));
            Physics.SyncTransforms();
            runner.Sky.Snap(S.Data.minute);
            yield return null;
            yield return runner.Ui.CareerFade(0, .6f);
            runner.Hold(false);
        }

        // ---------- Polis baskını ----------

        bool escaped;

        IEnumerator Raid()
        {
            Raiding = true;
            escaped = false;
            runner.Hold(true);
            Debug.Log($"OKEY kariyer baskın başladı saat={S.Clock} para={S.Money}");
            // Makinenin başındaysa oyunu bitsin, ayağa kalksın.
            var seat = HouseInteraction.Instance;
            for (float until = Time.time + 8; seat.Busy && Time.time < until;)
            {
                if (machines.TrueForAll(m => m.Idle)) seat.Stand();
                yield return null;
            }
            runner.Ui.CloseCareerPage();
            siren = KiraathanePeople.Source(Root(transform, "Siren", new(4, -2, 2)).gameObject, 40);
            siren.clip = MachineSounds.Clip(MachineSounds.Cue.Siren);
            siren.loop = true;
            siren.volume = .30f * KiraathanePeople.Volume;
            siren.Play();
            runner.Ui.Toast("POLİS BASKINI! Kuzeydeki çelik kapıdan kayıkhaneye kaç!");

            // Işıklar titreyip söner, salon boşalır; kırmızı ve mavi çakarlar kalır.
            var all = lights.GetComponentsInChildren<Light>(true);
            var power = System.Array.ConvertAll(all, l => l.intensity);
            for (float t = 0; t < 1.3f; t += Time.deltaTime)
            {
                float k = Mathf.PerlinNoise(t * 17, 2) > .45f + t * .25f ? 1 - t * .5f : .06f;
                for (int i = 0; i < all.Length; i++) all[i].intensity = power[i] * k;
                yield return null;
            }
            for (int i = 0; i < all.Length; i++) all[i].intensity = power[i] * .035f;
            var guests = new List<GameObject> { crowd.gameObject };
            foreach (var g in transform.GetComponentsInChildren<Gambler>()) guests.Add(g.gameObject);
            foreach (var g in transform.GetComponentsInChildren<Bystander>()) if (g.name is "Krupiye" or "Tefeci Sabri" or "Koruma") guests.Add(g.gameObject);
            foreach (var g in guests) g.SetActive(false);

            var night = Root(transform, "Baskın");
            Light Beacon(Vector3 at, Color c) => HouseRoom.Lamp(night, at, 0, c, 11);
            Light red = Beacon(new(5, -1.2f, 1.6f), new(1, .10f, .06f)), blue = Beacon(new(9.6f, -1.6f, 2.2f), new(.12f, .28f, 1));
            var exit = HouseRoom.Lamp(night, new Vector3(10.5f, -3.45f, 12.2f), 2.2f, new Color(.42f, 1, .62f), 5);
            var police = new List<Bystander>();
            var torch = Root(night, "Fener").gameObject.AddComponent<Light>();
            torch.type = LightType.Spot;
            torch.color = new Color(1, .96f, .86f);
            torch.range = 17;
            torch.spotAngle = 26;
            torch.innerSpotAngle = 9;
            torch.intensity = 60;
            torch.shadows = LightShadows.None;
            // Polisler kapıdan galeriye, sahanlığa ve merdivenin dibine iner.
            var posts = new (float at, Vector3 foot, float yaw)[]
            {
                (0, new(3.9f, -3, 1.15f), 60), (0, new(4.7f, -3, .75f), 70), (11, new(10.1f, -4.05f, 1.4f), 10), (11, new(6.4f, -3, 1.3f), 40),
                (21, new(10.0f, -6, 5.75f), 0), (21, new(11.2f, -6, 5.9f), -8)
            };
            int next = 0;
            float started = Time.time;
            while (!escaped)
            {
                float t = Time.time - started;
                if (t > RaidSeconds) break;
                while (next < posts.Length && t >= posts[next].at)
                {
                    var cop = PlaceKit.Stand(night, "Polis", posts[next].foot, posts[next].yaw, next % 2 == 0 ? 0 : 7, 1, 1);
                    if (cop) Cap(cop);
                    police.Add(cop);
                    next++;
                }
                float beat = Mathf.Repeat(t, .72f);
                red.intensity = beat < .1f || beat is > .17f and < .26f ? 16 : 0;
                blue.intensity = beat is > .36f and < .46f || beat is > .53f and < .62f ? 20 : 0;
                exit.intensity = 1.7f + .7f * Mathf.Sin(t * 5);
                var me = Eye;
                // Fener son inen polisin elinden oyuncuyu arar.
                var from = posts[Mathf.Max(0, next - 1)].foot + new Vector3(.2f, 1.35f, .3f);
                torch.transform.localPosition = from;
                var aim = me + new Vector3(Mathf.Sin(t * .9f) * 2.6f, -.6f, Mathf.Cos(t * .7f) * 1.6f) - from;
                torch.transform.localRotation = Quaternion.LookRotation(aim);
                runner.Ui.CareerAlarm($"POLİS BASKINI   ·   Çelik kapıdan kaç   ·   {Mathf.CeilToInt(RaidSeconds - t)}");
                bool grabbed = me.y < -1 && me.x < 3.05f;
                foreach (var cop in police) if (cop && (cop.transform.localPosition + Vector3.up * 1.6f - me).sqrMagnitude < 1.15f) grabbed = true;
                if (grabbed) break;
                yield return null;
            }
            runner.Ui.CareerAlarm(null);
            Raiding = false;
            int fine = S.RaidOver(!escaped);
            CareerMode.Save();
            Debug.Log($"OKEY kariyer baskın bitti kaçtı={escaped} ceza={fine} para={S.Money}");
            yield return runner.Ui.CareerFade(1, .45f, escaped ? "Kayıkhaneden iskeleye çıktın.\nPolis seni görmedi." : "Yakalandın.\nGeceyi karakolda geçiriyorsun…");
            siren.Stop();
            Destroy(siren.gameObject);
            Destroy(night.gameObject);
            for (int i = 0; i < all.Length; i++) all[i].intensity = power[i];
            foreach (var g in guests) if (g) g.SetActive(true);
            if (!escaped)
            {
                runner.Arrest(fine); // semt kapanınca bu bileşen durur, gece CareerRunner'da sürer
                yield break;
            }
            HouseMode.Walker.TeleportView(HouseMode.Root.TransformPoint(Beylerbeyi.Offset + new Vector3(5.6f, 1.58f, 14.7f)), new Vector3(2, 40, 0));
            Physics.SyncTransforms();
            Show(above, true);
            Show(below, false);
            runner.Sky.Snap(S.Data.minute);
            runner.MoneyChanged();
            yield return new WaitForSecondsRealtime(1.6f);
            yield return runner.Ui.CareerFade(0, .8f);
            runner.Hold(false);
        }

        // Polis şapkası ve göğüs yıldızı.
        static void Cap(Bystander cop)
        {
            var head = cop.Figure.Bone("Head");
            if (!head) return;
            var h = Root(cop.transform, "Şapka");
            h.position = head.position + cop.transform.up * .175f;
            var navy = PlaceKit.Finish(0x141c33, .4f);
            Disc(h, new(0, -.01f, 0), .215f, .05f, 0x141c33);
            PlaceKit.Put(h, "Tepe", PlaceKit.Turned(new Vector2(0, 62), new Vector2(120, 58), new Vector2(138, 42), new Vector2(108, 8)), navy);
            Block(h, new(0, -.028f, .115f), new(.17f, .008f, .075f), PlaceKit.Finish(0x08090c, .85f), 0x08090c).localEulerAngles = new(14, 0, 0);
            Disc(h, new(0, .012f, .112f), .034f, .008f, 0xd2a142).localEulerAngles = new(90, 0, 0);
            h.SetParent(head, true);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
