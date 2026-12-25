using System.Linq;
using NUnit.Framework;
using Okey.Core.Career;

namespace Okey.Tests
{
    public class TestCareerTv
    {
        static CareerState New() => new();

        static int Right(CareerState s) { s.QuizNow(out var order); return System.Array.IndexOf(order, 0); }

        [Test]
        public void EveryQuestionHasFourDifferentOptions()
        {
            Assert.GreaterOrEqual(Quiz.All.Length, 60);
            foreach (var q in Quiz.All)
            {
                Assert.AreEqual(4, q.Options.Length, q.Text);
                Assert.AreEqual(4, q.Options.Distinct().Count(), q.Text);
            }
            Assert.AreEqual(Quiz.All.Length, Quiz.All.Select(q => q.Text).Distinct().Count());
        }

        [Test]
        public void QuizIsOnceADay()
        {
            var s = New();
            Assert.IsTrue(s.CanQuiz);
            Assert.IsTrue(s.StartQuiz());
            Assert.IsFalse(s.StartQuiz());
            Assert.IsFalse(s.LeaveQuiz(), "hiç bilmeden çekilinmez");
            s.AnswerQuiz((Right(s) + 1) % 4, out _);
            Assert.IsFalse(s.QuizOpen);
            Assert.IsFalse(s.CanQuiz);
            s.Data.day++;
            Assert.IsTrue(s.CanQuiz);
        }

        [Test]
        public void FiveRightAnswersPayTheTopPrize()
        {
            var s = New();
            long money = s.Data.money;
            s.StartQuiz();
            for (int i = 0; i < CareerState.QuizMoney.Length; i++)
            {
                Assert.AreEqual(money, s.Data.money, "para yarışma bitince gelir");
                Assert.IsTrue(s.AnswerQuiz(Right(s), out _));
            }
            Assert.AreEqual(money + CareerState.QuizMoney[^1], s.Data.money);
            Assert.IsFalse(s.QuizOpen);
            Assert.AreEqual(1, s.Tv.champion);
            Assert.IsFalse(s.AnswerQuiz(0, out _), "biten yarışmaya cevap verilmez");
        }

        [TestCase(0, 0)]
        [TestCase(1, 0)]
        [TestCase(2, 250)]
        [TestCase(4, 250)]
        public void WrongAnswerKeepsOnlyTheSafePrize(int known, int paid)
        {
            var s = New();
            long money = s.Data.money;
            s.StartQuiz();
            for (int i = 0; i < known; i++) s.AnswerQuiz(Right(s), out _);
            int right = Right(s);
            Assert.IsFalse(s.AnswerQuiz((right + 2) % 4, out int correct));
            Assert.AreEqual(right, correct);
            Assert.AreEqual(money + paid, s.Data.money);
        }

        [Test]
        public void LeavingPaysTheLastStep()
        {
            var s = New();
            long money = s.Data.money;
            s.StartQuiz();
            for (int i = 0; i < 3; i++) s.AnswerQuiz(Right(s), out _);
            Assert.AreEqual(500, s.QuizHeld);
            Assert.IsTrue(s.LeaveQuiz());
            Assert.AreEqual(money + 500, s.Data.money);
            Assert.IsFalse(s.LeaveQuiz());
        }

        [Test]
        public void QuestionsDoNotRepeatForTwoWeeks()
        {
            var s = New();
            var seen = new System.Collections.Generic.HashSet<string>();
            for (int day = 0; day < 14; day++)
            {
                s.Tv.quizDay = day;
                for (s.Tv.step = 0; s.Tv.step < CareerState.QuizMoney.Length; s.Tv.step++) Assert.IsTrue(seen.Add(s.QuizNow(out _).Text), $"gün {day}, soru {s.Tv.step}");
            }
        }

        [Test]
        public void GoalsOnlyGrowAndDependOnTheMatchAlone()
        {
            int total = 0;
            for (int id = 0; id < 200; id++)
            {
                var m = new MatchDay(id);
                var was = m.GoalsAt(0);
                Assert.AreEqual((0, 0), was);
                for (int at = 0; at <= MatchDay.Length; at++)
                {
                    var now = m.GoalsAt(at);
                    Assert.LessOrEqual(now.home + now.away - was.home - was.away, 1, "bir dakikada bir gol");
                    Assert.IsTrue(now.home >= was.home && now.away >= was.away);
                    if (at is > 47 and < 62) Assert.AreEqual(was, now, "devre arasında gol olmaz");
                    was = now;
                }
                Assert.AreEqual(was, new MatchDay(id).GoalsAt(MatchDay.Length));
                total += was.home + was.away;
            }
            Assert.That(total / 200f, Is.InRange(1.6f, 3.6f), "maç başına gol");
        }
    }
}
