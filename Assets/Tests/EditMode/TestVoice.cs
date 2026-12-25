using System;
using NUnit.Framework;
using Okey.Core.Voice;

namespace Okey.Tests
{
    public class TestVoice
    {
        static float[] Tone(double hz, double loud, int from = 0)
        {
            var f = new float[VoiceCodec.Frame];
            for (int i = 0; i < f.Length; i++) f[i] = (float)(loud * Math.Sin(2 * Math.PI * hz * (from + i) / VoiceCodec.Rate));
            return f;
        }

        [Test]
        public void CodecKeepsTheVoice()
        {
            int index = 0;
            double signal = 0, noise = 0;
            var back = new float[VoiceCodec.Frame];
            for (int n = 0; n < 12; n++)
            {
                var f = Tone(310, .4, n * VoiceCodec.Frame);
                for (int i = 0; i < f.Length; i++) f[i] += (float)(.12 * Math.Sin(2 * Math.PI * 1730 * (n * f.Length + i) / VoiceCodec.Rate));
                var data = VoiceCodec.Encode(f, ref index);
                Assert.AreEqual(VoiceCodec.Packed, data.Length);
                Assert.IsTrue(VoiceCodec.Decode(data, back));
                if (n == 0) continue;
                for (int i = 0; i < f.Length; i++) { signal += f[i] * f[i]; noise += (f[i] - back[i]) * (f[i] - back[i]); }
            }
            Assert.Greater(10 * Math.Log10(signal / noise), 20);
        }

        [Test]
        public void CodecRefusesBrokenPackets()
        {
            var back = new float[VoiceCodec.Frame];
            Assert.IsFalse(VoiceCodec.Decode(null, back));
            Assert.IsFalse(VoiceCodec.Decode(new byte[10], back));
            var bad = new byte[VoiceCodec.Packed];
            bad[2] = 200;
            Assert.IsFalse(VoiceCodec.Decode(bad, back));
            Assert.Throws<ArgumentException>(() => { int i = 0; VoiceCodec.Encode(new float[5], ref i); });
            // Rastgele içerik taşmaz.
            var random = new Random(4);
            for (int n = 0; n < 50; n++)
            {
                random.NextBytes(bad);
                bad[2] = (byte)random.Next(89);
                Assert.IsTrue(VoiceCodec.Decode(bad, back));
                foreach (float s in back) Assert.That(s, Is.InRange(-1f, 1f));
            }
        }

        [Test]
        public void GateOpensForSpeechOnly()
        {
            var gate = new VoiceGate();
            for (int i = 0; i < 40; i++) Assert.IsFalse(gate.Feed(Tone(120, .006)), "uğultu");
            Assert.IsTrue(gate.Feed(Tone(300, .15)));
            int open = 0;
            while (gate.Feed(Tone(120, .004)) && open < 50) open++;
            Assert.That(open, Is.InRange(5, 12), "söz sonu payı");
            // Yüksek uğultuya alışır.
            for (int i = 0; i < 400; i++) gate.Feed(Tone(120, .03));
            Assert.IsFalse(gate.Feed(Tone(120, .03)));
        }

        [Test]
        public void ShaperLiftsQuietVoicesAndNeverClips()
        {
            var shaper = new VoiceShaper();
            float[] f = null;
            for (int i = 0; i < 120; i++) shaper.Run(f = Tone(300, .06, i * VoiceCodec.Frame));
            float peak = 0;
            foreach (float s in f) peak = Math.Max(peak, Math.Abs(s));
            Assert.Greater(peak, .2f);
            shaper.Run(f = Tone(300, 1));
            foreach (float s in f) Assert.That(s, Is.InRange(-1f, 1f));
        }

        [Test]
        public void BufferWaitsThenFlowsInOrder()
        {
            var b = new VoiceBuffer();
            var into = new float[480];
            var ones = new float[VoiceCodec.Frame];
            for (int i = 0; i < ones.Length; i++) ones[i] = .5f;
            b.Push(250, ones);
            Assert.IsFalse(b.Pull(into, into.Length, 48000), "az birikince beklenir");
            b.Push(251, ones);
            b.Push(252, ones);
            Assert.IsTrue(b.Pull(into, into.Length, 48000));
            int had = b.Count;
            b.Push(251, ones);
            Assert.AreEqual(had, b.Count, "eski kare atılır");
            b.Push(254, ones);
            Assert.AreEqual(had + 2 * VoiceCodec.Frame, b.Count, "kaybolan kare sessiz geçer");
            for (int i = 0; i < 40; i++) b.Push((255 + i) % 256, ones);
            Assert.LessOrEqual(b.Count, VoiceCodec.Frame * 9);
            for (int i = 0; i < 60; i++) b.Pull(into, into.Length, 48000);
            Assert.AreEqual(0, b.Count);
            Assert.IsFalse(b.Pull(into, into.Length, 48000));
            Assert.Less(Math.Abs(into[into.Length - 1]), .05f);
        }

        [Test]
        public void ShortWordIsNotSwallowed()
        {
            var b = new VoiceBuffer();
            var into = new float[1024];
            b.Push(0, Tone(300, .4));
            Assert.IsFalse(b.Pull(into, into.Length, 48000));
            b.Finish();
            Assert.IsTrue(b.Pull(into, into.Length, 48000));
        }

        [Test]
        public void MeterStopsFloods()
        {
            var m = new VoiceMeter();
            int passed = 0;
            for (int i = 0; i < 300; i++) if (m.Pass(1 + i * .001f)) passed++;
            Assert.Less(passed, 25);
            passed = 0;
            for (int i = 0; i < 100; i++) if (m.Pass(10 + i * .04f)) passed++;
            Assert.AreEqual(100, passed);
        }
    }
}
