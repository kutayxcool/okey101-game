using NUnit.Framework;
using UnityEngine;
using Okey.Game;
using Okey.Game.Audio;

namespace Okey.Tests
{
    public class AtmosphereAndAudioTests
    {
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
    }
}
