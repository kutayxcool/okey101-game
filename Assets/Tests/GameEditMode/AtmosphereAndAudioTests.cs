using NUnit.Framework;
using UnityEngine;
using Okey.Core;
using Okey.Game;
using Okey.Game.Audio;

namespace Okey.Tests
{
    public class AtmosphereAndAudioTests
    {
        [Test]
        public void RelayTableCodeIsNormalizedAndValidated()
        {
            Assert.AreEqual("K7M2P9", RelayConnector.NormalizeCode("  k7m 2p9 \n"));
            Assert.True(RelayConnector.LooksLikeCode("K7M2P9"));
            Assert.False(RelayConnector.LooksLikeCode("K7-2"));
            Assert.False(RelayConnector.LooksLikeCode(""));
            Assert.AreEqual(3, RelayConnector.MaxRemotePlayers);
        }

        [Test]
        public void AudioVoiceLimiterPreventsOverlappingChaos()
        {
            var limiter = new AudioVoiceLimiter(minIntervalSeconds: 0.055f, windowSeconds: 0.35f, maxVoicesInWindow: 3);

            Assert.True(limiter.TryAcquire(1.00f));
            Assert.False(limiter.TryAcquire(1.02f), "Should throttle rapid clicks within minInterval");
            Assert.True(limiter.TryAcquire(1.06f));
            Assert.True(limiter.TryAcquire(1.12f));
            Assert.False(limiter.TryAcquire(1.18f), "Should cap concurrent voices within sliding window");
            Assert.True(limiter.TryAcquire(1.40f), "Should allow again once earliest voice exits sliding window");
        }

        [Test]
        public void CemalDayiNpcCompletesFullServeAndReturnCycle()
        {
            var root = new GameObject("TestRoom").transform;
            try
            {
                var cemal = new CemalDayiNpc(root);
                Assert.AreEqual(CemalState.WaitingInShadows, cemal.State);

                cemal.RequestServiceForSeat(2);
                Assert.AreEqual(CemalState.WalkingToSeat, cemal.State);
                Assert.AreEqual(2, cemal.TargetSeat);

                bool reachedServing = false;
                bool returnedToShadows = false;
                for (int step = 0; step < 300; step++)
                {
                    cemal.Tick(0.1f, null);
                    if (cemal.State == CemalState.ServingTea) reachedServing = true;
                    if (reachedServing && cemal.State == CemalState.WaitingInShadows)
                    {
                        returnedToShadows = true;
                        break;
                    }
                }

                Assert.True(reachedServing, "Cemal Dayı should walk to the table and serve tea");
                Assert.True(returnedToShadows, "Cemal Dayı should walk back into the shadows after serving");
            }
            finally
            {
                Object.DestroyImmediate(root.gameObject);
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void CemalDayiWalksForwardAroundPerimeterWithoutTableClippingAndTriggersRefill(int seat)
        {
            var root = new GameObject("TestRoomPerimeter").transform;
            try
            {
                int servedSeat = -1;
                int servedRemark = -99;
                var cemal = new CemalDayiNpc(root, (s, r) => { servedSeat = s; servedRemark = r; });

                // Verify tray/tea prop sits in front of Cemal Dayı (+forward), never behind him.
                Vector3 toTray = cemal.TeaWorld - root.TransformPoint(cemal.LocalPosition + Vector3.up * 1.1f);
                toTray.y = 0f;
                Vector3 fwdFlat = cemal.Forward;
                fwdFlat.y = 0f;
                Assert.Greater(Vector3.Dot(fwdFlat.normalized, toTray.normalized), 0.25f,
                    "Tea tray must be in front of Cemal Dayı's forward direction.");

                cemal.RequestServiceForSeat(seat);
                Vector3 prev = cemal.LocalPosition;

                for (int step = 0; step < 360; step++)
                {
                    cemal.Tick(0.08f, null);
                    Vector3 cur = cemal.LocalPosition;

                    // Okey table outer frame is ±1.28m and chairs sit up to ~1.95m; Cemal must stay outside >= 2.15m radius!
                    float radialDist = new Vector2(cur.x, cur.z).magnitude;
                    Assert.GreaterOrEqual(radialDist, 2.15f,
                        $"Cemal Dayı clipped too close to table/chairs for seat {seat}: pos={cur}, r={radialDist:F2}");

                    Vector3 move = cur - prev;
                    move.y = 0f;
                    if (move.sqrMagnitude > 0.0015f)
                    {
                        Vector3 fwd = cemal.Forward;
                        fwd.y = 0f;
                        Assert.Greater(Vector3.Dot(fwd.normalized, move.normalized), 0.35f,
                            $"Cemal Dayı must face his movement direction (never walk backwards) on seat {seat}.");
                    }

                    prev = cur;
                    if (servedSeat == seat && cemal.State == CemalState.WaitingInShadows)
                        break;
                }

                Assert.AreEqual(seat, servedSeat, "Cemal Dayı must trigger tea refill callback for target seat");
                Assert.GreaterOrEqual(servedRemark, 0, "First tea service should emit a coffeehouse remark index");
            }
            finally
            {
                Object.DestroyImmediate(root.gameObject);
            }
        }

        [Test]
        public void RadioMusicFolderIsCreatedInsideGameDirectoryAndMatchHandlesServeTeaAndRadio()
        {
            Radio.EnsureMusicFolder();
            Assert.True(System.IO.Directory.Exists(Radio.MusicFolderPath),
                "Dedicated RadioMusic folder must be created automatically");
            StringAssert.EndsWith("RadioMusic", Radio.MusicFolderPath);

            // Verify Match handles ServeTea (refilling sip -> 0) and allows any seat to operate Radio.
            Snapshot latest = null;
            GameEvent? teaEvt = null;
            var sink = new TestSink(s => latest = s, e => { if (e.Kind == Okey.Core.EventKind.TeaServed) teaEvt = e; });
            var match = new Match(sink, Okey.Core.RuleMode.Strict, Okey.Core.Bot.Difficulty.Normal, new System.Random(123));
            Assert.True(match.Join(0, "Kurucu", 0));
            Assert.True(match.Join(1, "Misafir", 1));
            match.Handle(0, new Command { kind = Intent.Start });

            // Consume tea on seat 1, then have host report Cemal Dayı's ServeTea.
            match.Handle(1, new Command { kind = Intent.Prop, value = (int)PropState.TeaHand });
            match.Handle(1, new Command { kind = Intent.Prop, value = (int)PropState.TeaMouth });
            sink.Now = 2.5f;
            match.Handle(1, new Command { kind = Intent.Prop, value = (int)PropState.TeaHand });
            Assert.Greater(latest.chairs[1].sip, 0);

            match.Handle(0, new Command { kind = Intent.ServeTea, seat = 1, value = 2 });
            Assert.Zero(latest.chairs[1].sip, "ServeTea must refill the target seat's tea glass to full (sip == 0)");
            Assert.True(teaEvt.HasValue);
            Assert.AreEqual(2, teaEvt.Value.MeldIndex);

            // Non-host player (seat 1) can change radio channel & volume.
            match.Handle(1, new Command { kind = Intent.Radio, value = 0, x = 0.72f, z = 4f });
            Assert.AreEqual(0, latest.radioChannel);
            Assert.AreEqual(0.72f, latest.radioVolume, 0.01f);
        }

        [TestCase(8, false)]
        [TestCase(16, false)]
        [TestCase(12, true)]
        [TestCase(20, true)]
        public void PistiDealTimingMatchesActiveDealAudioDuration(int cards, bool initialDeal)
        {
            CardTable.ComputeDealTiming(cards, initialDeal, out float step, out float flight, out float pitch, out float total);
            Assert.Greater(step, 0.05f);
            Assert.GreaterOrEqual(flight, 0.30f);
            Assert.GreaterOrEqual(total, 1.45f, "Kart dağıtma animasyonu çok kısa olmamalı.");
            float activeAudioLen = (CardTable.DealTrimEnd - CardTable.DealTrimStart) / pitch;
            Assert.LessOrEqual(activeAudioLen, total + 0.05f, "Deal.wav sesi dağıtım animasyonundan uzun kalmamalı.");
            Assert.GreaterOrEqual(activeAudioLen, total - 0.25f, "Deal.wav sesi animasyon süresini kapsamalı.");
        }

        [Test]
        public void CardTableTrimClipExtractsExactActiveWindow()
        {
            const int sr = 48000;
            var src = AudioClip.Create("MockShuffle", sr * 3, 1, sr, false);
            try
            {
                var samples = new float[sr * 3];
                for (int i = sr; i < sr * 2; i++) samples[i] = 0.5f;
                src.SetData(samples, 0);

                var trimmed = CardTable.TrimClip(src, CardTable.ShuffleTrimStart, CardTable.ShuffleTrimEnd, "MockTrim");
                Assert.NotNull(trimmed);
                Assert.AreNotSame(src, trimmed);
                float expected = CardTable.ShuffleTrimEnd - CardTable.ShuffleTrimStart;
                Assert.AreEqual(expected, trimmed.length, 0.02f);
                Object.DestroyImmediate(trimmed);
            }
            finally
            {
                Object.DestroyImmediate(src);
            }
        }

        sealed class TestSink : IMatchOutput
        {
            readonly System.Action<Snapshot> onDeliver;
            readonly System.Action<GameEvent> onEvent;
            public float Now { get; set; }
            public TestSink(System.Action<Snapshot> onDeliver, System.Action<GameEvent> onEvent)
            {
                this.onDeliver = onDeliver;
                this.onEvent = onEvent;
            }
            public void Deliver(ulong id, Snapshot state) => onDeliver?.Invoke(state);
            public void Animate(GameEvent e) => onEvent?.Invoke(e);
            public void Notify(ulong id, string message) { }
            public void Log(string message) { }
        }
    }
}
