using NUnit.Framework;
using Okey.Core.Career;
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

        [Test]
        public void Butun_semtlerde_gorusulur_nezarette_ve_baska_evde_gorusulmez()
        {
            TownPose At(CareerPlace place, byte flat = 0) => new() { Place = (byte)place, Flat = flat };
            Assert.That(At(CareerPlace.Home).With(At(CareerPlace.Meydan)), Is.True);
            Assert.That(At(CareerPlace.Meydan).With(At(CareerPlace.Home)), Is.True);
            Assert.That(At(CareerPlace.Home).With(At(CareerPlace.Fener)), Is.True);
            Assert.That(At(CareerPlace.Beylerbeyi).With(At(CareerPlace.RiskRich)), Is.True);
            Assert.That(At(CareerPlace.Home).With(At(CareerPlace.Cell)), Is.False);
            Assert.That(At(CareerPlace.Fener).With(At(CareerPlace.Fener)), Is.True);
            Assert.That(At(CareerPlace.Home, 1).With(At(CareerPlace.Home)), Is.False);
            Assert.That(At(CareerPlace.Home, 1).With(At(CareerPlace.Home, 2)), Is.False);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(9)]
        [TestCase(15)]
        public void Aracin_modeli_ev_sirasiyla_ayni_baytta_gider_bozuk_model_tasmaz(int model)
        {
            var bytes = new byte[TownPose.Size];
            new TownPose { Flags = TownPose.Riding | TownPose.Talking, Mount = (byte)model, Flat = 4 }.Write(bytes, 0);
            var got = TownPose.Read(bytes, 0);
            Assert.That(got.Ride, Is.EqualTo(Mathf.Min(model, CareerState.RideModels.Length - 1)));
            Assert.That(got.Flat, Is.EqualTo(4));
            Assert.That(got.Has(TownPose.Talking) && !got.Has(TownPose.Phone), Is.True);
            Assert.That(new TownPose { Flags = TownPose.Phone }.Ride, Is.EqualTo(-1));
        }
    }
}
