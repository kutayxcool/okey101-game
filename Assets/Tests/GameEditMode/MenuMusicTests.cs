using System;
using NUnit.Framework;
using UnityEngine;
using Okey.Game.Audio;

namespace Okey.Tests
{
    public class MenuMusicTests
    {
        sealed class StubMusicGenerator : IMenuMusicGenerator
        {
            public int SampleRate => 32000;
            public int Channels => 2;
            public float DurationSeconds => 1f;
            public float[] GenerateStereoSamples() => new float[SampleRate * Channels];
            public AudioClip GetOrCreateClip() => null;
        }

        [Test]
        public void KahvehaneMusicGeneratesValidNormalizedStereoLoop()
        {
            var gen = new KahvehaneMenuMusicGenerator();
            float[] samples = gen.GenerateStereoSamples();

            int expected = Mathf.RoundToInt(gen.DurationSeconds * gen.SampleRate) * gen.Channels;
            Assert.AreEqual(expected, samples.Length);

            float maxAbs = 0f;
            double energyL = 0d, energyR = 0d, diffEnergy = 0d;
            for (int i = 0; i < samples.Length; i += 2)
            {
                float l = samples[i];
                float r = samples[i + 1];
                Assert.False(float.IsNaN(l) || float.IsInfinity(l), "Left channel contains NaN/Infinity");
                Assert.False(float.IsNaN(r) || float.IsInfinity(r), "Right channel contains NaN/Infinity");
                maxAbs = Math.Max(maxAbs, Math.Max(Math.Abs(l), Math.Abs(r)));
                energyL += l * l;
                energyR += r * r;
                double d = l - r;
                diffEnergy += d * d;
            }

            Assert.Greater(maxAbs, 0.50f, "Generated music should be clearly audible");
            Assert.LessOrEqual(maxAbs, 1.0f, "Generated music must not clip above 1.0");
            Assert.Greater(energyL, 100d, "Left channel should have musical energy");
            Assert.Greater(energyR, 100d, "Right channel should have musical energy");
            Assert.Greater(diffEnergy, 1d, "Left and right channels should have genuine stereo image");
        }

        [Test]
        public void MenuMusicPlayerTracksMenuAndEnabledStates()
        {
            var go = new GameObject("TestMenuMusicPlayer");
            try
            {
                var player = go.AddComponent<MenuMusicPlayer>();
                player.Initialize(new StubMusicGenerator(), enabled: true);

                Assert.True(player.IsEnabled);
                Assert.False(player.IsMenuActive);

                player.SetMenuActive(true);
                Assert.True(player.IsMenuActive);

                player.SetEnabled(false);
                Assert.False(player.IsEnabled);

                player.SetMenuActive(false);
                Assert.False(player.IsMenuActive);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
