using System;

namespace Okey.Core.Voice
{
    /// <summary>
    /// Masadaki sesin sıkıştırması: 16 kHz tek kanal, örnek başına 4 bit (IMA ADPCM). Her kare kendi başına açılır,
    /// yolda kaybolan kare sonrakini bozmaz.
    /// </summary>
    public static class VoiceCodec
    {
        public const int Rate = 16000, Frame = 640, Header = 3;      // 40 ms
        public const int Packed = Header + Frame / 2;
        /// <summary>Saniyede en çok bu kadar kare gelir; fazlası atılır.</summary>
        public const int PerSecond = Rate / Frame;

        static readonly int[] steps =
        {
            7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143, 157, 173, 190, 209, 230,
            253, 279, 307, 337, 371, 408, 449, 494, 544, 598, 658, 724, 796, 876, 963, 1060, 1166, 1282, 1411, 1552, 1707, 1878, 2066, 2272, 2499, 2749, 3024, 3327,
            3660, 4026, 4428, 4871, 5358, 5894, 6484, 7132, 7845, 8630, 9493, 10442, 11487, 12635, 13899, 15289, 16818, 18500, 20350, 22385, 24623, 27086, 29794, 32767
        };
        static readonly int[] moves = { -1, -1, -1, -1, 2, 4, 6, 8 };

        static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;

        /// <summary>Bir kareyi (−1..1 arası 640 örnek) paketler. index kareler arasında taşınır, sıfırla başlar.</summary>
        public static byte[] Encode(float[] frame, ref int index)
        {
            if (frame == null || frame.Length != Frame) throw new ArgumentException("Kare 640 örnek olmalı.");
            var data = new byte[Packed];
            int guess = Clamp((int)(frame[0] * 32767), -32768, 32767);
            index = Clamp(index, 0, steps.Length - 1);
            data[0] = (byte)(guess & 255);
            data[1] = (byte)(guess >> 8 & 255);
            data[2] = (byte)index;
            for (int i = 0; i < Frame; i++)
            {
                int sample = Clamp((int)(frame[i] * 32767), -32768, 32767), step = steps[index], off = sample - guess, code = 0;
                if (off < 0) { code = 8; off = -off; }
                int move = step >> 3;
                if (off >= step) { code |= 4; off -= step; move += step; }
                if (off >= step >> 1) { code |= 2; off -= step >> 1; move += step >> 1; }
                if (off >= step >> 2) { code |= 1; move += step >> 2; }
                guess = Clamp((code & 8) != 0 ? guess - move : guess + move, -32768, 32767);
                index = Clamp(index + moves[code & 7], 0, steps.Length - 1);
                data[Header + i / 2] |= (byte)(i % 2 == 0 ? code : code << 4);
            }
            return data;
        }

        /// <summary>Paketi açar. Bozuk ya da yabancı paket false döner.</summary>
        public static bool Decode(byte[] data, float[] into)
        {
            if (data == null || data.Length != Packed || into == null || into.Length != Frame || data[2] >= steps.Length) return false;
            int guess = (short)(data[0] | data[1] << 8), index = data[2];
            for (int i = 0; i < Frame; i++)
            {
                int code = data[Header + i / 2] >> (i % 2 == 0 ? 0 : 4) & 15, step = steps[index], move = step >> 3;
                if ((code & 4) != 0) move += step;
                if ((code & 2) != 0) move += step >> 1;
                if ((code & 1) != 0) move += step >> 2;
                guess = Clamp((code & 8) != 0 ? guess - move : guess + move, -32768, 32767);
                index = Clamp(index + moves[code & 7], 0, steps.Length - 1);
                into[i] = guess / 32768f;
            }
            return true;
        }
    }

    /// <summary>Açık mikrofonda konuşma algılama: odanın uğultusunu öğrenir, üstüne çıkınca açılır, susunca biraz bekleyip kapanır.</summary>
    public sealed class VoiceGate
    {
        const int Hang = 9;                                          // sustuktan sonra 360 ms açık kalır, söz sonu yutulmaz
        float floor = .006f;
        int left;
        public float Level { get; private set; }
        public bool Open => left > 0;

        public bool Feed(float[] frame)
        {
            double sum = 0;
            foreach (float s in frame) sum += s * s;
            Level = (float)Math.Sqrt(sum / Math.Max(1, frame.Length));
            bool speech = Level > Math.Max(.010f, floor * 3.2f);
            // Uğultu çabuk iner, yavaş yükselir: konuşma tabanı yukarı çekemez.
            floor += (Level - floor) * (Level < floor ? .2f : speech ? .002f : .03f);
            if (speech) left = Hang; else if (left > 0) left--;
            return Open;
        }
    }

    /// <summary>Sesi dinlenir hâle getirir: masa gürültüsünün altını keser, alçak konuşanı yükseltir, tepeyi yumuşatır.</summary>
    public sealed class VoiceShaper
    {
        float last, low, gain = 1;

        public void Run(float[] frame)
        {
            float peak = 0;
            for (int i = 0; i < frame.Length; i++)
            {
                float s = frame[i];
                low = .965f * (low + s - last);                      // ~90 Hz altı kesilir
                last = s;
                frame[i] = low;
                peak = Math.Max(peak, Math.Abs(low));
            }
            float want = peak < .02f ? gain : Math.Min(6, Math.Max(.6f, .5f / peak));
            float from = gain;
            gain += (want - gain) * (want < gain ? .5f : .06f);
            for (int i = 0; i < frame.Length; i++)
            {
                float s = frame[i] * (from + (gain - from) * i / frame.Length);
                frame[i] = s > .7f ? .7f + (s - .7f) / (1 + (s - .7f) * 3) : s < -.7f ? -.7f + (s + .7f) / (1 - (s + .7f) * 3) : s;
                frame[i] = Math.Max(-1, Math.Min(1, frame[i]));
            }
        }
    }

    /// <summary>
    /// Gelen kareler ağda düzensiz varır; ses bu tampondan düzenli akar. Yazan oyun iş parçacığı, okuyan ses iş parçacığıdır.
    /// </summary>
    public sealed class VoiceBuffer
    {
        const int Room = VoiceCodec.Rate;                            // en çok bir saniye
        public const int Lead = VoiceCodec.Frame * 3;                // başlamadan önce 120 ms birikir
        const int Most = VoiceCodec.Frame * 9;                       // 360 ms'den fazlası atılır, gecikme büyümez
        readonly float[] ring = new float[Room];
        readonly object door = new object();
        int read, count, next = -1;
        bool flowing;
        double at;
        float a, b, fade;

        public int Count { get { lock (door) return count; } }

        /// <summary>seq 0–255 arası döner; eski ya da ikinci kez gelen kare atılır.</summary>
        public void Push(int seq, float[] frame)
        {
            lock (door)
            {
                if (next >= 0)
                {
                    int ahead = (seq - next + 256) % 256;
                    if (ahead >= 128) return;                         // geç kaldı
                    if (ahead is > 0 and <= 3 && flowing) for (int i = 0; i < ahead; i++) Write(null); // kaybolan kare sessiz geçer
                }
                next = (seq + 1) % 256;
                Write(frame);
                while (count > Most) { read = (read + VoiceCodec.Frame) % Room; count -= VoiceCodec.Frame; }
                if (count >= Lead) flowing = true;
            }
        }

        void Write(float[] frame)
        {
            for (int i = 0; i < VoiceCodec.Frame && count < Room; i++) { ring[(read + count) % Room] = frame == null ? 0 : frame[i]; count++; }
        }

        /// <summary>Konuşma bitti: elde kalan az da olsa çalınır.</summary>
        public void Finish() { lock (door) { if (count > 0) flowing = true; next = -1; } }

        /// <summary>into dizisini hoparlörün hızında doldurur. Ses yoksa sıfır yazar ve false döner.</summary>
        public bool Pull(float[] into, int length, int rate)
        {
            lock (door)
            {
                double step = VoiceCodec.Rate / (double)rate;
                bool any = false;
                for (int i = 0; i < length; i++)
                {
                    at += step;
                    while (at >= 1)
                    {
                        at -= 1;
                        a = b;
                        if (flowing && count > 0) { b = ring[read]; read = (read + 1) % Room; count--; }
                        else { flowing = false; b = 0; }
                    }
                    fade += ((flowing ? 1 : 0) - fade) * .02f;        // başlarken ve biterken çıtlamaz
                    into[i] = (float)(a + (b - a) * at) * fade;
                    any |= flowing;
                }
                return any;
            }
        }
    }

    /// <summary>Sunucunun kapısı: bir koltuk saniyede kaldırılabilecek kadar kare gönderebilir.</summary>
    public sealed class VoiceMeter
    {
        float tokens = 12, last;
        public bool Pass(float now)
        {
            tokens = Math.Min(12, tokens + (now - last) * VoiceCodec.PerSecond * 1.3f);
            last = now;
            if (tokens < 1) return false;
            tokens--;
            return true;
        }
    }
}
