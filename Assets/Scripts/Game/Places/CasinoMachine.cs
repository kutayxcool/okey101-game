using System.Collections;
using System.Collections.Generic;
using Okey.Core.Career;
using UnityEngine;
using UnityEngine.InputSystem;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    /// <summary>
    /// Kariyerde oynanan bir makine: başına oturulur, ok tuşlarıyla bahis seçilir, Boşluk'la oynanır, E ile kalkılır.
    /// Para ve saat CareerState'tedir; oyunun kendisi Core'dadır. Türeyenler yalnızca görüntüyü ve sırayı yönetir.
    /// Yerel uzayda oyuncu -Z tarafındadır.
    /// </summary>
    internal abstract class CasinoMachine : MonoBehaviour
    {
        internal string Title { get; private set; }
        protected CareerRunner Runner { get; private set; }
        protected CareerVenue Venue { get; private set; }
        protected static CareerState S => CareerMode.State;
        protected static readonly System.Random Luck = new();

        int level;
        protected virtual int[] Bets => CareerState.MachineBets;
        internal int Bet => Bets[level];
        internal bool Idle { get; private set; } = true;
        internal long LastWin { get; private protected set; } // sent
        internal bool Won { get; private protected set; }     // son oyun kazandırdı, ışıklar yanıp söner
        internal string Note { get; private set; } = "";
        protected AudioSource Sound { get; private set; }

        /// <summary>Çubukta görünen tuşlar.</summary>
        internal virtual string Keys => $"[Boşluk] {Action}     [←] [→] Bahis     [E] Kalk";
        protected virtual string Action => "Çevir";

        /// <summary>Oynamayan parçaları tek çizim grubunda toplar; verilen dallar hareketli kalır.</summary>
        protected void Freeze(params Transform[] moving) => PlaceKit.Weld(transform, 0, moving);

        // ---------- Kalıplar ----------

        static readonly Dictionary<string, Transform> molds = new();

        /// <summary>Aynı gövdeden çok olan makineler bir kez kurulur, kaynatılır ve çoğaltılır.</summary>
        protected Transform Body(string key, System.Action<Transform> build)
        {
            if (!molds.TryGetValue(key, out var mold) || !mold)
            {
                var store = HouseMode.Root.Find("Kalıplar");
                if (!store)
                {
                    store = Root(HouseMode.Root, "Kalıplar");
                    store.gameObject.SetActive(false);
                }
                molds[key] = mold = Root(store, key);
                build(mold);
                PlaceKit.Weld(mold, 0);
            }
            var copy = Instantiate(mold.gameObject, transform, false).transform;
            copy.name = "Gövde";
            return copy;
        }

        // ---------- Ekran ----------

        protected MachineScreen Screen { get; set; }
        bool seated;
        /// <summary>Başında oyuncu oturuyor.</summary>
        protected bool Occupied => seated;
        /// <summary>Oturunca görüş açısı; küçük kartlar ve sayılar yakın görünsün.</summary>
        protected virtual float Fov => 72;
        /// <summary>Ekranı bu uzaklıktan sonra kapanır.</summary>
        internal virtual float Sight => 6.5f;

        /// <summary>Uzaktayken ekran kapanır, yerinde camın kendi rengi kalır.</summary>
        internal virtual void Near(bool on) { if (Screen != null) Screen.On = on; }

        protected void Setup(CareerRunner runner, CareerVenue venue, string title, HouseLayout layout, Transform stool, Vector3 eye, Vector3 target)
        {
            Runner = runner;
            Venue = venue;
            Title = title;
            Sound = HouseSounds.Source(transform);
            AddSeat(layout, stool, eye, target);
        }

        /// <summary>Aynı makineye bakan bir tabure daha.</summary>
        protected void AddSeat(HouseLayout layout, Transform stool, Vector3 eye, Vector3 target)
        {
            // Oturulan yer taburedir; makineye ya da tabureye bakıp E'ye basılır.
            var home = HouseMode.Root;
            var from = home.InverseTransformPoint(transform.TransformPoint(eye));
            var to = home.InverseTransformPoint(transform.TransformPoint(target));
            var spot = new HouseSpot { Prompt = Title, Target = stool, Machine = this, EyePos = from, EyeEuler = Quaternion.LookRotation(to - from).eulerAngles };
            chairs.Add(spot);
            layout.Seats.Add(spot);
        }

        /// <summary>Tabure: bakınca oturulan geniş kutusuyla. Önü makineye (+Z) bakar.</summary>
        protected static Transform Stool(Transform p, Vector3 at, float yaw = 0, int cloth = 0xe9dcc0, int wood = 0x1d1210, float high = .64f)
        {
            var stool = PlaceKit.SalonChair(p, at, yaw, high, cloth, wood);
            stool.name = "Tabure";
            var hit = stool.gameObject.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.center = new(0, .95f, .35f);
            hit.size = new(.7f, 1.9f, 1.3f);
            return stool;
        }

        internal bool Taken { get; set; }           // başında başka bir konuk oturuyor
        readonly HashSet<Transform> full = new();   // çok tabureli makinede konukların oturduğu tabureler
        internal Transform StoolAt(int seat) => chairs[seat].Target;
        internal string PromptAt(Transform stool) => Taken ? "Bu makine dolu" : full.Contains(stool) ? "Bu tabure dolu" : S.IsOpen(Venue) ? $"{Title} oyna" : S.ClosedReason(Venue);
        internal bool CanSitAt(Transform stool) => !Taken && !full.Contains(stool) && S.IsOpen(Venue) && !Runner.Busy;

        /// <summary>Oturulan tabure; makineye eklenme sırasıyla.</summary>
        protected int Chair { get; private set; }
        readonly List<HouseSpot> chairs = new();

        internal virtual void SatDown(HouseSpot spot)
        {
            Chair = Mathf.Max(0, chairs.IndexOf(spot));
            Note = "";
            Won = false;
            while (level > 0 && Bet > S.Purse) level--;
            seated = true;
            HouseZoom.Seat = Fov;
            Near(true);
            Runner.Ui.CareerMachine(this);
            Seated();
            Display();
        }

        internal void Left()
        {
            seated = false;
            HouseZoom.Seat = 0;
            Screen?.Look(null);
            Runner.Ui.CareerMachine(null);
            Leaving();
        }

        protected virtual void Seated() { }
        protected virtual void Leaving() { }

        /// <summary>Oturan oyuncunun tuşları (HouseInteraction her karede çağırır).</summary>
        internal void Drive(Keyboard keys)
        {
            if (keys == null || Runner.Busy || HouseHud.Paused) return;
            Screen?.Look(HouseMode.Eye.transform);
            bool click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            if (!Idle) { During(keys, click); return; }
            if (click && Screen != null && Screen.Press()) return;
            if (Extra(keys)) return;
            int step = keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame ? 1
                : keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame ? -1 : 0;
            if (step != 0) Step(step);
            if (keys.spaceKey.wasPressedThisFrame) TryPlay();
        }

        protected void Step(int step)
        {
            int next = Mathf.Clamp(level + step, 0, Bets.Length - 1);
            if (!Idle || next == level || step > 0 && Bets[next] > S.Purse) return;
            level = next;
            MachineSounds.Play(Sound, MachineSounds.Cue.Click);
            Changed();
        }

        /// <summary>Oyun sürerken basılan tuşlar (uçaktan inmek, kart tutmak); click sol tıklamadır.</summary>
        protected virtual void During(Keyboard keys, bool click) { if (click) Screen?.Press(); }
        /// <summary>Bir oyunun saatte tuttuğu dakika.</summary>
        protected virtual int Minutes => 1;
        protected virtual string Broke => S.InRisk ? "Fişin bu bahse yetmiyor. Vezneden al." : "Cebindeki para bu bahse yetmiyor.";

        /// <summary>Makineye özgü tuşlar (katlama, kart tutma); true dönerse kare biter.</summary>
        protected virtual bool Extra(Keyboard keys) => false;
        /// <summary>Bir oyun: makaralar, top ya da kartlar. Biterken Prize çağrılır.</summary>
        protected abstract IEnumerator Round(int bet);
        /// <summary>Bahis ya da para değişti; makinenin göstergeleri yenilenir.</summary>
        protected virtual void Display() { }

        internal void TryPlay()
        {
            if (!Idle) return;
            if (!S.IsOpen(Venue)) { Note = S.ClosedReason(Venue); Changed(); return; }
            int bet = Bet;
            if (!Ready(out var why)) { Note = why; Changed(); return; }
            if (!S.PayMachine(bet, Minutes)) { Note = Broke; Changed(); return; }
            Idle = false;
            Won = false;
            LastWin = 0;
            Note = "";
            MachineSounds.Play(Sound, MachineSounds.Cue.Coin);
            Changed();
            Runner.MoneyChanged();
            StartCoroutine(Run(bet));
        }

        /// <summary>Mekân kapanırken yarım kalan oyun biter; masadaki para masada kalır.</summary>
        protected virtual void OnDisable()
        {
            StopAllCoroutines();
            Idle = true;
            Won = false;
            if (Sound) { Sound.Stop(); Sound.loop = false; Sound.volume = 1; }
        }

        /// <summary>Oyun sürerken çubukta yazan.</summary>
        internal virtual string Running => "Dönüyor…";
        internal static string Num(long n) => n.ToString("N0", Turkish);
        /// <summary>Sent olarak verilen para, makinenin göstergesinde.</summary>
        internal static string Coin(long cents) => cents % 100 == 0 ? Num(cents / 100) : (cents / 100m).ToString("N2", Turkish);
        static readonly System.Globalization.CultureInfo Turkish = new("tr-TR");

        /// <summary>Oyun başlayabilir mi (sayı seçilmiş mi, at seçilmiş mi)?</summary>
        protected virtual bool Ready(out string why) { why = null; return true; }

        IEnumerator Run(int bet)
        {
            yield return Round(bet);
            Idle = true;
            Changed();
        }

        /// <summary>Oyun sürerken ek bahis (devam bahsi, savaş).</summary>
        protected bool PayMore(int amount)
        {
            if (!S.PayMachine(amount, 0)) return false;
            MachineSounds.Play(Sound, MachineSounds.Cue.Coin);
            Runner.MoneyChanged();
            Changed();
            return true;
        }

        protected void Say(string note)
        {
            Note = note;
            Changed();
        }

        // ---------- Başında oturan konuk ----------

        /// <summary>Taburede bir konuk oturur ve arada bir kendi kendine oynar. seat verilirse yalnızca o tabure doludur.</summary>
        internal void Occupy(int style, int look, Transform crowd, int seat = -1)
        {
            var stool = seat < 0 ? transform.Find("Tabure") : chairs[seat].Target;
            var turn = stool.localRotation;
            var guest = Gambler.Place(transform, stool.localPosition + turn * new Vector3(0, .165f, SeatedFigure.HipDepth - .02f), stool.localEulerAngles.y, style, look, style * 13 + Mathf.RoundToInt(transform.localPosition.z * 10));
            if (!guest) return;
            guest.Hands(Hands.right, Hands.left);
            guest.Plays(this);
            guest.transform.SetParent(crowd, true);
            if (seat < 0) Taken = true;
            else full.Add(stool);
            Guest = guest;
        }
        internal Gambler Guest { get; private set; }
        /// <summary>Oturan konuğun elleri, oturma yerinin yerelinde.</summary>
        protected virtual (Vector3 right, Vector3 left) Hands => (new(.20f, .76f, -1.20f), new(-.16f, .75f, -1.22f));

        /// <summary>Konuk düğmeye bastı: boştaki makine parasız bir gösteri oynatır.</summary>
        internal virtual void Demo() { }

        protected void Prize(int bet, int prize, string note = null) => PrizeCents(bet, prize * 100L, note);

        /// <summary>Ödeme sent olarak: küçük bahiste kazancın küsuratı da ödenir.</summary>
        protected void PrizeCents(int bet, long prize, string note = null)
        {
            S.CollectMachine(bet, prize);
            LastWin = prize;
            Won = prize > 0;
            Note = note ?? (prize > bet * 100L ? $"Kazandın: {Interface.Coins(prize)}" : prize > 0 ? $"{Interface.Coins(prize)} geri geldi" : "Bu kez olmadı");
            if (prize > 0) MachineSounds.Play(Sound, prize >= bet * 2000L ? MachineSounds.Cue.Jackpot : MachineSounds.Cue.Payout);
            Runner.MoneyChanged();
            Changed();
            RiskLife.Treat();
            Debug.Log($"OKEY kariyer makine {Title} bahis={bet} ödeme={prize / 100m} para={S.Purse}");
        }

        protected void Changed()
        {
            Display();
            if (seated) Runner.Ui.CareerMachineBar();
        }
    }

    // Makine sesleri: jeton, düğme, kol, makara vuruşu, ödeme ve büyük kazanç; hepsi kodla üretilir.
    internal static class MachineSounds
    {
        internal enum Cue { Coin, Click, Lever, Stop, Payout, Jackpot, Whirr, Siren }
        static readonly Dictionary<Cue, AudioClip> clips = new();
        const int Rate = 22050;

        internal static void Play(AudioSource source, Cue cue, float gain = .32f)
        {
            if (source && Bootstrap.Current?.settings != null) source.PlayOneShot(Clip(cue), gain * Bootstrap.Current.settings.sfxVolume);
        }

        internal static AudioClip Clip(Cue cue)
        {
            if (clips.TryGetValue(cue, out var clip) && clip) return clip;
            float length = cue switch { Cue.Coin => .5f, Cue.Click => .06f, Cue.Lever => .42f, Cue.Stop => .12f, Cue.Payout => 1.1f, Cue.Jackpot => 3.2f, Cue.Whirr => 1f, _ => 4f };
            var data = new float[Mathf.RoundToInt(Rate * length)];
            var rng = new System.Random(31);
            float Tone(float cycles) => Mathf.Sin(2 * Mathf.PI * cycles);
            // Metal para: uyumsuz kısmi sesler, hızlı söner.
            void Ping(float at, float hz, float gain, float decay)
            {
                int from = Mathf.RoundToInt(at * Rate);
                for (int i = from; i < data.Length; i++)
                {
                    float t = (float)(i - from) / Rate, e = Mathf.Exp(-t * decay);
                    if (e < .003f) break;
                    data[i] += gain * e * (.6f * Tone(hz * t) + .3f * Tone(hz * 2.76f * t) + .15f * Tone(hz * 5.4f * t));
                }
            }
            void Knock(float at, float hz, float gain, float decay)
            {
                int from = Mathf.RoundToInt(at * Rate);
                float low = 0;
                for (int i = from; i < data.Length; i++)
                {
                    float t = (float)(i - from) / Rate, e = Mathf.Exp(-t * decay);
                    if (e < .003f) break;
                    low = Mathf.Lerp(low, (float)rng.NextDouble() * 2 - 1, .35f);
                    data[i] += gain * e * (.7f * Tone(hz * t) + .8f * low);
                }
            }
            switch (cue)
            {
                case Cue.Coin: Ping(0, 2350, .32f, 14); Ping(.09f, 1980, .22f, 12); Knock(.2f, 190, .3f, 40); break;
                case Cue.Click: Knock(0, 900, .5f, 90); break;
                case Cue.Lever: Knock(0, 120, .4f, 22); Knock(.12f, 340, .2f, 60); Knock(.19f, 340, .2f, 60); Knock(.28f, 95, .6f, 18); break;
                case Cue.Stop: Knock(0, 150, .75f, 46); break;
                case Cue.Payout: for (int i = 0; i < 9; i++) Ping(i * .085f, 1700 + rng.Next(1400), .2f, 16); break;
                case Cue.Jackpot:
                    float[] tune = { 523.25f, 659.25f, 783.99f, 1046.5f, 783.99f, 1046.5f, 1318.5f };
                    for (int i = 0; i < tune.Length; i++) Ping(i * .14f, tune[i], .3f, 5);
                    for (int i = 0; i < 26; i++) Ping(.6f + i * .09f, 1600 + rng.Next(1700), .15f, 15);
                    break;
                case Cue.Whirr:
                    for (int k = 0; k < 26; k++) Knock(k / 26f, 210, .16f, 120);
                    break;
                default: // siren: iki ton arasında iner çıkar
                    float phase = 0;
                    for (int i = 0; i < data.Length; i++)
                    {
                        float t = (float)i / Rate;
                        phase += Mathf.Lerp(620, 1180, .5f - .5f * Mathf.Cos(t * 2 * Mathf.PI / 2)) / Rate;
                        data[i] = .34f * Tone(phase) + .10f * Tone(phase * 2);
                    }
                    break;
            }
            for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(data[i], -1, 1) * Mathf.Clamp01(Mathf.Min(i, data.Length - 1 - i) / 60f);
            clip = AudioClip.Create("Makine " + cue, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clips[cue] = clip;
        }
    }
}
