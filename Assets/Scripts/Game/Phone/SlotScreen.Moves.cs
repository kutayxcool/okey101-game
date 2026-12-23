using System.Collections;
using System.Collections.Generic;
using Okey.Core.Mobile;
using UnityEngine;

namespace Okey.Game
{
    // Oyunların kendine özgü hareketleri: viking baltası, lazerler, altın toplayan ejder ve hazine haritası.
    internal sealed partial class SlotScreen
    {
        readonly List<Piece> dragons = new();              // bu çevirmede gelen, daha toplamayan ejderler

        // Viking baltasını vurur, makarası bir sıra kayar.
        IEnumerator Push(SlotFrame f)
        {
            int reel = 0;
            for (int i = 0; i < G.Cells; i++) if (Tall(f.Grid[i]) && grid[i]?.Value != f.Value[i]) { reel = i / G.Rows; break; }
            int first = reel * G.Rows;
            bool down = grid[first] != null && Tall(grid[first].Symbol);
            var way = down ? Vector2.down : Vector2.up;
            var fresh = Make(f, down ? first : first + G.Rows - 1);
            fresh.At -= way * ch;
            loose.Clear();
            loose.Add(fresh);
            var moved = new List<Piece> { fresh };
            for (int r = 0; r < G.Rows; r++) if (grid[first + r] != null) moved.Add(grid[first + r]);
            var from = moved.ConvertAll(p => p.At);
            void Slide(float q) { for (int i = 0; i < moved.Count; i++) moved[i].At = moved[i].To = from[i] + way * (ch * q); }
            ScreenSound.Play("kilic", .8f);
            yield return Over(.24f, t =>
            {
                Slide(-.09f * Mathf.Sin(t * Mathf.PI * .5f));
                foreach (var p in moved) if (Tall(p.Symbol)) p.Flash = .7f * t;
            });
            ScreenSound.Play("itis", .9f);
            yield return Over(.20f, t => Slide(Mathf.Lerp(-.09f, 1, t * t)));
            loose.Clear();
            for (int r = 0; r < G.Rows; r++) grid[first + r] = f.Grid[first + r] < 0 ? null : Make(f, first + r);
            Kick(down ? -13 : 9);
            Shake(9);
            Dust(reel);
            var hit = World(new Vector2(-bw / 2 + (reel + .5f) * cw, down ? -bh / 2 : bh / 2));
            Sparks.Spray(hit, -way, 1.1f, 16, cw * 5, look.Tint(look.Stepped), cw * .3f);
            Sparks.Wave(hit, look.Tint(look.Stepped), cw * 2.2f, .4f);
            Rise(World(new Vector2(-bw / 2 + (reel + .5f) * cw, bh * .22f)), "x" + f.Factor, 84, over);
            yield return Over(.22f, t => { for (int r = 0; r < G.Rows; r++) if (grid[first + r] is { } p && Tall(p.Symbol)) p.Flash = .6f * (1 - t); });
        }

        // Küme kalmayınca lazerler dolar ve satırlarını, sütunlarını yakar; kazancı ve kırıkları Wins canlandırır.
        IEnumerator Blast(SlotFrame f)
        {
            var guns = new List<Piece>();
            foreach (var p in grid) if (p != null && p.Symbol == G.Special) guns.Add(p);
            ScreenSound.Play("gerilim", .5f, 1.5f);
            yield return Over(.42f, t =>
            {
                foreach (var p in guns)
                {
                    p.Glow = t;
                    p.Flash = .5f * t * t;
                    p.Scale = 1 + .22f * t;
                    p.Turn = .10f * t * Mathf.Sin(t * 46);
                }
            });
            ScreenSound.Play("lazer", .9f);
            Shake(8 + 4 * guns.Count);
            Kick(-9);
            foreach (var p in guns)
            {
                var tone = Tint(p);
                Sparks.Wave(World(p.At), tone, cw * 2.6f, .5f);
                if ((p.Value & 1) != 0) { Sparks.Spray(World(new Vector2(-bw / 2, p.At.y)), Vector2.right, .7f, 10, cw * 5, tone, cw * .4f); Sparks.Spray(World(new Vector2(bw / 2, p.At.y)), Vector2.left, .7f, 10, cw * 5, tone, cw * .4f); }
                if ((p.Value & 2) != 0) { Sparks.Spray(World(new Vector2(p.At.x, -bh / 2)), Vector2.up, .7f, 10, cw * 5, tone, cw * .4f); Sparks.Spray(World(new Vector2(p.At.x, bh / 2)), Vector2.down, .7f, 10, cw * 5, tone, cw * .4f); }
            }
            yield return Over(.55f, t =>
            {
                beams.Clear();
                float q = ScreenKit.Out(t * 5), power = Mathf.Clamp01((1 - t) * 2.6f);
                foreach (var p in guns)
                {
                    var tone = Tint(p);
                    if ((p.Value & 1) != 0) beams.Add((new Vector2(Mathf.Lerp(p.At.x, -bw / 2 - 20, q), p.At.y), new Vector2(Mathf.Lerp(p.At.x, bw / 2 + 20, q), p.At.y), tone, power));
                    if ((p.Value & 2) != 0) beams.Add((new Vector2(p.At.x, Mathf.Lerp(p.At.y, -bh / 2 - 20, q)), new Vector2(p.At.x, Mathf.Lerp(p.At.y, bh / 2 + 20, q)), tone, power));
                }
            });
            beams.Clear();
            Settle();
        }

        // Ejder kükrer, tahtadaki bütün değerler ağzına akar.
        IEnumerator Gather()
        {
            var totals = dragons.ConvertAll(d => d.Value);
            foreach (var d in dragons) d.Value = 0;
            for (int k = 0; k < dragons.Count; k++)
            {
                var d = dragons[k];
                var at = World(d.At);
                ScreenSound.Play(G is GoldSlot ? "kukreme" : "vin", .9f);
                Shake(14);
                Sparks.Wave(at, Tint(d), cw * 5, .8f);
                Sparks.Firework(at, Tint(d), cw * 1.4f, 30);
                yield return Hop(d.Cell);
                int n = 0;
                foreach (var p in grid)
                {
                    if (p == null || p == d || p.Value == 0) continue;
                    ScreenSound.Play("para", .5f, 1 + Mathf.Min(.7f, n++ * .05f));
                    p.Flash = .8f;
                    var from = World(p.At);
                    Sparks.Spray(from, (at - from).normalized, .3f, 6, (at - from).magnitude * 2.2f, ScreenKit.Hex("FFD873"), cw * .3f);
                    d.Value += p.Value;
                    d.Since = 0;
                    d.Power = .5f;
                    yield return Over(.10f, t => { p.Flash = .8f * (1 - t); Sparks.Trail(Vector2.Lerp(from, at, t), new Color(1, .82f, .35f, .7f), cw * .4f); });
                    p.Flash = 0;
                }
                d.Value = totals[k];
                ScreenSound.Play("kazan0", .8f);
                Rise(at, d.Value + "x", 72, over);
                Sparks.Burst(at, ScreenKit.Hex("FFD873"), cw * .8f, 14);
                yield return Over(.35f, t => { d.Glow = 1 - t; d.Scale = 1 + .22f * Mathf.Sin(t * Mathf.PI); });
                d.Scale = 1;
                d.Glow = 0;
            }
            dragons.Clear();
        }

        // Harita parçaları göstergeye uçar; üçüncü parça sandığı açar.
        IEnumerator Maps(SlotSpin spin)
        {
            var found = new List<Piece>();
            foreach (var p in grid) if (p != null && p.Symbol == G.Special) found.Add(p);
            int had = spin.Meter - found.Count;
            foreach (var p in found)
            {
                ScreenSound.Play("cek", .6f);
                Vector2 from = World(p.At), to = badge.anchoredPosition;
                p.Glow = 1;
                var fly = Symbol(over, Id, G.Special, from.x, from.y, p.Side);
                yield return Over(.42f, t =>
                {
                    float q = ScreenKit.InOut(t);
                    fly.rectTransform.anchoredPosition = Vector2.Lerp(from, to, q) + Vector2.up * 90 * Mathf.Sin(q * Mathf.PI);
                    fly.rectTransform.localScale = Vector3.one * (1.25f - .6f * q);
                    fly.rectTransform.localRotation = Quaternion.Euler(0, 0, 360 * q);
                    Sparks.Trail(fly.rectTransform.anchoredPosition, new Color(1, .85f, .5f, .5f), 50);
                });
                Destroy(fly.gameObject);
                p.Glow = 0;
                had++;
                Meter(new SlotSpin { Meter = had });
                if (had % PirateSlot.MapNeed == 0) badgeNumber.Value = $"{PirateSlot.MapNeed}/{PirateSlot.MapNeed}";
                Punch.Hit(badgeNumber, .4f);
                Sparks.Flash(to, new Color(1, .8f, .3f, .8f), 300);
                ScreenSound.Play("carpan", .6f, 1 + .12f * (had % PirateSlot.MapNeed));
            }
            if (spin.Prize > 0) yield return Chest(spin);
            Meter(spin);
        }

        IEnumerator Chest(SlotSpin spin)
        {
            var at = World(default);
            var layer = ScreenKit.Node(over, at.x, at.y, 10, 10, "Sandık");
            var group = layer.gameObject.AddComponent<CanvasGroup>();
            var rays = ScreenKit.Pic(layer, "isin", 0, 0, 1000, 1000);
            rays.material = ScreenKit.Glow;
            rays.color = Color.clear;
            rays.gameObject.AddComponent<SlowTurn>().Speed = 40;
            var chest = Symbol(layer, Id, G.Scatter, 0, 0, Mathf.Min(360, bh * .55f));
            foreach (var p in grid) if (p != null) { p.Dim = .4f; p.Grey = .5f; }
            yield return Over(.45f, t => chest.rectTransform.anchoredPosition = new Vector2(0, (1 - ScreenKit.Bounce(t)) * bh * .8f));
            ScreenSound.Play("itis", .7f);
            Shake(8);
            yield return Over(.7f, t => { chest.rectTransform.localRotation = Quaternion.Euler(0, 0, 9 * Mathf.Sin(t * 60) * t); chest.rectTransform.localScale = Vector3.one * (1 + .12f * t); rays.color = ScreenKit.Hex("FFC84A", .7f * t); });
            chest.rectTransform.localRotation = Quaternion.identity;
            ScreenSound.Play("kutuac");
            ScreenSound.Play("kazan1", .8f);
            Shake(16);
            Sparks.Coins(at, Mathf.Clamp(16 + spin.Prize / 3, 16, 46), H * 1.3f, 54, 1.1f);
            Sparks.Firework(at, ScreenKit.Hex("FFC84A"), 220, 30);
            Sparks.Wave(at, ScreenKit.Hex("FFE08A"), bw * .8f, .7f);
            var number = BigNumber.On(layer, 0, 0, 150, room: bw * .8f);
            number.Value = spin.Prize + "x";
            yield return Over(.45f, t =>
            {
                chest.rectTransform.localScale = Vector3.one * (1.12f + .5f * t);
                chest.color = new Color(1, 1, 1, 1 - .75f * t);
                number.transform.localScale = Vector3.one * ScreenKit.Back(t);
            });
            roundPay += spin.Prize * 100L;
            ShowWin(roundPay);
            Sparks.Fly(at, WinAt, Mathf.Clamp(6 + spin.Prize / 5, 6, 24), 44);
            yield return Wait(.7f);
            yield return Over(.25f, t => { group.alpha = 1 - t; layer.localScale = Vector3.one * (1 + .2f * t); });
            Destroy(layer.gameObject);
            Settle();
        }
    }
}
