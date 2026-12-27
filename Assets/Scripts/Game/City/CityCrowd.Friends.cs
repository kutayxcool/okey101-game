using System;
using System.Collections.Generic;
using Okey.Core;
using UnityEngine;

namespace Okey.Game
{
    // Ortak dünyada arkadaşın çevresindeki yayalar: yerleri ağdan gelir, adımları burada atılır.
    internal sealed partial class CityCrowd
    {
        const int One1 = 13;               // bir yayanın bayt boyu
        sealed class Guest { public Folk F; public Greeting Hello; public Vector3 At; public float Yaw, Speed, Heard, Owed; public bool Halt; }
        readonly Dictionary<int, Guest> guests = new();
        readonly List<int> over = new();
        int nextId;

        // Yer santimetreyle: x ve z üçer, y iki bayt.
        internal static void Put(byte[] b, int i, float metres, int size)
        {
            int v = Mathf.RoundToInt(metres * 100);
            for (int k = 0; k < size; k++) b[i + k] = (byte)(v >> 8 * k);
        }
        internal static float Get(byte[] b, int i, int size)
        {
            int v = 0;
            for (int k = 0; k < size; k++) v |= b[i + k] << 8 * k;
            int up = 32 - 8 * size;
            return (v << up >> up) / 100f;
        }

        internal byte[] Pack(byte me)
        {
            int n = Mathf.Min(all.Count, 30);
            var b = new byte[2 + n * One1];
            (b[0], b[1]) = ((byte)TownTag.Folks, me);
            for (int k = 0; k < n; k++)
            {
                var o = all[k];
                int i = 2 + k * One1;
                var p = o.F.Frame.localPosition;
                (b[i], b[i + 1], b[i + 2]) = ((byte)o.Id, (byte)o.Seed, (byte)(o.Seed >> 8 | (o.Cop ? 64 : 0) | (o.Halt || o.Hello.Busy ? 128 : 0)));
                Put(b, i + 3, p.x, 3);
                Put(b, i + 6, p.y, 2);
                Put(b, i + 8, p.z, 3);
                b[i + 11] = (byte)Mathf.RoundToInt(Mathf.Repeat(o.F.Frame.localEulerAngles.y, 360) / 360 * 255);
                b[i + 12] = (byte)Mathf.Clamp(o.Speed * 25, 0, 255);
            }
            return b;
        }

        internal void Follow(byte[] b)
        {
            if (b.Length < 2 || (b.Length - 2) % One1 != 0 || !HouseMode.Eye) return;
            var me = transform.InverseTransformPoint(HouseMode.Eye.transform.position);
            for (int i = 2; i < b.Length; i += One1)
            {
                int key = b[1] << 8 | b[i], seed = b[i + 1] | (b[i + 2] & 3) << 8;
                bool officer = (b[i + 2] & 64) != 0;
                var at = new Vector3(Get(b, i + 3, 3), Get(b, i + 6, 2), Get(b, i + 8, 3));
                float yaw = b[i + 11] / 255f * 360;
                if (!guests.TryGetValue(key, out var g))
                {
                    if ((at - me).sqrMagnitude > 80 * 80) continue;
                    var f = Dress(seed, officer);
                    if (f == null) continue;
                    guests[key] = g = new Guest { F = f, Hello = Greeting.Attach(f, seed) };
                    g.Hello.Off = officer;
                    f.Frame.localPosition = at;
                    f.Frame.localRotation = Quaternion.Euler(0, yaw, 0);
                    StreetBuilder.SetLayer(f.Frame, StreetBuilder.Outside);
                    Dare(f, officer, b[i], seed).From = b[1];
                }
                (g.At, g.Yaw, g.Speed, g.Halt, g.Heard) = (at, yaw, b[i + 12] / 25f, (b[i + 2] & 128) != 0, Time.time);
            }
        }

        void Guests(Vector3 me, Transform eye)
        {
            over.Clear();
            foreach (var (key, g) in guests)
            {
                if (FightMark.Holds(g.F)) { g.Heard = Time.time; continue; }
                var frame = g.F.Frame;
                float far = (frame.localPosition - me).magnitude;
                if (Time.time - g.Heard > 2 || far > 90) { over.Add(key); continue; }
                float dt = Time.deltaTime;
                if (!g.Hello.Busy)
                {
                    // Haber gelene kadar aynı yönde yürür, geleni yumuşakça yakalar.
                    g.At += Quaternion.Euler(0, g.Yaw, 0) * Vector3.forward * (g.Speed * dt);
                    var from = frame.localPosition;
                    frame.localPosition = (g.At - from).sqrMagnitude > 16 ? g.At : Vector3.Lerp(from, g.At, 1 - Mathf.Exp(-dt * 7));
                    frame.localRotation = Quaternion.RotateTowards(frame.localRotation, Quaternion.Euler(0, g.Yaw, 0), dt * 240);
                }
                g.F.Look = far < 3.2f ? eye.position : null;
                g.Hello.Wave();
                g.Owed += dt;
                int every = far > 28 ? 3 : far > 15 ? 2 : 1;
                if ((Time.frameCount + key) % every != 0) continue;
                g.F.Tick(g.Owed, g.Hello.Busy || g.Halt ? 0 : g.Speed);
                g.Owed = 0;
            }
            foreach (int key in over) { guests[key].F.Free(); guests.Remove(key); }
        }

        internal int Own => all.Count;
        internal int Theirs => guests.Count;

        /// <summary>Arkadaşlar gitti: onların yayaları da kalkar.</summary>
        internal void Alone()
        {
            foreach (var g in guests.Values) g.F.Free();
            guests.Clear();
        }

        // Yakında arkadaşın yayası varsa bizimki o kadar az olur: sokak iki kat kalabalık görünmez.
        int Near(Vector3 me)
        {
            int n = 0;
            foreach (var g in guests.Values) if ((g.At - me).sqrMagnitude < 55 * 55) n++;
            return n;
        }

        Folk Dress(int seed, bool officer)
        {
            var f = Folk.Create(transform, officer ? 3 : seed % 8, Cosmetics.Set(0, Cosmetics.Slot.Outfit, officer ? 1 : seed % 6), officer ? 903 : seed);
            if (f == null) return null;
            if (officer) { OwnDen.Cap(f); f.Frame.name = Officer; }
            f.Hands = FolkHands.Swing;
            return f;
        }
    }
}
