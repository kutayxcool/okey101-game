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
        internal int Bet => CareerState.MachineBets[level];
        internal bool Idle { get; private set; } = true;
        internal int LastWin { get; private protected set; }
        internal bool Won { get; private protected set; }     // son oyun kazandırdı, ışıklar yanıp söner
        internal string Note { get; private set; } = "";
        protected AudioSource Sound { get; private set; }

        /// <summary>Çubukta görünen tuşlar.</summary>
        internal virtual string Keys => $"[Boşluk] {Action}     [←] [→] Bahis     [E] Kalk";
        protected virtual string Action => "Çevir";

        /// <summary>Oynamayan parçaları tek çizim grubunda toplar; verilen dallar hareketli kalır.</summary>
        protected void Freeze(params Transform[] moving)
        {
            var still = new List<GameObject>();
            foreach (var filter in GetComponentsInChildren<MeshFilter>())
                if (!System.Array.Exists(moving, t => t && filter.transform.IsChildOf(t))) still.Add(filter.gameObject);
            StaticBatchingUtility.Combine(still.ToArray(), gameObject);
        }

        protected void Setup(CareerRunner runner, CareerVenue venue, string title, HouseLayout layout, Transform stool, Vector3 eye, Vector3 target)
        {
            Runner = runner;
            Venue = venue;
            Title = title;
            Sound = HouseSounds.Source(transform);
            // Oturulan yer taburedir; makineye ya da tabureye bakıp E'ye basılır.
            var home = HouseMode.Root;
            var from = home.InverseTransformPoint(transform.TransformPoint(eye));
            var to = home.InverseTransformPoint(transform.TransformPoint(target));
            layout.Seats.Add(new HouseSpot
            {
                Prompt = title, Target = stool, Machine = this, EyePos = from, EyeEuler = Quaternion.LookRotation(to - from).eulerAngles
            });
        }

        internal bool Taken { get; set; }           // başında başka bir konuk oturuyor
        internal string Prompt => Taken ? "Bu makine dolu" : S.IsOpen(Venue) ? $"{Title} oyna" : S.ClosedReason(Venue);
        internal bool CanSit => !Taken && S.IsOpen(Venue) && !Runner.Busy;

        internal void SatDown()
        {
            Note = "";
            Won = false;
            while (level > 0 && Bet > S.Money) level--;
            Runner.Ui.CareerMachine(this);
        }

        internal void Left() => Runner.Ui.CareerMachine(null);

        /// <summary>Oturan oyuncunun tuşları (HouseInteraction her karede çağırır).</summary>
        internal void Drive(Keyboard keys)
        {
            if (keys == null || !Idle || Runner.Busy || HouseHud.Paused) return;
            if (Extra(keys)) return;
            int step = keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame ? 1
                : keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame ? -1 : 0;
            if (step != 0)
            {
                int next = Mathf.Clamp(level + step, 0, CareerState.MachineBets.Length - 1);
                if (next != level && (step < 0 || CareerState.MachineBets[next] <= S.Money))
                {
                    level = next;
                    MachineSounds.Play(Sound, MachineSounds.Cue.Click);
                    Changed();
                }
            }
            if (keys.spaceKey.wasPressedThisFrame) TryPlay();
        }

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
            if (!S.PayMachine(bet)) { Note = "Cebindeki para bu bahse yetmiyor."; Changed(); return; }
            Idle = false;
            Won = false;
            LastWin = 0;
            Note = "";
            MachineSounds.Play(Sound, MachineSounds.Cue.Coin);
            Changed();
            Runner.MoneyChanged();
            StartCoroutine(Run(bet));
        }

        IEnumerator Run(int bet)
        {
            yield return Round(bet);
            Idle = true;
            Changed();
        }

        protected void Prize(int bet, int prize, string note = null)
        {
            S.CollectMachine(bet, prize);
            LastWin = prize;
            Won = prize > 0;
            Note = note ?? (prize > bet ? $"Kazandın: {Interface.Cash(prize)}" : prize > 0 ? $"{Interface.Cash(prize)} geri geldi" : "Bu kez olmadı");
            if (prize > 0) MachineSounds.Play(Sound, prize >= bet * 20 ? MachineSounds.Cue.Jackpot : MachineSounds.Cue.Payout);
            Runner.MoneyChanged();
            Changed();
            Debug.Log($"OKEY kariyer makine {Title} bahis={bet} ödeme={prize} para={S.Money}");
        }

        protected void Changed()
        {
            Display();
            Runner.Ui.CareerMachineBar();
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
