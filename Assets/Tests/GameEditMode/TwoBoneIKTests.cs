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
    }
}
