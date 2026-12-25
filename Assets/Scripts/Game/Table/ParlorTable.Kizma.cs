using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Okey.Core.Party;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Kızma Birader: baskılı tahta, dört renk piyon ve tek zar. Yol koltuklarla aynı yönde döner,
    // her oyuncunun evi kendi önündedir.
    internal sealed partial class ParlorTable
    {
        // Birim, dokudaki hane aralığıdır (Tools/Masa/dokular.py: HALF).
        const float KizmaHalf = .80f, KizmaCell = KizmaHalf / 5.95f, KizmaTop = Felt + .0225f;
        static Mesh pawnMesh;
        Transform[] pawnMen;                                       // koltuk * piyon sayısı + piyon
        int[] shownPawns;
        readonly List<(Transform ring, int pawn)> pawnRings = new();
        Transform pawnTarget;
        static Mesh arrowMesh;
        readonly List<(Transform arrow, int pawn)> pawnArrows = new();
        /// <summary>Üzerinde durulan kendi piyonum; -1 yok.</summary>
        public int HoveredPawn = -1;
        float pawnsMoveUntil;
        /// <summary>Piyon yürürken yeni zar atılmaz.</summary>
        public bool PawnsMoving => Time.time < pawnsMoveUntil;

        static Vector3 Turned(float x, float z, int s)
        {
            for (int i = 0; i < s; i++) (x, z) = (-z, x);
            return new Vector3(x * KizmaCell, KizmaTop, z * KizmaCell);
        }

        static readonly Vector2[] FirstTen = { new(1, -5), new(1, -4), new(1, -3), new(1, -2), new(1, -1), new(2, -1), new(3, -1), new(4, -1), new(5, -1), new(5, 0) };
        static readonly Vector2[] YardSpots = { new(3.05f, -3.05f), new(3.95f, -3.05f), new(3.05f, -3.95f), new(3.95f, -3.95f) };

        static Vector3 PawnSpot(int seat, int pawn, int at)
        {
            if (at < 0) return Turned(YardSpots[pawn].x, YardSpots[pawn].y, seat);
            if (at >= KizmaGame.Track) return Turned(0, -4 + (at - KizmaGame.Track), seat);
            int cell = KizmaGame.Cell(seat, at);
            var p = FirstTen[cell % 10];
            return Turned(p.x, p.y, cell / 10);
        }

        void BuildKizma()
        {
            var board = Root(root, "Kızma Birader tahtası");
            var walnut = RoomArt.Current ? RoomArt.Current.walnut : null;
            float side = KizmaHalf * 2;
            Block(board, new(0, Felt + .011f, 0), new(side, .0215f, side), walnut, 0x5a3420);
            foreach (int s in new[] { -1, 1 })
            {
                Block(board, new(s * (KizmaHalf + .014f), Felt + .0145f, 0), new(.028f, .029f, side + .056f), walnut, 0x5a3420);
                Block(board, new(0, Felt + .0145f, s * (KizmaHalf + .014f)), new(side, .029f, .028f), walnut, 0x5a3420);
                Box(board, new(s * (KizmaHalf + .002f), Felt + .0292f, 0), new(.004f, .001f, side + .008f), 0xc49a45);
                Box(board, new(0, Felt + .0292f, s * (KizmaHalf + .002f)), new(side + .008f, .001f, .004f), 0xc49a45);
            }
            Quad(board, new(0, KizmaTop, 0), new(side, side), Sheet("kizma"));
        }

        static Mesh PawnMesh()
        {
            if (pawnMesh) return pawnMesh;
            var p = new List<Vector2> { new(0, 0), new(30, 0), new(32, 2), new(32, 7), new(30, 10), new(24, 13), new(21, 18), new(16, 32), new(12.5f, 46), new(11.5f, 54), new(17, 57), new(18, 59.5f), new(17, 62), new(10.5f, 64) };
            for (int a = -50; a <= 90; a += 14) p.Add(new(Mathf.Max(0, 17.5f * Mathf.Cos(a * Mathf.Deg2Rad)), 79 + 17.5f * Mathf.Sin(a * Mathf.Deg2Rad)));
            return pawnMesh = Lathe(p.ToArray());
        }

        void RefreshKizma()
        {
            if (info.rollSeq != lastRollSeq)
            {
                bool first = lastRollSeq < 0;
                lastRollSeq = info.rollSeq;
                if (!first && info.roller >= 0 && info.dice.Length > 0) Throw(info.roller, info.dice);
                else if (first && info.dice.Length > 0) PlaceResting(info);
            }
            int pawns = Mathf.Max(1, info.variant);
            if (info.pawns.Length < n * pawns) return;
            bool fresh = shownPawns == null || shownPawns.Length != info.pawns.Length || info.rollSeq == 0 && !shownPawns.SequenceEqual(info.pawns);
            if (fresh)
            {
                if (pawnMen != null) foreach (var m in pawnMen) if (m) Object.Destroy(m.gameObject);
                pawnMen = new Transform[info.pawns.Length];
                for (int k = 0; k < pawnMen.Length; k++)
                {
                    if (info.pawns[k] < -1) continue;
                    int s = k / pawns, i = k % pawns;
                    var man = pawnMen[k] = Vessel(root, "Piyon", PawnMesh(), Gloss(SeatPaint[s])).transform;
                    man.localPosition = PawnSpot(s, i, info.pawns[k]);
                    if (s == me) Target(man, new(0, .048f, 0), new(.074f, .1f, .074f), Spot.Point, i);
                }
            }
            else
            {
                float walk = 0;
                // Önce yürüyen, sonra kırılıp başa dönen.
                for (int pass = 0; pass < 2; pass++)
                    for (int k = 0; k < pawnMen.Length; k++)
                    {
                        int from = shownPawns[k], to = info.pawns[k], s = k / pawns, i = k % pawns;
                        if (from == to || !pawnMen[k] || pass == 0 != to >= 0) continue;
                        var man = pawnMen[k];
                        Stop(man);
                        if (pass == 1)
                        {
                            // Kırılan piyon havada döner, evine düşer; ses üstüne gelindiği anda çıkar.
                            Run(man, walk, .02f, null, () => Sound("kir", .8f));
                            Hop(man, PawnSpot(s, i, to), .34f, .75f, walk, () => { man.localRotation = Quaternion.identity; Knock(.6f, 1.05f); });
                            Run(man, walk, .75f, t => man.localRotation = Quaternion.Euler(t * 720, 0, 0));
                            continue;
                        }
                        if (from < 0) { Hop(man, PawnSpot(s, i, to), .2f, .45f, 0, () => Knock(.8f, 1f)); walk = .45f; continue; }
                        const float step = .17f;
                        for (int c = from + 1, q = 0; c <= to; c++, q++) Hop(man, PawnSpot(s, i, c), .045f, step, q * step, () => Knock(.4f, 1.25f));
                        walk = (to - from) * step;
                    }
                pawnsMoveUntil = Time.time + walk;
            }
            shownPawns = (int[])info.pawns.Clone();
            ShowPawnRings();
        }

        void ShowPawnRings()
        {
            foreach (var r in pawnRings) if (r.ring) Object.Destroy(r.ring.gameObject);
            pawnRings.Clear();
            foreach (var r in pawnArrows) if (r.arrow) Object.Destroy(r.arrow.gameObject);
            pawnArrows.Clear();
            if (info.turnSeat != me || info.stage != 1) { HoveredPawn = -1; return; }
            int pawns = Mathf.Max(1, info.variant);
            foreach (int i in info.legal)
            {
                var r = Vessel(root, "Halka", BoardPieces.Ring, Paint(0xffd23f, true)).transform;
                r.localPosition = PawnSpot(me, i, info.pawns[me * pawns + i]) + Vector3.up * .0015f;
                pawnRings.Add((r, i));
                // Oynayabilen piyonun üstünde aşağı bakan altın ok durur.
                if (!arrowMesh) arrowMesh = Lathe(new(0, 0), new(4, 5), new(17, 25), new(17, 28), new(14, 30), new(0, 30));
                pawnArrows.Add((Vessel(root, "Ok", arrowMesh, Paint(0xffc832, true)).transform, i));
            }
        }

        void TickKizma()
        {
            foreach (var (arrow, pawn) in pawnArrows)
                if (arrow)
                {
                    arrow.localPosition = PawnSpot(me, pawn, info.pawns[me * Mathf.Max(1, info.variant) + pawn]) + Vector3.up * (.122f + .012f * Mathf.Sin(Time.time * 5.5f));
                    arrow.localRotation = Quaternion.Euler(0, Time.time * 90, 0);
                    arrow.localScale = Vector3.one * (pawn == HoveredPawn ? 1.35f : 1);
                }
            float beat = 1.24f + .10f * Mathf.Sin(Time.time * 5.5f);
            foreach (var (ring, pawn) in pawnRings)
                if (ring) ring.localScale = Vector3.one * (pawn == HoveredPawn ? 1.5f : beat);
            // Üzerinde durulan piyonun gideceği yer.
            bool on = HoveredPawn >= 0 && info.turnSeat == me && info.legal.Contains(HoveredPawn) && info.dice.Length > 0;
            if (!pawnTarget)
            {
                if (!on) return;
                pawnTarget = Vessel(root, "Hedef halka", BoardPieces.Ring, Paint(0x49c878, true)).transform;
            }
            pawnTarget.gameObject.SetActive(on);
            if (!on) return;
            int at = info.pawns[me * Mathf.Max(1, info.variant) + HoveredPawn];
            pawnTarget.localPosition = PawnSpot(me, HoveredPawn, at < 0 ? 0 : at + info.dice[0]) + Vector3.up * .0015f;
            pawnTarget.localScale = Vector3.one * (1.25f + .08f * Mathf.Sin(Time.time * 7));
        }
    }
}
