using NUnit.Framework;
using Okey.Core.Career;
using UnityEngine;

namespace Okey.Tests
{
    // Eski sürümün kaydı yeni alanları bilmez: açılınca kimse kendiliğinden dertli, izinli ya da kapıda olmamalı.
    public class CareerSaveTests
    {
        const string Old = "{\"money\":420000,\"day\":9,\"minute\":700,\"questsDone\":2,\"venues\":[{\"kind\":0,\"boughtDay\":3,\"rating\":70,\"staff\":[{\"name\":\"Selim Kaya\",\"job\":1,\"speed\":3,\"smile\":3,\"wage\":400,\"work\":120,\"since\":4}]}]}";

        [Test]
        public void OldSaveOpensWithCalmPeople()
        {
            var data = JsonUtility.FromJson<CareerData>(Old);
            var s = new CareerState(data);
            var w = s.Venues[0].D.staff[0];
            Assert.AreEqual(50, w.bond);
            Assert.AreEqual(-1, w.trouble);
            Assert.AreEqual(-1, w.lastTrouble);
            Assert.AreEqual(1, s.Venues[0].Crew.Count);
            Assert.AreEqual(0, s.Venues[0].Reviews.Count);
            Assert.AreEqual(1, s.Venues[0].ReviewDraw, 1e-4);
            Assert.IsFalse(s.Ringing);
            Assert.IsTrue(s.StoryOffered);
            Assert.AreEqual(-1, s.Venues[0].D.reviewDay);
        }

        [Test]
        public void NewFieldsSurviveTheSave()
        {
            var s = new CareerState(JsonUtility.FromJson<CareerData>(Old));
            s.TakeStory();
            s.Door.favour[2] = 6;
            s.Door.lent[3] = 700;
            var w = s.Venues[0].D.staff[0];
            (w.bond, w.trouble, w.backDay) = (81, 3, 11);
            s.Venues[0].D.reviews.Add(new ReviewData { who = "Ayşe K.", stars = 2, first = 2, cause = 2, item = 1 });
            var t = new CareerState(JsonUtility.FromJson<CareerData>(JsonUtility.ToJson(s.Data)));
            Assert.AreEqual(1, t.Story.step);
            Assert.IsTrue(t.GoodNeighbour(2));
            Assert.AreEqual(700, t.Door.lent[3]);
            w = t.Venues[0].D.staff[0];
            Assert.AreEqual((81, 3, 11), (w.bond, w.trouble, w.backDay));
            Assert.AreEqual(0, t.Venues[0].Crew.Count, "izindeki işçi salonda değildir");
            Assert.AreEqual(2, t.Venues[0].Reviews[0].stars);
        }

        [Test]
        public void OldSaveHasNoCellCupOrRival()
        {
            var s = new CareerState(JsonUtility.FromJson<CareerData>(Old));
            Assert.IsFalse(s.InCell);
            Assert.AreEqual(0, s.Cell.nights);
            Assert.IsFalse(s.TitleWeek);
            Assert.IsFalse(s.TitleReady);
            Assert.AreEqual(0, s.City.titles);
            Assert.IsFalse(s.RivalHere);
            Assert.AreEqual(50, s.RivalShare);
            Assert.AreEqual(1, s.RivalDraw, 1e-4);
            Assert.AreEqual(Bout.None, s.Bouting);
        }

        [Test]
        public void CupAndRivalSurviveTheSave()
        {
            var s = new CareerState(JsonUtility.FromJson<CareerData>(Old));
            s.Data.day = CareerState.TitleFirst - CareerState.TitleNotice - 1;
            s.SeedTitle(3);
            s.Morning(true);
            Assert.IsTrue(s.TitleWeek);
            Assert.IsTrue(s.JoinTitle());
            s.Rival.day = 9;
            s.Rival.share = 64;
            s.StartMove(RivalMove.Challenge, s.Venues[0]);
            s.Cell.nights = 2;
            var t = new CareerState(JsonUtility.FromJson<CareerData>(JsonUtility.ToJson(s.Data)));
            Assert.IsTrue(t.City.joined);
            CollectionAssert.AreEqual(s.City.names, t.City.names);
            CollectionAssert.AreEqual(s.City.wins, t.City.wins);
            Assert.AreEqual(s.TitleRival, t.TitleRival);
            Assert.AreEqual(RivalMove.Challenge, t.RivalPending);
            Assert.AreEqual((64, s.Rival.stake), (t.RivalShare, t.Rival.stake));
            Assert.AreEqual(2, t.Cell.nights);
        }
    }
}
