using System;
using System.Collections.Generic;
using System.Linq;

namespace Okey.Core.Sport
{
    /// <summary>Botun kararı: gerekiyorsa beyazın yeri, sonra vuruş.</summary>
    public readonly struct PoolPlan
    {
        public readonly bool Placed;
        public readonly double X, Y;
        public readonly PoolShot Shot;

        public PoolPlan(bool placed, double x, double y, PoolShot shot)
        {
            Placed = placed;
            X = x;
            Y = y;
            Shot = shot;
        }
    }

    /// <summary>
    /// Bilardo botu, 0–5 arası altı güç. Her top ve delik için hayalet topu bulur, en kolayını seçer, vuruşu titretir.
    /// Yüksek güçler vurmadan önce sonucu zihninde dener: beyazı deliğe düşürmez, sonraki topa yer bırakır.
    /// </summary>
    public static class PoolBot
    {
        /// <summary>Nişan hatasının standart sapması (derece).</summary>
        public static readonly double[] Shake = { 2.6, 1.7, 1.1, .65, .35, .16 };

        public static int LevelFor(Bot.Difficulty difficulty) => difficulty == Bot.Difficulty.Easy ? 0 : difficulty == Bot.Difficulty.Hard ? 4 : 2;

        readonly struct Idea
        {
            public readonly double DX, DY, Power, Ease;
            public Idea(double dx, double dy, double power, double ease)
            {
                DX = dx;
                DY = dy;
                Power = power;
                Ease = ease;
            }
        }

        public static PoolPlan Choose(PoolGame game, int level, Random random)
        {
            level = Math.Max(0, Math.Min(5, level));
            if (game.Variant == PoolVariant.ThreeCushion) return Carom(game, level, random);
            var spec = game.Spec;
            var balls = (int[])game.Balls.Clone();
            if (game.Breaking)
            {
                double y = (random.NextDouble() - .5) * .3, x = -spec.A / 2 - .06;
                return new PoolPlan(true, x, y, Tremble(spec.A / 2 - x, -y, .84 + random.NextDouble() * .14, 0, 0, Math.Max(1, level), random));
            }
            var targets = game.Targets(game.Turn);
            bool placed = false;
            double px = PoolTable.X(balls, 0), py = PoolTable.Y(balls, 0);
            if (game.InHand)
            {
                // Beyaz elde: her kolay topun gerisinde bir yer dener.
                double best = -1;
                for (int i = 0; i < 160; i++)
                {
                    double x = (random.NextDouble() * 2 - 1) * (spec.A - .06), y = (random.NextDouble() * 2 - 1) * (spec.B - .06);
                    if (!game.CanPlace(x, y, out _)) continue;
                    Put(balls, x, y);
                    var ideas = Ideas(spec, balls, targets);
                    double ease = ideas.Count > 0 ? ideas[0].Ease : 0;
                    if (ease <= best) continue;
                    (best, px, py, placed) = (ease, x, y, true);
                }
                Put(balls, px, py);
            }
            var list = Ideas(spec, balls, targets);
            if (list.Count > 0)
            {
                var pick = list[0];
                double side = 0, top = 0;
                if (level >= 3)
                {
                    // İlk birkaç fikri falsosuz, takipli ve çekmeli dener.
                    double best = double.MinValue;
                    foreach (var idea in list.Take(level >= 4 ? 5 : 3))
                        foreach (double t in level >= 4 ? new[] { 0, .7, -.7 } : new[] { 0.0 })
                        {
                            var run = PoolTable.Run(spec, balls, 0, PoolShot.To(idea.DX, idea.DY, idea.Power, 0, t), false);
                            bool black = targets[0] == 8;
                            double worth = idea.Ease;
                            if (run.Potted.Any(targets.Contains)) worth += 1.5;
                            if (run.Potted.Contains(0) || run.Potted.Contains(8) && !black) worth -= 6;
                            else if (!black && level >= 4)
                            {
                                var rest = targets.Where(b => !run.Potted.Contains(b)).ToList();
                                if (rest.Count == 0) rest.Add(8);
                                var next = Ideas(spec, run.Final, rest);
                                if (next.Count > 0) worth += next[0].Ease * .6;
                            }
                            if (worth <= best) continue;
                            (best, pick, top) = (worth, idea, t);
                        }
                }
                else if (level == 0 && list.Count > 1 && random.Next(3) == 0) pick = list[1]; // acemi en kolayını her zaman görmez
                return new PoolPlan(placed, px, py, Tremble(pick.DX, pick.DY, pick.Power * (1 + (random.NextDouble() - .5) * (.3 - level * .04)), side, top, level, random));
            }
            // Açık top yok: kendi topuna değecek yolu, gerekirse banttan, zihninde arar.
            double fx = 1, fy = 0, power = .4;
            double score = double.MinValue;
            int tries = 24 + level * 14;
            for (int i = 0; i < tries; i++)
            {
                double a = random.NextDouble() * Math.PI * 2, dx = Math.Cos(a), dy = Math.Sin(a), p = .3 + random.NextDouble() * .35;
                if (i < targets.Count) (dx, dy) = (PoolTable.X(balls, targets[i]) - px, PoolTable.Y(balls, targets[i]) - py);
                var run = PoolTable.Run(spec, balls, 0, PoolShot.To(dx, dy, p), false);
                double worth = (targets.Contains(run.FirstHit) ? 4 : run.FirstHit < 0 ? -2 : 0) + (run.RailAfterHit ? 1 : 0)
                    + run.Potted.Count(targets.Contains) * 2 - (run.Potted.Contains(0) ? 4 : 0) - (run.Potted.Contains(8) && targets[0] != 8 ? 9 : 0);
                if (worth <= score) continue;
                (score, fx, fy, power) = (worth, dx, dy, p);
            }
            return new PoolPlan(placed, px, py, Tremble(fx, fy, power, 0, 0, level, random));
        }

        static void Put(int[] balls, double x, double y)
        {
            balls[0] = (int)Math.Round(x / PoolTable.Unit);
            balls[1] = (int)Math.Round(y / PoolTable.Unit);
        }

        static PoolShot Tremble(double dx, double dy, double power, double side, double top, int level, Random random)
        {
            double gauss = Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(random.NextDouble() * Math.PI * 2);
            double a = Math.Atan2(dy, dx) + gauss * Shake[level] * Math.PI / 180;
            return PoolShot.To(Math.Cos(a), Math.Sin(a), Math.Max(.08, Math.Min(1, power)), side, top);
        }

        /// <summary>Doğrudan sokulabilecek toplar, kolaydan zora.</summary>
        static List<Idea> Ideas(PoolSpec spec, int[] balls, List<int> targets)
        {
            var list = new List<Idea>();
            if (!PoolTable.On(balls, 0)) return list;
            double cx = PoolTable.X(balls, 0), cy = PoolTable.Y(balls, 0), R = spec.R;
            foreach (int ball in targets)
            {
                if (!PoolTable.On(balls, ball)) continue;
                double bx = PoolTable.X(balls, ball), by = PoolTable.Y(balls, ball);
                for (int h = 0; h < 6; h++)
                {
                    var m = spec.Mouth(h);
                    double tx = m.x - bx, ty = m.y - by, far = Math.Sqrt(tx * tx + ty * ty);
                    if (far < 1e-6) continue;
                    tx /= far;
                    ty /= far;
                    // Orta deliğe çok yandan girilmez.
                    if (m.x == 0 && Math.Abs(ty) < .5) continue;
                    double gx = bx - tx * 2 * R, gy = by - ty * 2 * R; // hayalet top
                    if (Math.Abs(gx) > spec.A - R * .9 || Math.Abs(gy) > spec.B - R * .9) continue;
                    double sx = gx - cx, sy = gy - cy, near = Math.Sqrt(sx * sx + sy * sy);
                    if (near < 1e-6) continue;
                    double cut = (sx * tx + sy * ty) / near;
                    if (cut < .26) continue; // 75 dereceden ince kesme
                    if (Blocked(balls, cx, cy, gx, gy, R, 0, ball) || Blocked(balls, bx, by, m.x, m.y, R, ball, 0)) continue;
                    double mouth = m.x == 0 ? .8 * Math.Abs(ty) : 1;
                    double ease = cut * cut * mouth / (.35 + far) / (.6 + near * .6);
                    double power = Math.Min(.8, .16 + .17 * (far / cut + near * .55));
                    list.Add(new Idea(sx, sy, power, ease));
                }
            }
            list.Sort((a, b) => b.Ease.CompareTo(a.Ease));
            return list;
        }

        static bool Blocked(int[] balls, double x1, double y1, double x2, double y2, double R, int skip, int skip2)
        {
            double ex = x2 - x1, ey = y2 - y1, len = ex * ex + ey * ey;
            if (len < 1e-9) return false;
            for (int i = 0; i < balls.Length / 2; i++)
            {
                if (i == skip || i == skip2 || !PoolTable.On(balls, i)) continue;
                double px = PoolTable.X(balls, i) - x1, py = PoolTable.Y(balls, i) - y1, t = (px * ex + py * ey) / len;
                if (t <= 0 || t >= 1) continue;
                double dx = px - ex * t, dy = py - ey * t;
                if (dx * dx + dy * dy < 3.9 * R * R) return true;
            }
            return false;
        }

        // Üç bant: vuruşları zihninde dener; sayı yapanı bulursa onu, bulamazsa en yaklaşanı oynar.
        static PoolPlan Carom(PoolGame game, int level, Random random)
        {
            var spec = game.Spec;
            int cue = game.CueBall(game.Turn), tries = 60 + level * 90;
            double best = double.MinValue;
            var pick = PoolShot.To(1, 0, .5);
            var others = game.Targets(game.Turn);
            double cx = PoolTable.X(game.Balls, cue), cy = PoolTable.Y(game.Balls, cue);
            for (int i = 0; i < tries; i++)
            {
                double a = random.NextDouble() * Math.PI * 2, p = .35 + random.NextDouble() * .45;
                if (i % 2 == 0)
                {
                    int o = others[i / 2 % 2];
                    a = Math.Atan2(PoolTable.Y(game.Balls, o) - cy, PoolTable.X(game.Balls, o) - cx) + (random.NextDouble() - .5) * .09;
                }
                var shot = PoolShot.To(Math.Cos(a), Math.Sin(a), p, random.NextDouble() * 1.4 - .7, random.NextDouble() * .8 - .2);
                var run = PoolTable.Run(spec, game.Balls, cue, shot, false);
                double worth = (run.FirstHit >= 0 ? 1 : 0) + (run.TouchedBoth ? 2 + Math.Min(3, run.CushionsBeforeSecond) : 0) + (run.TouchedBoth && run.CushionsBeforeSecond >= 3 ? 5 : 0);
                if (worth <= best) continue;
                best = worth;
                pick = shot;
                if (worth >= 11) break;
            }
            double turn = pick.Angle / 1000.0 * Math.PI / 180;
            var final = Tremble(Math.Cos(turn), Math.Sin(turn), pick.Power / 1000.0, pick.Side / 1000.0, pick.Top / 1000.0, level, random);
            return new PoolPlan(false, 0, 0, final);
        }
    }
}
