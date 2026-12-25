using System.Collections;
using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    /// <summary>
    /// Risk - Rich'in akışı: kapı ve kıyafet, vestiyer, vezne, ikram ve VIP daveti, büyüyen ikramiye, kapanış saati.
    /// İçerisi yalnızca oyuncu içerideyken ya da kapı açıkken çizilir.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    internal sealed class RiskLife : MonoBehaviour
    {
        internal static RiskLife Instance { get; private set; }
        internal readonly List<CasinoMachine> Machines = new();
        internal readonly List<TextMesh> Digits = new();
        internal readonly List<Bystander> Waiters = new();
        internal readonly Transform[] Doors = new Transform[2];
        internal Transform Turntable, Jets;
        internal Bystander DoorGuard, StairGuard, CoatCheck, Cashier, Barman;

        CareerRunner runner;
        GameObject[] inside, outside;
        readonly List<Transform> ropes = new();
        readonly List<(Transform at, List<Renderer> texts)> prints = new(); // uzaktan okunmayan küçük yazılar
        BoxCollider[] leaves;
        AudioSource band;
        float open, nextLook;
        bool opening, wired, leaving;
        int shownPot = -1;
        static CareerState S => CareerMode.State;

        internal void Init(CareerRunner owner, Transform live, Transform crowd, List<Transform> tables, HouseLayout d)
        {
            Instance = this;
            runner = owner;
            inside = new[] { transform.Find("Statik").gameObject, live.gameObject };
            outside = new[] { transform.Find("Dışarısı").gameObject, transform.Find("Gece ışıkları").gameObject };
            ropes.Add(RiskRich.Rope(live, 10.4f, 13.2f));
            ropes.Add(RiskRich.Rope(live, 26.8f, 29.6f));
            band = SalonBand.Play(Root(live, "Orkestra", new(20, 2, 27.6f)));
            // Kapı, su ve müzik salonla birlikte gizlenmesin: kapı dışarıdan da görünür.
            foreach (var hinge in Doors) hinge.SetParent(transform, true);
            Jets.SetParent(outside[0].transform, true);
            foreach (var t in tables) Print(t);
            foreach (var m in Machines) Print(m.transform);
            void Print(Transform t)
            {
                var small = new List<Renderer>();
                foreach (var text in t.GetComponentsInChildren<TextMesh>(true))
                {
                    var r = text.GetComponent<Renderer>();
                    if (text.characterSize * text.fontSize / 10 * text.transform.lossyScale.y < .085f) small.Add(r);
                }
                if (small.Count > 0) prints.Add((t, small));
            }
            leaves = System.Array.ConvertAll(Doors, h => h.GetComponent<BoxCollider>());
        }

        internal static Vector3 Eye => HouseMode.Root.InverseTransformPoint(HouseMode.Eye.transform.position) - RiskRich.Offset;
        internal static bool Indoors => Within(Eye, -.15f);
        // Salonun iç hacmi; pay duvarın kaç metre dışına kadar sayılacağıdır.
        static bool Within(Vector3 p, float pad) => p.x > -.3f - pad && p.x < 40.3f + pad && p.z > -pad && p.z < 32.4f + pad;

        void Start()
        {
            Wire();
            Look();
        }

        static void Show(GameObject[] parts, bool on)
        {
            foreach (var g in parts) if (g && g.activeSelf != on) g.SetActive(on);
        }

        // ---------- Etkileşimler ----------

        void Wire()
        {
            if (wired) return;
            wired = true;
            foreach (var hinge in Doors)
            {
                var door = hinge.gameObject.AddComponent<HouseInteractable>();
                door.DynamicPrompt = () => opening ? "Kapıyı kapat" : Indoors ? "Dışarı çık" : S.IsOpen(CareerVenue.RiskRich) ? "Risk - Rich'e gir" : S.ClosedReason(CareerVenue.RiskRich);
                door.Use = Door;
            }
            // desk: görevlinin önündeki tezgâhın genişliği; tezgâhın her yerinden konuşulur.
            void Talk(Bystander who, System.Func<string> prompt, System.Action use, float desk = 0)
            {
                if (!who) return;
                var t = who.gameObject.AddComponent<HouseInteractable>();
                if (desk > 0)
                {
                    var hit = Root(who.transform, "Tezgâh önü", new(0, 1.25f, 1.32f)).gameObject.AddComponent<BoxCollider>();
                    hit.isTrigger = true;
                    hit.size = new(desk, 2.4f, .12f);
                }
                t.DynamicPrompt = prompt;
                t.Use = () => { if (!runner.Busy) { who.Speak(2.4f); use(); } };
            }
            Talk(Cashier, () => S.Chips > 0 ? "Vezne: fiş al ya da bozdur" : "Vezne: fiş al", runner.Ui.CareerCashier, 6);
            Talk(CoatCheck, () => S.Owns(CareerGoods.Suit) ? "Vestiyer görevlisiyle konuş" : "Vestiyer: takım elbise", Coat, 6);
            Talk(DoorGuard, () => "Kapıdaki korumayla konuş", () => runner.Ui.CareerRiskDoor());
            Talk(Barman, () => "Bardan bir şey al", Pour);
            foreach (var w in Waiters) Talk(w, () => "Garsonla konuş", () => runner.Ui.Toast("Garson: " + Next(ref waiterLine, WaiterLines)));
            foreach (var rope in ropes)
            {
                var r = rope.gameObject.AddComponent<HouseInteractable>();
                r.Prompt = "VIP salon: davetliler içindir";
                r.Use = () =>
                {
                    StairGuard?.Speak(2.6f);
                    runner.Ui.Toast($"Koruma: Yukarısı davetle. Bir gecede {Interface.Cash(CareerState.InviteAt)} kâr eden ya da “{CareerState.Titles[^1]}” olan çıkar.");
                };
            }
        }

        static readonly string[] WaiterLines =
        {
            "Kazananlara ikramımız olur, kaybedenlere sabrımız.",
            "Kulenin rakamına baktınız mı? Bu gece yine büyüdü.",
            "Üç kart pokerde krupiyenin açması için kız lazım.",
            "Bakarada banka biraz daha sık kazanır, o yüzden komisyon alır.",
            "Uçakta açgözlülük etmeyin efendim, hep bir kez fazla beklenir.",
        };
        static readonly string[] BarLines =
        {
            "Buranın kuralı basit: fişin varsa misafirsin.",
            "Ödül arabasını kimse çıkaramadı daha. Tekerlekleri sönmesin diye döndürüyoruz.",
            "Yukarıda masalar on binden başlar. Sesler de alçalır.",
            "Orkestra beşe kadar çalar. Sonra ışıklar açılır, büyü bozulur.",
        };
        int waiterLine = -1, barLine = -1;
        static string Next(ref int at, string[] lines) => lines[at = (at + 1) % lines.Length];

        void Pour() => runner.Ui.CounterPage("Risk - Rich Barı", Next(ref barLine, BarLines), Dishes.Bar);

        void Coat()
        {
            if (S.Owns(CareerGoods.Suit)) runner.Ui.Toast("Vestiyer: Takımınız çok yakışmış. İyi eğlenceler.");
            else runner.Ui.CareerCoat();
        }

        void Door()
        {
            if (runner.Busy) return;
            if (opening) { opening = false; return; }
            if (Indoors) { opening = true; return; }
            DoorGuard?.Speak(2.4f);
            // Daha önce girmiş, takımı üstünde olan doğrudan geçer; ilk gelişte şartlar kâğıtta görünür.
            if (S.Data.casinoSeen && S.CanEnterCasino(out _)) Admit();
            else runner.Ui.CareerRiskDoor();
        }

        /// <summary>Koruma kapıyı açar.</summary>
        internal void Admit()
        {
            bool first = !S.Data.casinoSeen;
            if (!S.EnterCasino()) return;
            CareerMode.Save();
            opening = true;
            runner.Ui.Toast(first ? "Koruma: Risk - Rich'e hoş geldin. Önce vezneden fiş al, sağda." : "Koruma: Yeniden hoş geldin. İyi şanslar.");
            Debug.Log($"OKEY kariyer Risk - Rich giriş ilk={first} saat={S.Clock} para={S.Money}");
        }

        // ---------- Her kare ----------

        void Update()
        {
            if (!HouseMode.Eye || CareerMode.AtTable) return;
            var p = Eye;
            float before = open;
            open = Mathf.MoveTowards(open, opening ? 1 : 0, Time.deltaTime * 1.25f);
            if (open != before)
            {
                float a = 96 * Mathf.SmoothStep(0, 1, open);
                Doors[0].localRotation = Quaternion.Euler(0, -a, 0);
                Doors[1].localRotation = Quaternion.Euler(0, a, 0);
                foreach (var leaf in leaves) leaf.isTrigger = open > .02f; // dönen kanat oyuncuyu itmez
            }
            // Kapıdan uzaklaşınca kendiliğinden kapanır.
            if (opening && open >= 1 && new Vector2(p.x - 20, p.z).magnitude > 4.6f) opening = false;
            Look();
            if (Turntable && Turntable.gameObject.activeInHierarchy) Turntable.localRotation = Quaternion.Euler(0, Time.time * 9, 0);
            if (Jets && Jets.gameObject.activeInHierarchy) Jets.localScale = new(1, 1 + .045f * Mathf.Sin(Time.time * 5.3f) + .03f * Mathf.Sin(Time.time * 8.9f), 1);
            if (!inside[1].activeSelf) return;
            int pot = S.JackpotNow;
            // Rakam ağır ağır akar: gösterilen değer gerçeğe her karede yaklaşır.
            shownPot = shownPot < 0 || shownPot > pot ? pot : Mathf.Min(pot, shownPot + Mathf.Max(1, (pot - shownPot) / 30));
            string text = CasinoMachine.Num(shownPot);
            foreach (var t in Digits) if (t.text != text) t.text = text;
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + .3f;
                foreach (var m in Machines)
                {
                    var to = transform.InverseTransformPoint(m.transform.position) - p;
                    m.Near(to.sqrMagnitude < m.Sight * m.Sight);
                }
                foreach (var (at, texts) in prints)
                {
                    bool read = (transform.InverseTransformPoint(at.position) - p).sqrMagnitude < 8.5f * 8.5f;
                    if (texts[0] && texts[0].enabled != read) foreach (var r in texts) if (r) r.enabled = read;
                }
                foreach (var r in ropes) if (r.gameObject.activeSelf == S.CanEnterVip) r.gameObject.SetActive(!S.CanEnterVip);
            }
            if (Indoors && !leaving && !runner.Busy && S.Running && !S.IsOpen(CareerVenue.RiskRich)) StartCoroutine(Closing());
        }

        void Look()
        {
            var p = Eye;
            bool ajar = open > .001f || opening;
            Show(inside, Within(p, .1f) || ajar);
            Show(outside, !Within(p, -.1f) || ajar);
            if (!band) return;
            bool play = Indoors && !KiraathanePeople.Quiet;
            if (play && !band.isPlaying) band.Play();
            else if (!play && band.isPlaying) band.Pause();
        }

        // ---------- Kapanış ----------

        IEnumerator Closing()
        {
            leaving = true;
            var seat = HouseInteraction.Instance;
            // Makine başındaysa oyunu bitsin.
            for (float until = Time.time + 25; seat.Busy && Time.time < until;)
            {
                if (Machines.TrueForAll(m => m.Idle)) seat.Stand();
                yield return null;
            }
            if (seat.Busy) seat.Stand();
            runner.Hold(true);
            runner.Ui.CloseCareerPage();
            runner.Ui.Toast("Işıklar açıldı: salon kapanıyor.");
            yield return new WaitForSecondsRealtime(1.6f);
            yield return runner.Ui.CareerFade(1, .8f, $"Saat {S.Clock}. Risk - Rich kapandı.\nSeni kapıya kadar geçirdiler.");
            long cash = S.CashChips(S.Chips);
            CareerMode.Save();
            HouseMode.Walker.TeleportView(HouseMode.Root.TransformPoint(RiskRich.Offset + new Vector3(20, 1.62f, -3.6f)), new Vector3(3, 200, 0));
            Physics.SyncTransforms();
            opening = false;
            runner.MoneyChanged();
            runner.Sky.Snap(S.Data.minute);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return runner.Ui.CareerFade(0, .8f);
            runner.Hold(false);
            leaving = false;
            if (cash > 0) runner.Ui.Toast($"Kalan fişin bozuldu: {Interface.Cash(cash)}.");
        }

        // ---------- İkram, davet, ikramiye ----------

        /// <summary>Her oyundan sonra çağrılır; Risk - Rich dışında bir şey yapmaz.</summary>
        internal static void Treat() { if (Instance && S.InRisk) Instance.StartCoroutine(Instance.Serve()); }

        IEnumerator Serve()
        {
            int what = S.NextTreat();
            if (what == 0) yield break;
            CareerMode.Save();
            yield return new WaitForSeconds(1.6f);
            foreach (var w in Waiters) w?.Speak(3);
            MachineSounds.Play(band, MachineSounds.Cue.Payout, .8f);
            runner.MoneyChanged();
            if (what == 1) runner.Ui.Toast($"Garson: Müessesenin ikramı, afiyet olsun. Salonda adın geçiyor: ün +{CareerState.TreatFame}.");
            else
            {
                for (float until = Time.time + 20; HouseInteraction.Instance.Busy && Time.time < until && !Machines.TrueForAll(m => m.Idle);) yield return null;
                runner.Ui.CareerInvite();
            }
            Debug.Log($"OKEY kariyer Risk - Rich ikram={what} gece={S.RiskNight} ün={S.Fame}");
        }

        internal static void JackpotFell(int pot)
        {
            if (!Instance) return;
            Instance.shownPot = pot;
            foreach (var w in Instance.Waiters) w?.Speak(6);
            Instance.runner.Ui.Toast($"BÜYÜK İKRAMİYE! {Interface.Cash(pot)}");
            Debug.Log($"OKEY kariyer büyük ikramiye {pot}");
        }

        void OnDisable()
        {
            leaving = false;
            opening = false;
            open = 0;
            foreach (var h in Doors) if (h) h.localRotation = Quaternion.identity;
            if (leaves != null) foreach (var l in leaves) if (l) l.isTrigger = false;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
