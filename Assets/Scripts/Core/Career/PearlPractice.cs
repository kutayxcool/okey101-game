using System;

namespace Okey.Core.Career
{
    /// <summary>Tek başına oynanan, kayıttan ve kariyer ekonomisinden bağımsız refleks turu.</summary>
    public sealed class PearlPractice
    {
        public enum Step { Ready, Signal, Opening, Swing, Reset, Finished }
        public enum Move { Wait, Left, Right, Guard, Both }
        public const int Goal = 5;
        public const float SwingTime = .145f;
        readonly Random random;
        readonly int difficulty;
        Move previous;
        float guardAge, duration;
        int streak;
        public Step Phase { get; private set; }
        public int Hero { get; private set; }
        public int Rival { get; private set; }
        public int Side { get; private set; } // Ekran solu -1, sağı +1.
        public int Hand { get; private set; }
        public float Left { get; private set; }
        public float Progress => 1 - Left / duration;
        public bool Perfect { get; private set; }
        public bool Hit { get; private set; }

        public PearlPractice(int level, int seed)
        {
            difficulty = Math.Max(0, Math.Min(4, level));
            random = new Random(seed);
            Enter(Step.Ready, 1.2f);
        }

        void Enter(Step step, float time)
        {
            Phase = step;
            Left = duration = time;
        }

        void Telegraph()
        {
            int next = random.Next(2) == 0 ? -1 : 1;
            if (streak == 2 && next == Side) next = -next;
            streak = next == Side ? streak + 1 : 1;
            Side = next;
            Hand = 0;
            Hit = Perfect = false;
            Enter(Step.Signal, .95f - difficulty * .095f + random.Next(13) * .01f);
        }

        void Score(bool hit)
        {
            Hit = hit;
            if (hit) Hero = Math.Min(Goal, Hero + (Perfect ? 2 : 1));
            else Rival++;
            Enter(Step.Reset, .68f);
        }

        // Tek karede bir defa girdi al. Sinyalden önce basılı kalan gard bir sonraki turu kurtarmaz.
        public void Tick(float dt, Move move, int punch = 0)
        {
            if (Phase == Step.Finished || !(dt > 0)) return;
            dt = Math.Min(dt, .1f);
            guardAge = move == Move.Guard ? (previous == Move.Guard ? guardAge + dt : 0) : 0;
            previous = move;
            if (Phase == Step.Opening && punch != 0)
            {
                Hand = Math.Sign(punch);
                Enter(Step.Swing, SwingTime);
                return;
            }
            Left = Math.Max(0, Left - dt);
            if (Left > 0) return;
            switch (Phase)
            {
                case Step.Ready:
                    Telegraph();
                    break;
                case Step.Signal:
                    bool evade = move == (Side < 0 ? Move.Right : Move.Left);
                    bool block = move == Move.Guard && guardAge <= .35f;
                    Perfect = block && guardAge <= .13f;
                    if (evade || block) Enter(Step.Opening, .98f - difficulty * .08f);
                    else Score(false);
                    break;
                case Step.Opening:
                    // Karşılık vermeden de toparlanabilirsin.
                    Enter(Step.Reset, .35f);
                    break;
                case Step.Swing:
                    Score(true);
                    break;
                case Step.Reset:
                    if (Hero == Goal || Rival == Goal) Enter(Step.Finished, 1);
                    else Telegraph();
                    break;
            }
        }
    }
}
