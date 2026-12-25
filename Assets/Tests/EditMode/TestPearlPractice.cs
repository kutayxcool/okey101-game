using NUnit.Framework;
using R = Okey.Core.Career.PearlPractice;
using Move = Okey.Core.Career.PearlPractice.Move;
using Step = Okey.Core.Career.PearlPractice.Step;

namespace Okey.Tests
{
    public class TestPearlPractice
    {
        static void Advance(R r, Move move = Move.Wait, float dt = .01f)
        {
            var start = r.Phase;
            for (int i = 0; i < 1000 && r.Phase == start; i++) r.Tick(dt, move);
            Assert.AreNotEqual(start, r.Phase);
        }

        static R Start(int level = 0)
        {
            var r = new R(level, 42);
            Advance(r);
            Assert.AreEqual(Step.Signal, r.Phase);
            return r;
        }

        static Move Away(R r) => r.Side < 0 ? Move.Right : Move.Left;

        [Test] public void HeldGuardFails()
        {
            var r = Start(4);
            Advance(r, Move.Guard);
            Assert.AreEqual(1, r.Rival);
        }

        [Test] public void GuardWindow()
        {
            var r = Start();
            while (r.Left > .23f) r.Tick(.01f, Move.Wait);
            Advance(r, Move.Guard);
            Assert.AreEqual(Step.Opening, r.Phase);
            Assert.IsFalse(r.Perfect);
        }

        [Test] public void LastMomentBonusAndScoreCap()
        {
            var r = Start();
            for (int i = 1; i <= 3; i++)
            {
                while (r.Left > .08f) r.Tick(.01f, Move.Wait);
                Advance(r, Move.Guard);
                Assert.IsTrue(r.Perfect);
                r.Tick(.01f, Move.Wait, 1);
                Advance(r);
                Assert.AreEqual(System.Math.Min(5, i * 2), r.Hero);
                Advance(r);
            }
            Assert.AreEqual(Step.Finished, r.Phase);
        }

        [Test] public void EarlyClickNotBuffered()
        {
            var r = Start();
            r.Tick(.02f, Away(r), 1);
            Advance(r, Away(r));
            Assert.AreEqual(Step.Opening, r.Phase);
            Advance(r);
            Assert.AreEqual(0, r.Hero + r.Rival);
        }

        [Test] public void BothDirectionsFailAndFinish()
        {
            var r = Start();
            for (int i = 0; i < 5; i++)
            {
                Advance(r, Move.Both);
                Advance(r);
            }
            Assert.AreEqual(Step.Finished, r.Phase);
            for (int i = 0; i < 400; i++) r.Tick(.02f, Move.Left, 1);
            Assert.AreEqual(5, r.Rival);
            Assert.AreEqual(0, r.Hero);
        }

        [Test] public void WrongDirectionFails()
        {
            var r = Start();
            Advance(r, r.Side > 0 ? Move.Right : Move.Left);
            Assert.AreEqual(1, r.Rival);
        }

        [Test] public void HarderCoachShortensSignal()
        {
            Assert.Greater(Start(0).Left, Start(4).Left);
        }

        [Test] public void HandsAlternateAndScoreOnceAtDifferentFrameRates()
        {
            foreach (int fps in new[] {30, 60, 120})
            for (int level = 0; level <= 4; level++)
            {
                var r = Start(level);
                float dt = 1f / fps;
                for (int i = 0; i < 5; i++)
                {
                    Advance(r, Away(r), dt);
                    int hand = i % 2 == 0 ? 1 : -1;
                    r.Tick(dt, Move.Wait, hand);
                    r.Tick(dt, Move.Wait, -hand);
                    Assert.AreEqual(hand, r.Hand);
                    Assert.AreEqual(i, r.Hero);
                    Advance(r, Move.Wait, dt);
                    Assert.AreEqual(i + 1, r.Hero);
                    Advance(r, Move.Wait, dt);
                }
                Assert.AreEqual(Step.Finished, r.Phase);
            }
        }
    }
}
