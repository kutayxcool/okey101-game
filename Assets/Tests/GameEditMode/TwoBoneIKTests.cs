using NUnit.Framework;
using UnityEngine;
using Okey.Game;

namespace Okey.Tests
{
    public class TwoBoneIKTests
    {
        [TestCase(.4f, .4f)]
        [TestCase(2f, .58f)]
        [TestCase(.01f, .06f)]
        [TestCase(0f, .06f)]
        public void PreservesBoneLengthsAndClampsReach(float request, float expected)
        {
            var shoulder = new Vector3(.2f, 1.1f, -1.8f);
            var hint = new Vector3(.6f, -1, 0);
            var elbow = TwoBoneIK.Solve(shoulder, shoulder + Vector3.forward * request,
                hint, .32f, .26f, out var wrist);
            Assert.That((elbow - shoulder).magnitude, Is.EqualTo(.32f).Within(.0001f));
            Assert.That((wrist - elbow).magnitude, Is.EqualTo(.26f).Within(.0001f));
            Assert.That((wrist - shoulder).z, Is.EqualTo(expected).Within(.0001f));
            if (request == .4f)
            {
                Assert.Greater(elbow.x, shoulder.x);
                Assert.Less(elbow.y, shoulder.y);
            }
        }

        [TestCase(0f)]
        [TestCase(.25f)]
        public void CoincidentOrParallelHintStillGivesValidElbow(float distance)
        {
            var elbow = TwoBoneIK.Solve(Vector3.zero, Vector3.forward * distance,
                Vector3.forward, .3f, .3f, out var wrist);
            Assert.That(elbow.magnitude, Is.EqualTo(.3f).Within(.0001f));
            Assert.That((elbow - wrist).magnitude, Is.EqualTo(.3f).Within(.0001f));
        }

        [Test]
        public void SnapPointAlignsFlushSideBySideAndSkipsOccupiedSlots()
        {
            var frames = new[]
            {
                new Board.MeldFrame(0, new Vector3(0f, 0f, -.30f), Vector3.right, Vector3.forward, 1, .062f),
                new Board.MeldFrame(1, new Vector3(.062f, 0f, -.30f), Vector3.right, Vector3.forward, 1, .062f),
            };

            // Slightly above and right of the second tile -> snaps flush to exact same row & pitch.
            var p = Board.SnapPoint(new Vector3(.145f, 0f, -.265f), Vector3.right, Vector3.forward,
                1, frames, -1, out bool snapped);
            Assert.True(snapped);
            Assert.That(p.x, Is.EqualTo(.124f).Within(.0005f));
            Assert.That(p.z, Is.EqualTo(-.30f).Within(.0005f));

            // Slightly further away on same row -> aligns exact Z while preserving user's horizontal gap.
            var gap = Board.SnapPoint(new Vector3(.28f, 0f, -.275f), Vector3.right, Vector3.forward,
                3, frames, -1, out bool gapSnapped);
            Assert.True(gapSnapped);
            Assert.That(gap.x, Is.EqualTo(.28f).Within(.0005f));
            Assert.That(gap.z, Is.EqualTo(-.30f).Within(.0005f));

            // Far away on open felt -> stays completely free.
            var free = Board.SnapPoint(new Vector3(.65f, 0f, .45f), Vector3.right, Vector3.forward,
                1, frames, -1, out bool freeSnapped);
            Assert.False(freeSnapped);
            Assert.That(free.x, Is.EqualTo(.65f).Within(.0005f));
            Assert.That(free.z, Is.EqualTo(.45f).Within(.0005f));
        }

        [Test]
        public void ComputeHandBasisCurlsPurelyIntoPalmWithZeroSidewaysSplay()
        {
            foreach (float s in new[] { 1f, -1f })
            {
                // Exact Tools/Blender/eski/tailoring.py palm(t, u, v) formula in Unity coordinates for both Left (s=+1) and Right (s=-1).
                Vector3 Palm(float t, float u, float v)
                {
                    float a = .77f * u + .64f * v;
                    float b = .64f * u - .77f * v;
                    return new Vector3(s * (375f + .65f * t + .76f * a), 925f - .76f * t + .65f * a, -(-48f - .13f * t + b)) * .001f;
                }

                Assert.True(SeatedFigure.ComputeHandBasis(
                    Palm(0, 0, 0), Palm(76, -27, 0), Palm(76, 27, 0),
                    Palm(76, -9, 0), Palm(124.8f, -9.6f, -4f),
                    out var fwd, out var across, out var palmIn, out var curlWorld));

                // Unity left-handed rotation of fwd by +75 deg around curlWorld: cos*fwd + sin*Cross(curlWorld, fwd) -> Wait:
                // In Unity, AngleAxis(+a, k)*v = v*cos(a) + Cross(k, v)*sin(a) + k*Dot(k, v)*(1-cos(a))?
                // Check: k=+X (1,0,0), v=+Z (0,0,1) -> Cross(k, v) = (0,-1,0) = -Y! YES!
                float rad = 75f * Mathf.Deg2Rad;
                var curled = fwd * Mathf.Cos(rad) + Vector3.Cross(curlWorld, fwd) * Mathf.Sin(rad);
                // Pure inward curl toward palmIn with ZERO sideways drift along across!
                Assert.Greater(Vector3.Dot(curled, palmIn), .95f);
                Assert.That(Mathf.Abs(Vector3.Dot(curled, across)), Is.LessThan(.001f));
            }
        }

        [Test]
        public void RackClearanceLiftsHandOverRackOnDrawAndRetract()
        {
            // Istakanın üstünden geçerken (hem uzanırken hem geri çekilirken) el yüksekliği ıstaka üstünün (1.07 m) üzerinde kalmalı.
            var midReach = SeatedFigure.ClearRackTarget(new Vector3(.15f, .86f, -1.04f), new Vector3(0f, .86f, .05f), 1);
            Assert.GreaterOrEqual(midReach.y, 1.14f);

            var midRetract = SeatedFigure.ClearRackTarget(new Vector3(.20f, .88f, -1.04f), new Vector3(.45f, .84f, -1.37f), 1);
            Assert.GreaterOrEqual(midRetract.y, 1.14f);

            // Istakanın içinden geçen alçak segment tespit edilmeli, üstünden geçen temiz segment etmemeli.
            Assert.True(SeatedFigure.SegmentHitsRack(new Vector3(.24f, 1.26f, -1.80f), new Vector3(0f, .82f, .05f), out float deficit));
            Assert.Greater(deficit, 0f);
            Assert.False(SeatedFigure.SegmentHitsRack(new Vector3(.24f, 1.28f, -1.80f), new Vector3(.10f, 1.22f, -0.75f), out _));
        }
    }
}
