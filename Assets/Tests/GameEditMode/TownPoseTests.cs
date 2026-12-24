using NUnit.Framework;
using Okey.Game;
using UnityEngine;

namespace Okey.Tests
{
    // Ortak mahallede arkadaşın yeri: semtler evden kilometrelerce uzakta kurulu olabilir.
    public class TownPoseTests
    {
        [TestCase(0, -8.6f, 0)]
        [TestCase(-326.9f, 1.25f, 330.4f)]
        [TestCase(1204.55f, 0, 20)]
        [TestCase(-2013.07f, -7.4f, -1877.31f)]
        public void Uzak_semtteki_konum_bozulmadan_gider(float x, float y, float z)
        {
            var bytes = new byte[1 + 2 * TownPose.Size];
            var sent = new TownPose { Member = 2, Place = 3, Flat = 1, Flags = TownPose.Phone, At = new Vector3(x, y, z), Yaw = 271, Pitch = -12.5f };
            sent.Write(bytes, 1);
            sent.Write(bytes, 1 + TownPose.Size);
            foreach (int i in new[] { 1, 1 + TownPose.Size })
            {
                var got = TownPose.Read(bytes, i);
                Assert.That(Vector3.Distance(got.At, sent.At), Is.LessThan(.02f));
                Assert.That(Mathf.DeltaAngle(got.Yaw, sent.Yaw), Is.EqualTo(0).Within(.02f));
                Assert.That(got.Pitch, Is.EqualTo(-12.5f).Within(.02f));
                Assert.That((got.Member, got.Place, got.Flat, got.Flags), Is.EqualTo((sent.Member, sent.Place, sent.Flat, sent.Flags)));
            }
        }
    }
}
