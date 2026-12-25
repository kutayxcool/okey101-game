using System.Collections.Generic;
using Okey.Core.Mobile;
using UnityEngine;
using UnityEngine.UI;

namespace Okey.Game
{
    // Slot tahtasının canlılığı: yaylanan tahta, ezilip toparlanan simgeler, kırıklar, kazanç çizgileri ve ampuller.
    internal sealed partial class SlotScreen
    {
        struct Shard { public Vector2 At, Speed; public float Size, Turn, Spin, Age, Life; public Vector4 Uv; }

        static readonly Color[] papers = { ScreenKit.Hex("FF4A6A"), ScreenKit.Hex("FFC72B"), ScreenKit.Hex("3FD07A"), ScreenKit.Hex("4AA8FF"), ScreenKit.Hex("C06AFF") };
        readonly List<Shard> shards = new();
        readonly List<(Vector2 a, Vector2 b, Color tone)> edges = new();
        readonly List<(Vector2[] points, float length, Color tone)> paths = new();
        List<SlotWin> shown;
        float shownAt, hot, sweep = -1, sweepNext, thump;
        int hotColumn = -1;
        bool whirl, cheer;
        Vector2 home;
        float kick, kickSpeed;
        LightRing ring;
        Bolts bolts;
        RectTransform winBox;

        Vector2 WinAt => winBox.anchoredPosition;

        void BuildBoard(Vector2 at)
        {
            home = at;
            board = ScreenKit.Node(Root, at.x, at.y, bw, bh, "Makaralar");
            // Tahta her karede çizilir; kendi tuvali ekranın geri kalanını yeniden kurdurmaz.
            board.gameObject.AddComponent<Canvas>().additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2;
            var back = ScreenKit.Pic(board, "isin", 0, 0, bw * 1.9f, bw * 1.9f);
            back.material = ScreenKit.Glow;
            back.color = ScreenKit.Hex(accent, .16f);
            back.gameObject.AddComponent<SlowTurn>().Speed = 3;
            ScreenKit.Plate(board, 0, -6, bw + 40, bh + 38, new Color(0, 0, 0, .34f), 30);
            var frame = ScreenKit.Plate(board, 0, 0, bw + 26, bh + 26, ScreenKit.Hex(look.Panel, .985f), 26, .30f); // arkadaki ay, güneş leke gibi görünmesin
            ScreenKit.Rim(frame.transform, ScreenKit.Hex(accent, .95f), 26, 5);
            ScreenKit.Rim(frame.transform, new Color(1, 1, 1, .5f), 26, 1.4f);
            if (!tumbles || G is CakeSlot)
                for (int c = 0; c < G.Reels; c++)
                {
                    // Makaranın kendi zemini ve aralarındaki ince ışık.
                    if (c == side) { SideFrame(); continue; }
                    ScreenKit.Plate(board, ColX(c), 0, cw - 6, bh, new Color(1, 1, 1, c % 2 == 0 ? .055f : .03f), 14);
                    if (c > 0) ScreenKit.Plate(board, -bw / 2 + c * cw, 0, 2, bh, ScreenKit.Hex(accent, .35f), 0);
                }
            var view = ScreenKit.Node(board, 0, 0, bw + 14, bh + 14, "Pencere");
            view.gameObject.AddComponent<RectMask2D>();
            tiles = QuadSheet.On(view, ScreenKit.Tex("ekran"));
            glow = QuadSheet.On(view, ScreenKit.Tex("parca"), true);
            halo = QuadSheet.On(view, ScreenKit.Tex("isin"), true, "Hale");
            art = QuadSheet.Rich(view, ScreenKit.Tex("s" + Id));
            marks = QuadSheet.On(view, ScreenKit.Tex("rakam0"));
            lines = QuadSheet.On(view, ScreenKit.Tex("parca"), true);
            if (side >= 0) SideMark();
            ring = LightRing.On(board, bw + 24, bh + 24, 25, ScreenKit.Hex(accent), 48, 11);
            sweepNext = Time.unscaledTime + 1.2f;
        }

        void Live()
        {
            float dt = Mathf.Min(.04f, Time.unscaledDeltaTime), now = Time.unscaledTime;
            if (cycle != null && now > cycleAt) NextLine();
            hot = Mathf.MoveTowards(hot, hotColumn >= 0 ? 1 : 0, dt * 4);
            // Tahta yaylanır; gerilimde yavaşça yaklaşır.
            kickSpeed += (-kick * 520 - kickSpeed * 20) * dt;
            kick += kickSpeed * dt;
            board.anchoredPosition = home + new Vector2(0, kick);
            board.localScale = Vector3.one * (1 + .045f * ScreenKit.InOut(hot));
            foreach (var p in grid)
            {
                if (p == null || p.Since < 0) continue;
                p.Since += dt * (Rush ? 2 : 1);
                if (p.Since > .55f) p.Since = -1;
            }
            if (boss is { Since: >= 0 } && (boss.Since += dt * (Rush ? 2 : 1)) > .55f) boss.Since = -1;
            if (hotColumn >= 0 && now > thump)
            {
                thump = now + .34f;
                ScreenSound.Play("kalp", .8f);
                float x = ColX(hotColumn);
                Sparks.Spray(World(new Vector2(x, -bh / 2)), Vector2.up, .5f, 8, bh * 1.3f, ScreenKit.Hex("FFB03A"), 40);
            }
            if (!running && now > sweepNext) { sweep = 0; sweepNext = now + 4.6f; }
            if (sweep >= 0) { sweep += dt; if (sweep > 2.2f) sweep = -1; }
            ring.Now = hotColumn >= 0 ? LightRing.Beat.Hot : cheer || cycle != null ? LightRing.Beat.Win : whirl ? LightRing.Beat.Spin : free ? LightRing.Beat.Free : LightRing.Beat.Idle;
            for (int i = shards.Count - 1; i >= 0; i--)
            {
                var s = shards[i];
                s.Age += dt;
                if (s.Age >= s.Life) { shards[i] = shards[^1]; shards.RemoveAt(shards.Count - 1); continue; }
                s.Speed.y -= cw * 17 * dt;
                s.At += s.Speed * dt;
                s.Turn += s.Spin * dt;
                shards[i] = s;
            }
        }

        /// <summary>Simgeler yere değince ezilir, sonra yaylanarak toparlanır; düşerken uzar.</summary>
        static (float x, float y) Squash(Piece p)
        {
            if (p.Since < 0) return Mathf.Abs(p.At.y - p.To.y) > 3 ? (.94f, 1.09f) : (1, 1);
            float k = p.Power * .24f * Mathf.Exp(-9 * p.Since) * Mathf.Cos(p.Since * 25);
            return (1 + k * .85f, 1 - k);
        }

        static void Touch(Piece p, float power) { p.At = p.To; p.Since = 0; p.Power = power; }

        // Beklerken tahtanın üstünden çaprazlama geçen ışık.
        float Sweep(int cell)
        {
            if (sweep < 0 || running) return 0;
            float q = (sweep - (cell / G.Rows + cell % G.Rows) * .07f) / .75f;
            return q is > 0 and < 1 ? q : 0;
        }

        void Kick(float power) => kickSpeed += power * 26;

        // Makara durunca dibinden kalkan toz.
        void Dust(int c)
        {
            var at = World(new Vector2(ColX(c), -bh / 2 + 6));
            var tone = Color.Lerp(ScreenKit.Hex(accent), Color.white, .5f);
            Sparks.Spray(at, Vector2.left, .5f, 4, cw * 2.6f, tone, 26);
            Sparks.Spray(at, Vector2.right, .5f, 4, cw * 2.6f, tone, 26);
        }

        /// <summary>Simge kendi resminin parçalarına ayrılır.</summary>
        void Shatter(Piece p, int n)
        {
            if (p.Symbol < 0 || shards.Count > 420) return;
            var uv = QuadSheet.Cell(look.Face(p.Symbol, p.Value), 4, AtlasRows(art.mainTexture));
            float s = p.Side * p.Scale, each = s / n, du = (uv.z - uv.x) / n, dv = (uv.w - uv.y) / n;
            for (int x = 0; x < n; x++)
                for (int y = 0; y < n; y++)
                {
                    var off = new Vector2((x + .5f) / n - .5f, (y + .5f) / n - .5f);
                    shards.Add(new Shard
                    {
                        At = p.At + off * s, Speed = off * (s * Random.Range(4.5f, 9f)) + Random.insideUnitCircle * s * 1.4f + Vector2.up * s * Random.Range(1.2f, 3.4f), Size = each * 1.08f,
                        Spin = Random.Range(-11f, 11f), Life = Random.Range(.45f, .8f), Uv = new Vector4(uv.x + x * du, uv.y + y * dv, uv.x + (x + 1) * du, uv.y + (y + 1) * dv)
                    });
                }
        }

        void DrawShards()
        {
            foreach (var s in shards)
            {
                float t = s.Age / s.Life, size = s.Size * (1 - .55f * t * t);
                art.Add(s.At.x, s.At.y, size, size, s.Uv, new Color(1, 1, 1, Mathf.Clamp01((1 - t) * 3)), s.Turn, new Vector4(0, 0, .75f * Mathf.Clamp01(1 - t * 3.5f), 0));
            }
        }

        // ---------- Kazancın çizgileri ----------

        /// <summary>Kazananların çevresini ve çizgilerini hazırlar. only: yalnız o kazanç; -1 hepsi.</summary>
        void Show(List<SlotWin> wins, int only)
        {
            shown = wins;
            shownAt = Time.unscaledTime;
            edges.Clear();
            paths.Clear();
            for (int k = 0; k < wins.Count; k++)
            {
                if (only >= 0 && k != only || wins[k].Cells.Length == 0) continue;
                var w = wins[k];
                var tone = w.Line >= 0 ? lineTones[w.Line % lineTones.Length] : Color.Lerp(grid[w.Cells[0]] is { } lead ? Tint(lead) : Color.white, Color.white, .25f);
                var set = new HashSet<int>(w.Cells);
                if (giant >= 0) for (int i = GiantFrom * G.Rows; i < (GiantTo + 1) * G.Rows; i++) set.Add(i);
                Edge(set, tone);
                if (w.Line < 0) continue;
                var rows = G is LineSlot l ? l.Lines[w.Line] : GemsSlot.Five[w.Line];
                var points = new Vector2[rows.Length + 2];
                points[0] = Spot(rows[0]) - new Vector2(cw * .5f, 0);
                for (int c = 0; c < rows.Length; c++) points[c + 1] = Spot(c * G.Rows + rows[c]);
                points[^1] = points[^2] + new Vector2(cw * .5f, 0);
                float length = 0;
                for (int i = 1; i < points.Length; i++) length += (points[i] - points[i - 1]).magnitude;
                paths.Add((points, length, tone));
            }
        }

        // Kümenin dış çevresi: iki kazananın arasındaki kenar çizilmez.
        void Edge(HashSet<int> set, Color tone)
        {
            foreach (int cell in set)
            {
                int c = cell / G.Rows, r = cell % G.Rows;
                var at = Spot(cell);
                float x = cw / 2 - 2, y = CellH(c) / 2 - 2;
                bool even = heights == null;
                if (r == 0 || !set.Contains(cell - 1)) edges.Add((at + new Vector2(-x, y), at + new Vector2(x, y), tone));
                if (r == Rows(c) - 1 || !set.Contains(cell + 1)) edges.Add((at + new Vector2(-x, -y), at + new Vector2(x, -y), tone));
                if (c == 0 || !even || !set.Contains(cell - G.Rows)) edges.Add((at + new Vector2(-x, -y), at + new Vector2(-x, y), tone));
                if (c == G.Reels - 1 || !even || !set.Contains(cell + G.Rows)) edges.Add((at + new Vector2(x, -y), at + new Vector2(x, y), tone));
            }
        }

        void PaintLines()
        {
            if (shown == null && beams.Count == 0) { lines.Clear(); return; }
            float age = Time.unscaledTime - shownAt, reach = ScreenKit.Out(age / .34f);
            lines.Begin();
            foreach (var (a, b, tone, power) in beams)
            {
                float wave = power * (.85f + .15f * Mathf.Sin(Time.unscaledTime * 60 + a.x));
                lines.Beam(a, b, ch * .95f * wave, new Color(tone.r, tone.g, tone.b, .55f * power));
                lines.Beam(a, b, ch * .42f * wave, new Color(tone.r, tone.g, tone.b, .9f * power));
                lines.Beam(a, b, ch * .16f * wave, new Color(1, 1, 1, power));
            }
            if (shown == null) { lines.End(); return; }
            foreach (var (a, b, tone) in edges)
            {
                float wave = .5f + .5f * Mathf.Sin(age * 9 - (a.x + b.x - a.y - b.y) * .008f);
                lines.Beam(a, b, 15, new Color(tone.r, tone.g, tone.b, reach * (.30f + .40f * wave)));
                lines.Beam(a, b, 4.5f, new Color(1, 1, 1, reach * (.35f + .6f * wave)));
            }
            foreach (var (points, length, tone) in paths)
            {
                float left = length * reach, pulse = Mathf.Repeat(age * .8f - .3f, 1.15f) * length, at = 0;
                Vector2 head = points[0];
                for (int i = 1; i < points.Length && left > 0; i++)
                {
                    var d = points[i] - points[i - 1];
                    float len = d.magnitude, part = Mathf.Min(1, left / len);
                    head = points[i - 1] + d * part;
                    lines.Beam(points[i - 1], head, 22, new Color(tone.r, tone.g, tone.b, .55f));
                    lines.Beam(points[i - 1], head, 7, new Color(1, 1, 1, .9f));
                    if (reach >= 1 && pulse >= at && pulse <= at + len)
                    {
                        var p = points[i - 1] + d * ((pulse - at) / len);
                        lines.Add(p.x, p.y, 110, 110, QuadSheet.Cell(0, 4, 4), new Color(1, 1, 1, .8f));
                    }
                    at += len;
                    left -= len;
                }
                if (reach < 1) lines.Add(head.x, head.y, 150, 150, QuadSheet.Cell(1, 4, 4), Color.white);
            }
            lines.End();
        }

        void Settle()
        {
            foreach (var p in grid)
            {
                if (p == null) continue;
                p.Dim = p.Scale = 1;
                p.Glow = p.Grey = p.Flash = p.Shine = p.Turn = 0;
            }
        }

        readonly List<(Vector2 a, Vector2 b, Color tone, float power)> beams = new();

        // Uçan para kazanç kutusuna girdi.
        void Paid(Vector2 at) => CoinIn(winBox);
    }
}
