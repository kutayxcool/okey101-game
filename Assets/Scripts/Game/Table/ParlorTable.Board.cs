using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Okey.Core;
using Okey.Core.Board;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Satranç ve Türk daması: tahta, taşlar, alınanların dizisi ve masa saati. Tahta beyazın koltuğuna göre döner.
    internal sealed partial class ParlorTable
    {
        // SquaresScale: masa büyük olduğundan tahta turnuva boyundan iri kurulur, taşlar karşıdan seçilir.
        const float Sq = .1f, Rim = .05f, BoardTop = Felt + .034f, SquaresScale = 1.42f;
        bool Chess => game == RoomRules.Satranc;

        Transform squares, clock;
        readonly Transform[] men = new Transform[64];
        int[] shownBoard;
        int shownPlies, shownWhite = -1;
        readonly int[] takenCount = new int[2]; // 0: beyazın aldıkları, 1: siyahın aldıkları
        readonly List<Glide> glides = new();
        readonly List<GameObject> hints = new();
        readonly TextMesh[] clockText = new TextMesh[2]; // 0 rakip, 1 ben
        readonly Transform[] clockButton = new Transform[2];
        float clockAt;

        sealed class Glide { public Transform man; public Vector3 from, to; public float t, time, lift; public bool taken; }

        /// <summary>Seçili taşın karesi; -1 yok.</summary>
        public int BoardFrom = -1;
        /// <summary>Terfi seçimi bekleyen hamle (kaynak, hedef); -1 yok.</summary>
        public (int from, int to) Promoting = (-1, -1);

        static Vector3 SquareAt(int s) => new((s % 8 - 3.5f) * Sq, BoardTop, (s / 8 - 3.5f) * Sq);
        public Vector3 SquareWorld(int s) => squares ? squares.TransformPoint(SquareAt(s)) : Vector3.zero;

        static void LoadKnocks()
        {
            if (wood != null) return;
            wood = Enumerable.Range(0, 18).Select(i => Resources.Load<AudioClip>($"Sounds/Tiles/tas_{i:00}")).Where(c => c).ToArray();
            cloth = Enumerable.Range(0, 18).Select(i => Resources.Load<AudioClip>($"Sounds/Tiles/cuha_{i:00}")).Where(c => c).ToArray();
        }

        void BuildSquares()
        {
            LoadKnocks();
            centerText.text = "";
            squares = Root(root, Chess ? "Satranç tahtası" : "Dama tahtası", new(0, Felt * (1 - SquaresScale), 0));
            squares.localScale = Vector3.one * SquaresScale;
            var walnut = RoomArt.Current ? RoomArt.Current.walnut : null;
            float side = Sq * 8, outer = side + Rim * 2;
            Block(squares, new(0, Felt + .0155f, 0), new(side + .002f, .031f, side + .002f), walnut, 0x5a3420);
            foreach (int s in new[] { -1, 1 })
            {
                Block(squares, new(s * (side + Rim) / 2, Felt + .018f, 0), new(Rim, .036f, outer), walnut, 0x5a3420);
                Block(squares, new(0, Felt + .018f, s * (side + Rim) / 2), new(side, .036f, Rim), walnut, 0x5a3420);
                // Tahtayı çevreleyen ince pirinç kakma.
                Box(squares, new(s * (side / 2 + .006f), Felt + .0362f, 0), new(.003f, .0012f, side + .015f), 0xc49a45);
                Box(squares, new(0, Felt + .0362f, s * (side / 2 + .006f)), new(side + .009f, .0012f, .003f), 0xc49a45);
            }
            var top = Part(squares, PrimitiveType.Quad, new(0, BoardTop, 0), new(side, side, 1), 0);
            top.localRotation = Quaternion.Euler(90, 0, 0);
            top.GetComponent<Renderer>().sharedMaterial = BoardPieces.Top(Chess);
            for (int s = 0; s < 64; s++) Target(squares, SquareAt(s) + Vector3.down * .005f, new(Sq, .012f, Sq), Spot.Point, s);
            // Kenardaki harf ve sayılar iki oyuncuya da düz okunur.
            for (int i = 0; i < 8; i++)
                foreach (int d in new[] { -1, 1 })
                {
                    Coordinate(((char)('A' + i)).ToString(), new((i - 3.5f) * Sq, 0, d * (side + Rim + .006f) / 2), d > 0);
                    Coordinate((i + 1).ToString(), new(d * (side + Rim + .006f) / 2, 0, (i - 3.5f) * Sq), d > 0);
                }
            BuildClock();
        }

        void Coordinate(string text, Vector3 at, bool turned)
        {
            var tm = Flat(text, default, .02f, new Color(.16f, .08f, .04f));
            tm.transform.SetParent(squares, false);
            tm.transform.localPosition = at + Vector3.up * (Felt + .0368f);
            tm.transform.localRotation = Quaternion.Euler(90, turned ? 180 : 0, 0);
        }

        // İki göstergeli masa saati, solda ve oyuncuya dönük.
        void BuildClock()
        {
            clock = Root(root, "Masa saati", Face * new Vector3(-.9f, 0, -.2f) + new Vector3(0, Felt, 0));
            clock.localRotation = Face * Quaternion.Euler(0, -34, 0);
            clock.localScale = Vector3.one * 1.3f;
            var walnut = RoomArt.Current ? RoomArt.Current.walnut : null;
            var body = Root(clock, "Gövde", new(0, .052f, 0));
            body.localRotation = Quaternion.Euler(18, 0, 0);
            Block(body, default, new(.27f, .092f, .06f), walnut, 0x5a3420);
            Block(clock, new(0, .008f, .004f), new(.29f, .016f, .1f), walnut, 0x5a3420);
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -.066f : .066f;
                Box(body, new(x, -.004f, -.031f), new(.118f, .062f, .004f), 0xb08a42);
                Box(body, new(x, -.004f, -.0325f), new(.110f, .054f, .004f), 0x10160f);
                clockButton[i] = Disc(body, new(x, .055f, 0), .034f, .018f, 0xc9a24c);
                var tm = clockText[i] = Flat("", default, .034f, Color.white);
                tm.transform.SetParent(body, false);
                tm.transform.localPosition = new(x, -.001f, -.0348f);
                tm.transform.localRotation = Quaternion.identity;
                tm.fontStyle = FontStyle.Bold;
                var name = Flat(i == 0 ? "RAKİP" : "SEN", default, .0085f, new Color(.62f, .70f, .52f));
                name.transform.SetParent(body, false);
                name.transform.localPosition = new(x, -.0245f, -.0348f);
                name.transform.localRotation = Quaternion.identity;
            }
        }

        // ---------- Taşlar ----------

        Transform NewMan(int code, int square)
        {
            bool white = code > 0;
            int kind = Mathf.Abs(code);
            var t = Chess ? BoardPieces.Chess(squares, kind, white) : BoardPieces.Stone(squares, kind, white);
            t.localPosition = SquareAt(square);
            // At, arkadan bakınca ince görünmesin diye hafif yan durur.
            t.localRotation = Quaternion.Euler(0, (white ? 0 : 180) + (Chess && kind == 2 ? 38 : 0), 0);
            float h = BoardPieces.Height(kind, Chess);
            Target(t, new(0, h / 2, 0), new(Chess ? .056f : .078f, h, Chess ? .056f : .078f), Spot.Point, square);
            return t;
        }

        static void Aim(Transform man, int square)
        {
            var hit = man.GetComponentInChildren<Hit>();
            if (hit) hit.index = square;
        }

        void RefreshSquares()
        {
            if (!squares || info.board.Length < 64) return;
            clockAt = Time.unscaledTime;
            bool fresh = shownBoard == null || info.plies < shownPlies || info.white != shownWhite;
            if (fresh)
            {
                squares.localRotation = SeatRot(info.white);
                foreach (Transform t in squares) if (t.name.StartsWith("Beyaz ") || t.name.StartsWith("Siyah ")) Object.Destroy(t.gameObject);
                glides.Clear();
                takenCount[0] = takenCount[1] = 0;
                BoardFrom = -1;
                Promoting = (-1, -1);
                for (int s = 0; s < 64; s++) men[s] = info.board[s] != 0 ? NewMan(info.board[s], s) : null;
            }
            else Follow();
            shownBoard = (int[])info.board.Clone();
            shownPlies = info.plies;
            shownWhite = info.white;

            if (info.turnSeat != me) { BoardFrom = -1; Promoting = (-1, -1); }
            else if (info.chain >= 0) BoardFrom = info.chain;
            ShowHints();
        }

        /// <summary>Rehber görselleri: tahtaya verilen konumu dizer ve seçili taşın yollarını gösterir.</summary>
        internal void Pose(BoardGame position, int from)
        {
            info = new ParlorInfo { game = game, turnSeat = position.Turn };
            ParlorHost.FillBoard(info, position, me);
            shownBoard = null;
            RefreshSquares();
            BoardFrom = from;
            ShowHints();
        }

        // Görünen tahtayı sunucununkine getirir: aynı taş kayar, alınan kenara dizilir, terfi eden değişir.
        void Follow()
        {
            var gone = new List<int>();
            var come = new List<int>();
            for (int s = 0; s < 64; s++)
            {
                if (shownBoard[s] == info.board[s]) continue;
                if (shownBoard[s] != 0) gone.Add(s);
                if (info.board[s] != 0) come.Add(s);
            }
            if (gone.Count == 0 && come.Count == 0) return;
            var moves = new List<(int from, int to, bool changed)>();
            foreach (int to in come)
            {
                int from = gone.FindIndex(s => shownBoard[s] == info.board[to] && (to != info.lastTo || s == info.lastFrom || !gone.Contains(info.lastFrom)));
                bool changed = from < 0;
                if (changed) from = gone.IndexOf(info.lastFrom);
                if (from < 0 || changed && to != info.lastTo) { moves.Add((-1, to, true)); continue; }
                moves.Add((gone[from], to, changed));
                gone.RemoveAt(from);
            }
            var lifted = moves.Select(m => m.from >= 0 ? men[m.from] : null).ToList();
            foreach (int s in gone) if (men[s] && !lifted.Contains(men[s])) Capture(men[s], shownBoard[s]);
            foreach (var m in moves) if (m.from >= 0) men[m.from] = null;
            foreach (int s in gone) if (!moves.Any(m => m.to == s)) men[s] = null;
            for (int i = 0; i < moves.Count; i++)
            {
                var (from, to, changed) = moves[i];
                var man = lifted[i];
                if (changed)
                {
                    var start = man ? man.localPosition : SquareAt(to);
                    if (man) Object.Destroy(man.gameObject);
                    man = NewMan(info.board[to], to);
                    man.localPosition = start;
                }
                men[to] = man;
                Aim(man, to);
                bool leaps = Chess && Mathf.Abs(info.board[to]) == 2 || from >= 0 && prev != null && prev.board.Length == 64 && (prev.board[to] != 0 || !Chess && Mathf.Abs(from % 8 - to % 8) + Mathf.Abs(from / 8 - to / 8) > 1);
                Slide(man, SquareAt(to), leaps ? .11f : .02f, .42f, false);
            }
        }

        void Capture(Transform man, int code)
        {
            foreach (var c in man.GetComponentsInChildren<Collider>()) c.enabled = false;
            // Alınan taşlar alanın sağında, iki sıra hâlinde durur.
            int taker = code < 0 ? 0 : 1, k = takenCount[taker]++;
            float d = taker == 0 ? 1 : -1, step = Chess ? .062f : .086f;
            var at = new Vector3(d * (Sq * 4 + Rim + .06f + k / 8 * step), Felt, d * (-Sq * 3.6f + k % 8 * step));
            Slide(man, at, .16f, .6f, true);
        }

        void Slide(Transform man, Vector3 to, float lift, float time, bool taken)
        {
            glides.RemoveAll(g => g.man == man);
            glides.Add(new Glide { man = man, from = man.localPosition, to = to, lift = lift, time = time, taken = taken });
        }

        // ---------- İşaretler ----------

        /// <summary>Oynanabilir taşlar, seçili taşın gidebileceği kareler, son hamle ve şah tehdidi.</summary>
        public void ShowHints()
        {
            foreach (var h in hints) if (h) Object.Destroy(h);
            hints.Clear();
            if (!squares || info == null || info.board.Length < 64) return;
            if (info.lastFrom >= 0) { Edge(info.lastFrom, 0xc99a3a); Edge(info.lastTo, 0xe0b04a); }
            if (info.checkAt >= 0) Edge(info.checkAt, 0xe0392e, .006f);
            if (info.turnSeat != me) return;
            var moves = info.legal.Select(BoardGame.DecodeMove).ToList();
            if (BoardFrom < 0)
            {
                // Damada alma zorunluysa hangi taşların oynayabileceği gösterilir.
                var sources = moves.Select(m => m.from).Distinct().ToList();
                if (!Chess && moves.Any(m => IsCapture(m.from, m.to))) foreach (int s in sources) Halo(s, 0xe8b74a, 1.02f);
                return;
            }
            Edge(BoardFrom, 0xf4f0e2, .005f);
            foreach (int to in moves.Where(m => m.from == BoardFrom).Select(m => m.to).Distinct())
                if (info.board[to] != 0) Halo(to, 0xe0523a, 1.2f);
                else
                {
                    var dot = Disc(squares, SquareAt(to) + Vector3.up * .0012f, .03f, .002f, 0x49c878, true);
                    hints.Add(dot.gameObject);
                }
        }

        bool IsCapture(int from, int to)
        {
            if (Chess) return info.board[to] != 0;
            int df = System.Math.Sign(to % 8 - from % 8), dr = System.Math.Sign(to / 8 - from / 8);
            for (int f = from % 8 + df, r = from / 8 + dr; r * 8 + f != to; f += df, r += dr) if (info.board[r * 8 + f] != 0) return true;
            return false;
        }

        void Halo(int square, int color, float scale)
        {
            var t = Vessel(squares, "Halka", BoardPieces.Ring, Paint(color, true)).transform;
            t.localPosition = SquareAt(square) + Vector3.up * .001f;
            t.localScale = new(scale, 1, scale);
            hints.Add(t.gameObject);
        }

        void Edge(int square, int color, float width = .004f)
        {
            var g = Root(squares, "Kare", SquareAt(square) + Vector3.up * .0008f);
            float d = Sq / 2 - width / 2 - .001f;
            foreach (int s in new[] { -1, 1 })
            {
                Box(g, new(s * d, 0, 0), new(width, .0012f, Sq - .002f), color, true);
                Box(g, new(0, 0, s * d), new(Sq - .002f - width * 2, .0012f, width), color, true);
            }
            hints.Add(g.gameObject);
        }

        // ---------- Akış ----------

        void TickSquares(float dt)
        {
            for (int i = glides.Count - 1; i >= 0; i--)
            {
                var g = glides[i];
                if (!g.man) { glides.RemoveAt(i); continue; }
                g.t = Mathf.Min(1, g.t + dt / g.time);
                float u = Mathf.SmoothStep(0, 1, g.t);
                g.man.localPosition = Vector3.Lerp(g.from, g.to, u) + Vector3.up * (g.lift * 4 * u * (1 - u));
                if (g.t < 1) continue;
                glides.RemoveAt(i);
                if (!g.taken && wood.Length > 0) Play(wood[Random.Range(0, wood.Length)], .7f, Random.Range(.82f, .94f));
            }
            if (!clock || info.clocks.Length < 2) return;
            for (int i = 0; i < 2; i++)
            {
                int seat = i == 0 ? 1 - me : me;
                float left = ClockLeft(seat);
                bool runs = info.turnSeat == seat;
                clockText[i].text = ClockText(left);
                clockText[i].color = left < 60 ? new Color(1, .32f, .25f) : runs ? new Color(.93f, .98f, .72f) : new Color(.46f, .53f, .38f);
                clockButton[i].localPosition = new(clockButton[i].localPosition.x, Mathf.MoveTowards(clockButton[i].localPosition.y, runs ? .055f : .048f, dt * .06f), 0);
            }
        }

        /// <summary>Koltuğun kalan süresi; sunucudan gelen son değerden geriye sayar.</summary>
        public float ClockLeft(int seat) => info == null || (uint)seat >= info.clocks.Length ? 0
            : Mathf.Max(0, info.clocks[seat] - (info.turnSeat == seat ? Time.unscaledTime - clockAt : 0));

        public static string ClockText(float seconds)
        {
            int s = Mathf.CeilToInt(seconds);
            return $"{s / 60}:{s % 60:00}";
        }

        void CueSquares(int code)
        {
            if (code < ParlorHost.BoardCueBase || wood == null || wood.Length == 0) return;
            var kind = (BoardEventKind)(code - ParlorHost.BoardCueBase - 1);
            if (kind == BoardEventKind.Check) Play(wood[Random.Range(0, wood.Length)], .9f, 1.35f);
        }
    }
}
