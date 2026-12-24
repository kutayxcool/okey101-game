using System;
using System.Collections.Generic;
using Okey.Core;
using Okey.Core.Voice;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Okey.Game
{
    // Masada sesli konuşma: mikrofon 40 ms'lik karelere bölünür, sıkıştırılıp sunucuya gider, sunucu ötekilere dağıtır.
    // Ses konuşanın başından gelir. Mikrofon yalnız masada başka insan varken ve oyuncu istediğinde açılır.
    internal sealed class VoiceChat : MonoBehaviour
    {
        internal const int Off = 0, Push = 1, Open = 2;
        internal static readonly string[] Modes = { "Kapalı", "Bas konuş (Z)", "Hep açık" };
        const float MicLinger = 20;                                  // bas-konuşta mikrofon bu kadar saniye hazır bekler

        Bootstrap app;
        AudioClip mic;
        string device;
        int readAt, filled, index, tail;
        byte seq;
        float lastWanted = -99;
        bool failed, test;
        double testAt;
        float[] raw = new float[0];
        readonly float[] frame = new float[VoiceCodec.Frame], heard = new float[VoiceCodec.Frame];
        double slip;
        float prior;
        VoiceGate gate = new();
        VoiceShaper shaper = new();
        readonly VoiceSpeaker[] speakers = new VoiceSpeaker[RoomRules.MaxSeats];
        readonly HashSet<string> muted = new();
        int framesIn;

        internal bool Sending { get; private set; }
        /// <summary>Kendi mikrofonunun düzeyi, 0–1.</summary>
        internal float Level { get; private set; }
        /// <summary>Ses sayfası açıkken mikrofon ölçülür, kimseye gitmez.</summary>
        internal bool Testing;
        internal bool Missing => failed;
        Settings Prefs => app.settings;

        internal static VoiceChat Attach(Bootstrap app)
        {
            var v = app.gameObject.AddComponent<VoiceChat>();
            v.app = app;
            v.test = Array.IndexOf(Environment.GetCommandLineArgs(), "-okeyVoiceTest") >= 0;
            return v;
        }

        /// <summary>Masada benden başka bir insan var mı?</summary>
        internal bool Company => TableCompany || TownCompany;

        /// <summary>Ortak mahallede, masa dışında ya da botlarla otururken yakında bir arkadaş var mı?</summary>
        static bool TownCompany => TownLife.On && TownLife.Current.Near;

        bool TableCompany
        {
            get
            {
                var v = app.View;
                if (!app.link || v?.chairs == null) return false;
                for (int s = 0; s < v.chairs.Length; s++) if (s != v.me && v.chairs[s] is { bot: false } c && !string.IsNullOrEmpty(c.name) && c.away == 0) return true;
                return false;
            }
        }

        internal bool Muted(string name) => muted.Contains(name ?? "");
        internal void Mute(string name, bool on)
        {
            if (on) muted.Add(name ?? ""); else muted.Remove(name ?? "");
        }

        /// <summary>Koltuktaki sesin düzeyi: ağız hareketi ve konuşan göstergesi buna bakar.</summary>
        internal float LevelOf(int seat) => (uint)seat < speakers.Length && speakers[seat] ? speakers[seat].Level : 0;

        static bool Writing => EventSystem.current && EventSystem.current.currentSelectedGameObject is { } o && o && o.GetComponent<InputField>();

        void Update()
        {
            bool company = Company;
            int mode = Prefs.voiceMode;
            bool held = company && mode == Push && !Writing && Keyboard.current?.zKey.isPressed == true && (Application.isFocused || Interface.IgnoreFocus);
            if (held || Testing || company && mode == Open) lastWanted = Time.unscaledTime;
            bool listen = Testing || company && mode == Open || company && mode == Push && Time.unscaledTime - lastWanted < MicLinger;
            if (test && company) { Fake(); }
            else if (listen) Listen(held || company && mode == Open && !Testing, mode); else Close();
            app.ui?.VoicePills(this);
        }

        void LateUpdate()
        {
            for (int s = 0; s < speakers.Length; s++)
            {
                var sp = speakers[s];
                if (!sp) continue;
                bool here = app.board != null && app.View?.playing == true;
                sp.Place(here ? app.board.HeadWorld(s) : app.ui != null && app.ui.Camera ? app.ui.Camera.transform.position : Vector3.zero, here, Prefs.voiceVolume);
                if (!app.link) { Destroy(sp.gameObject); speakers[s] = null; }
            }
            if (town.Count == 0) return;
            if (!TownLife.On)
            {
                foreach (var sp in town.Values) Destroy(sp.gameObject);
                town.Clear();
                return;
            }
            foreach (var (m, sp) in town)
            {
                var who = TownLife.Current.Person(m);
                bool seen = who is { Shown: true };
                sp.Place(seen ? who.Mouth : TownLife.Current.Spot(m), true, Prefs.voiceVolume);
            }
        }

        void OnDisable() => Close();

        // ---------- Giden ses ----------

        void Listen(bool talk, int mode)
        {
            if (!mic && !OpenMic()) return;
            int at = Microphone.GetPosition(device);
            if (at < 0 || !Microphone.IsRecording(device)) { Close(); return; }
            int n = (at - readAt + mic.samples) % mic.samples;
            if (n == 0) { return; }
            if (raw.Length != n * mic.channels) raw = new float[n * mic.channels];
            mic.GetData(raw, readAt);
            readAt = at;
            double step = mic.frequency / (double)VoiceCodec.Rate;
            for (int i = 0; i < n; i++)
            {
                float s = 0;
                for (int c = 0; c < mic.channels; c++) s += raw[i * mic.channels + c];
                s /= mic.channels;
                // Aygıt 16 kHz vermiyorsa araya düz çizgi çekilerek çevrilir.
                while (slip < 1) { Sample(prior + (s - prior) * (float)slip, talk, mode); slip += step; }
                slip -= 1;
                prior = s;
            }
        }

        void Sample(float s, bool talk, int mode)
        {
            frame[filled++] = s;
            if (filled < frame.Length) return;
            filled = 0;
            shaper.Run(frame);
            bool speech = gate.Feed(frame);
            Level = Mathf.Lerp(Level, Mathf.Clamp01(gate.Level * 5), .5f);
            if (mode == Open) talk &= speech;
            if (talk) tail = 5; else if (tail > 0) tail--;            // tuş bırakılınca son hece yutulmaz
            if (tail > 0 && !Testing) { Sending = true; Out(seq++, VoiceCodec.Encode(frame, ref index)); }
            else Hush();
        }

        void Hush()
        {
            if (!Sending) return;
            Sending = false;
            for (int i = 0; i < 2; i++) Out(seq, Array.Empty<byte>()); // söz bitti
        }

        // Masada arkadaş varsa masanın, yoksa mahallenin hattı kullanılır.
        void Out(byte number, byte[] data)
        {
            if (TableCompany || !TownLife.On) { if (app.link) app.link.VoiceRpc(number, data); }
            else TownLife.Current.Speak(number, data);
        }

        bool OpenMic()
        {
            var all = Microphone.devices;
            failed = all.Length == 0;
            if (failed) return false;
            device = Array.IndexOf(all, Prefs.micDevice) >= 0 ? Prefs.micDevice : null;
            Microphone.GetDeviceCaps(device, out int low, out int high);
            int rate = low == 0 && high == 0 || low <= VoiceCodec.Rate && VoiceCodec.Rate <= high ? VoiceCodec.Rate : high;
            mic = Microphone.Start(device, true, 1, rate);
            failed = !mic;
            readAt = filled = 0;
            slip = 0;
            gate = new();
            shaper = new();
            return mic;
        }

        internal void Close()
        {
            if (app) Hush();
            Level = 0;
            tail = 0;
            if (!mic) return;
            Microphone.End(device);
            Destroy(mic);
            mic = null;
        }

        // Deneme: mikrofon yerine heceye benzeyen bir ses gönderilir.
        void Fake()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (testAt < now - 1) testAt = now;
            while (testAt < now)
            {
                for (int i = 0; i < frame.Length; i++)
                {
                    double t = testAt + i / (double)VoiceCodec.Rate;
                    frame[i] = (float)(Math.Sin(t * 2 * Math.PI * 190) * .22 + Math.Sin(t * 2 * Math.PI * 570) * .12) * Mathf.Abs(Mathf.Sin((float)(t % 100) * 9));
                }
                testAt += VoiceCodec.Frame / (double)VoiceCodec.Rate;
                Sending = true;
                Out(seq++, VoiceCodec.Encode(frame, ref index));
            }
        }

        // ---------- Gelen ses ----------

        readonly Dictionary<int, VoiceSpeaker> town = new();       // mahalledeki arkadaşların sesi, üye sırasıyla

        internal float TownLevel(int member) => town.TryGetValue(member, out var sp) ? sp.Level : 0;

        internal void HearTown(int member, int number, byte[] data)
        {
            if (Prefs.voiceMode == Off && !test || Muted(TownLife.Current.NameOf(member))) return;
            if (data.Length == 0) { if (town.TryGetValue(member, out var done)) done.Buffer.Finish(); return; }
            if (data.Length != VoiceCodec.Packed || !VoiceCodec.Decode(data, heard)) return;
            if (test && ++framesIn % 50 == 0) Debug.Log($"OKEY mahalle ses üye={member} kare={framesIn}");
            if (!town.TryGetValue(member, out var sp)) town[member] = sp = VoiceSpeaker.Create(transform, 100 + member);
            sp.Buffer.Push(number, heard);
        }

        internal void Hear(int seat, int number, byte[] data)
        {
            var v = app.View;
            if ((uint)seat >= speakers.Length || v?.chairs == null || seat >= v.chairs.Length || seat == v.me) return;
            if (Prefs.voiceMode == Off && !test || Muted(v.chairs[seat].name)) return;
            if (data.Length == 0) { if (speakers[seat]) speakers[seat].Buffer.Finish(); return; }
            if (!VoiceCodec.Decode(data, heard)) return;
            if (test && ++framesIn % 50 == 0) Debug.Log($"OKEY voice heard seat={seat} frames={framesIn}");
            if (!speakers[seat]) speakers[seat] = VoiceSpeaker.Create(transform, seat);
            speakers[seat].Buffer.Push(number, heard);
        }
    }

    // Bir koltuğun hoparlörü: sürekli 1 çalan kaynağın sesi, ses iş parçacığında tampondan gelen örnekle çarpılır.
    internal sealed class VoiceSpeaker : MonoBehaviour
    {
        internal readonly VoiceBuffer Buffer = new();
        static AudioClip ones;
        AudioSource source;
        int rate;
        float[] mono = new float[2048];
        volatile float level, gain = 1;
        internal float Level => level;

        internal static VoiceSpeaker Create(Transform parent, int seat)
        {
            var go = new GameObject("Konuşma " + seat);
            go.transform.SetParent(parent, false);
            return go.AddComponent<VoiceSpeaker>();
        }

        void Awake()
        {
            rate = AudioSettings.outputSampleRate;
            if (!ones)
            {
                ones = AudioClip.Create("Bir", rate, 1, rate, false);
                var data = new float[rate];
                for (int i = 0; i < rate; i++) data[i] = 1;
                ones.SetData(data, 0);
            }
            source = gameObject.AddComponent<AudioSource>();
            source.clip = ones;
            source.loop = true;
            source.dopplerLevel = 0;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 2.5f;
            source.maxDistance = 22;
            source.priority = 0;
            source.Play();
        }

        internal void Place(Vector3 at, bool space, float volume)
        {
            transform.position = at;
            source.spatialBlend = space ? .8f : 0;
            gain = volume * 1.4f;
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            int n = data.Length / channels;
            if (mono.Length < n) mono = new float[n];
            bool any = Buffer.Pull(mono, n, rate);
            double sum = 0;
            for (int i = 0, k = 0; i < n; i++)
            {
                float s = mono[i] * gain;
                sum += s * s;
                for (int c = 0; c < channels; c++, k++) data[k] = Math.Max(-1, Math.Min(1, data[k] * s));
            }
            float now = any ? (float)Math.Min(1, Math.Sqrt(sum / Math.Max(1, n)) * 4) : 0;
            level += (now - level) * .4f;
        }
    }
}
