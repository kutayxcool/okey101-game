using System;
using System.Collections.Generic;

namespace Okey.Core.Board
{
    /// <summary>
    /// Türk daması konumu. 64 karenin hepsi kullanılır; taşlar düz ve yana gider, geri ve çapraz gitmez.
    /// Alma zorunludur ve en çok taş alan yol seçilir; alınan taş anında kalkar, dama iki alış arasında geri dönemez.
    /// Hücre: 1 beyaz taş, 2 beyaz dama, eksileri siyah.
    /// </summary>
    public sealed class DamaBoard
    {
        internal readonly sbyte[] Sq = new sbyte[64];
        public int Side { get; internal set; } = 1;
        static readonly (int df, int dr)[] Ways = { (0, 1), (1, 0), (0, -1), (-1, 0) };

        public DamaBoard()
        {
            for (int s = 8; s < 24; s++) Sq[s] = 1;
            for (int s = 40; s < 56; s++) Sq[s] = -1;
        }

        /// <summary>Deneme konumu: "b3 B4 / c6 D7" biçiminde; büyük harf dama, eğik çizgiden öncesi beyaz.</summary>
        public DamaBoard(string white, string black, int side = 1)
        {
            void Put(string list, int sign)
            {
                foreach (var word in list.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                    Sq[char.ToLowerInvariant(word[0]) - 'a' + (word[1] - '1') * 8] = (sbyte)(sign * (char.IsUpper(word[0]) ? 2 : 1));
            }
            Put(white, 1);
            Put(black, -1);
            Side = side;
        }

        public DamaBoard Clone()
        {
            var b = new DamaBoard("", "", Side);
            Array.Copy(Sq, b.Sq, 64);
            return b;
        }

        /// <summary>Tek adım: From'dan To'ya; Taken alınan taşın karesi (yoksa -1).</summary>
        public readonly struct Step
        {
            public readonly int From, To, Taken, Way;
            public Step(int from, int to, int taken, int way) { From = from; To = to; Taken = taken; Way = way; }
        }

        static int At(int file, int rank) => (uint)file < 8 && (uint)rank < 8 ? rank * 8 + file : -1;

        // Karedeki taşın alış adımları. last: önceki alışın yönü (dama geri dönemez), -1 yok.
        internal void Captures(int s, int last, List<Step> into)
        {
            int p = Sq[s], side = Math.Sign(p), f = s % 8, r = s / 8;
            for (int w = 0; w < 4; w++)
            {
                if (last >= 0 && w == (last + 2) % 4) continue;
                var (df, dr) = Ways[w];
                if (Math.Abs(p) == 1)
                {
                    if (dr == -side) continue;
                    int over = At(f + df, r + dr), land = At(f + 2 * df, r + 2 * dr);
                    if (land >= 0 && Sq[over] * side < 0 && Sq[land] == 0) into.Add(new Step(s, land, over, w));
                    continue;
                }
                int k = 1;
                while (At(f + k * df, r + k * dr) is int e && e >= 0 && Sq[e] == 0) k++;
                int target = At(f + k * df, r + k * dr);
                if (target < 0 || Sq[target] * side > 0) continue;
                for (k++; At(f + k * df, r + k * dr) is int land && land >= 0 && Sq[land] == 0; k++) into.Add(new Step(s, land, target, w));
            }
        }

        void Quiets(int s, List<Step> into)
        {
            int p = Sq[s], side = Math.Sign(p), f = s % 8, r = s / 8;
            for (int w = 0; w < 4; w++)
            {
                var (df, dr) = Ways[w];
                if (Math.Abs(p) == 1 && dr == -side) continue;
                for (int k = 1; At(f + k * df, r + k * dr) is int t && t >= 0 && Sq[t] == 0; k++)
                {
                    into.Add(new Step(s, t, -1, w));
                    if (Math.Abs(p) == 1) break;
                }
            }
        }

        // Adımı tahtaya işler; terfi hamle sonunda yapılır (EndTurn).
        internal int Apply(Step m)
        {
            int taken = 0;
            if (m.Taken >= 0) { taken = Sq[m.Taken]; Sq[m.Taken] = 0; }
            Sq[m.To] = Sq[m.From];
            Sq[m.From] = 0;
            return taken;
        }

        internal void Revert(Step m, int taken)
        {
            Sq[m.From] = Sq[m.To];
            Sq[m.To] = 0;
            if (m.Taken >= 0) Sq[m.Taken] = (sbyte)taken;
        }

        internal static bool LastRow(int s, int side) => s / 8 == (side > 0 ? 7 : 0);

        /// <returns>Taş dama oldu mu?</returns>
        internal bool EndTurn(int at)
        {
            bool crowned = Math.Abs(Sq[at]) == 1 && LastRow(at, Side);
            if (crowned) Sq[at] = (sbyte)(2 * Side);
            Side = -Side;
            return crowned;
        }

        // Bu kareden sürdürülebilecek en uzun alış.
        internal int Longest(int s, int last)
        {
            var steps = new List<Step>();
            Captures(s, last, steps);
            int best = 0;
            foreach (var m in steps)
            {
                int taken = Apply(m);
                best = Math.Max(best, 1 + Longest(m.To, m.Way));
                Revert(m, taken);
            }
            return best;
        }

        /// <summary>Yasal adımlar. chain ≥ 0 ise alış sürüyor: yalnız o taş, last yönünden sonra.</summary>
        public List<Step> Steps(int chain = -1, int last = -1)
        {
            var legal = new List<Step>();
            var all = new List<Step>();
            if (chain >= 0) Captures(chain, last, all);
            else for (int s = 0; s < 64; s++) if (Sq[s] * Side > 0) Captures(s, -1, all);
            int best = 0;
            var length = new int[all.Count];
            for (int i = 0; i < all.Count; i++)
            {
                int taken = Apply(all[i]);
                length[i] = 1 + Longest(all[i].To, all[i].Way);
                Revert(all[i], taken);
                best = Math.Max(best, length[i]);
            }
            for (int i = 0; i < all.Count; i++) if (length[i] == best) legal.Add(all[i]);
            if (best > 0 || chain >= 0) return legal;
            for (int s = 0; s < 64; s++) if (Sq[s] * Side > 0) Quiets(s, legal);
            return legal;
        }

        /// <summary>Tam hamleler: her biri baştan sona adım dizisi.</summary>
        internal List<Step[]> Turns()
        {
            var turns = new List<Step[]>();
            var path = new List<Step>();
            void Walk(int chain, int last)
            {
                foreach (var m in Steps(chain, last))
                {
                    path.Add(m);
                    if (m.Taken < 0) turns.Add(path.ToArray());
                    else
                    {
                        int taken = Apply(m);
                        if (Longest(m.To, m.Way) == 0) turns.Add(path.ToArray());
                        else Walk(m.To, m.Way);
                        Revert(m, taken);
                    }
                    path.RemoveAt(path.Count - 1);
                }
            }
            Walk(-1, -1);
            return turns;
        }

        internal (int men, int kings) Count(int side)
        {
            int men = 0, kings = 0;
            foreach (int p in Sq) { if (p == side) men++; else if (p == 2 * side) kings++; }
            return (men, kings);
        }

        internal string Signature() => string.Create(65, this, (c, b) =>
        {
            for (int i = 0; i < 64; i++) c[i] = (char)('c' + b.Sq[i]);
            c[64] = b.Side > 0 ? '+' : '-';
        });
    }
}
