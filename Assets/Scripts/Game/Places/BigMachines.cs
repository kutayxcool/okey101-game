using System.Collections;
using System.Collections.Generic;
using Okey.Core.Career;
using Okey.Core.Casino;
using UnityEngine;
using Okey.Core;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Okey.Game.Shapes;
using static Okey.Game.HouseRoom;
using static Okey.Game.PlaceKit;

namespace Okey.Game
{
    // Işık halkası: sırayla yanan ampuller iki örgüde toplanır, yalnızca malzeme rengi değişir.
    internal sealed class Twinkle : MonoBehaviour
    {
        readonly Material[] mats = new Material[2];
        Color on, off;
        internal float Pace = .55f;

        internal static Twinkle Add(Transform p, IReadOnlyList<Vector3> spots, float size, int rgb, int dim)
        {
            var t = Root(p, "Ampuller");
            var k = t.gameObject.AddComponent<Twinkle>();
            k.on = Paint(rgb, true).GetColor("_BaseColor");
            k.off = Paint(dim, true).GetColor("_BaseColor");
            var bulb = Lathe(new Vector2(0, -500), new Vector2(354, -354), new Vector2(500, 0), new Vector2(354, 354), new Vector2(0, 500));
            for (int half = 0; half < 2; half++)
            {
                var parts = new List<CombineInstance>();
                for (int i = half; i < spots.Count; i += 2) parts.Add(new CombineInstance { mesh = bulb, transform = Matrix4x4.TRS(spots[i], Quaternion.identity, Vector3.one * size) });
                var mesh = new Mesh { name = "Ampuller" };
                mesh.CombineMeshes(parts.ToArray(), true, true);
                k.mats[half] = new Material(Bootstrap.Current.unlit);
                Vessel(t, "Ampul", mesh, k.mats[half]);
            }
            return k;
        }

        void Update()
        {
            bool odd = Mathf.Repeat(Time.time, Pace * 2) < Pace;
            mats[0].SetColor("_BaseColor", odd ? on : off);
            mats[1].SetColor("_BaseColor", odd ? off : on);
        }
    }

    // Büyük makineler: birkaç taburenin baktığı tek gösteri. Oturanın önündeki küçük ekran seçimini gösterir.
    internal abstract class BigMachine : CasinoMachine
    {
        protected const int W = 720, H = 400;
        readonly List<Transform> desks = new();

        /// <summary>Taburenin önündeki ayaklı ekran; canlı tuval oturanın önüne taşınır.</summary>
        protected void Desk(Vector3 stool, float yaw, int accent, float ahead = .86f)
        {
            var d = Group(transform, "Konsol", stool + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, ahead), yaw);
            var skin = Finish(0x0d0f14, .9f);
            Disc(d, new(0, .015f, 0), .40f, .03f, 0xb98d45);
            Disc(d, new(0, .45f, 0), .07f, .86f, 0x14161c);
            Disc(d, new(0, .10f, 0), .12f, .10f, 0xb98d45);
            var head = Root(d, "Başlık", new(0, .98f, 0));
            head.localEulerAngles = new(42, 0, 0);
            Soft(head, Vector3.zero, new(.66f, .39f, .06f), .024f, skin, "Kasa");
            Block(head, new(0, 0, -.031f), new(.614f, .346f, .004f), Paint(0x070b14, true), 0x070b14);
            foreach (int s in new[] { -1, 1 })
            {
                Block(head, new(s * .311f, 0, -.032f), new(.01f, .362f, .008f), Gold, 0xd2a142);
                Block(head, new(0, s * .177f, -.032f), new(.632f, .01f, .008f), Gold, 0xd2a142);
            }
            Block(head, new(0, .187f, -.022f), new(.6f, .008f, .02f), Paint(accent, true), accent);
            StreetKit.Sign(head, "OYNAMAK İÇİN OTUR", new(0, 0, -.0345f), .03f, new Color(1, .86f, .5f));
            StreetKit.Blocker(d, new(0, .5f, 0), new(.5f, 1, .2f));
            desks.Add(head);
        }

        protected void OpenScreen()
        {
            Screen = new MachineScreen(desks[0], new(0, 0, -.036f), Vector3.zero, .608f, W, H, 0x070b14);
            Draw();
        }
        protected virtual void Draw() { }

        protected override void Seated()
        {
            if (Screen == null || desks.Count == 0) return;
            Screen.Root.SetParent(desks[Chair], false);
        }

        internal override void Near(bool on) { if (Screen != null) Screen.On = on && Here; }
        /// <summary>Oyuncu bu makinede oturuyor mu (küçük ekran yalnızca onun için yanar)?</summary>
        protected bool Here { get; private set; }
        internal override void SatDown(HouseSpot spot) { Here = true; base.SatDown(spot); }
        protected override void Leaving() { Here = false; Near(false); }

        protected static bool Up(Keyboard k) => k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame;
        protected static bool Down(Keyboard k) => k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame;

        protected int Choice;
        protected abstract int Choices { get; }
        protected override bool Extra(Keyboard keys)
        {
            int step = Down(keys) ? 1 : Up(keys) ? -1 : 0;
            if (step == 0) return false;
            Choose(((Choice + step) % Choices + Choices) % Choices);
            return true;
        }
        internal void Choose(int i)
        {
            if (!Idle) return;
            Choice = i;
            Won = false;
            MachineSounds.Play(Sound, MachineSounds.Cue.Click);
            Changed();
        }
    }

    // ---------- Dev çarkıfelek ----------

    internal sealed class WheelMachine : BigMachine
    {
        internal const float R = 2.1f, Axis = 2.62f;
        internal static readonly int[] Tones = { 0x20283a, 0x0e6a48, 0x1d4c9c, 0x6a2a9e, 0xb01626, 0xdca32a };
        Transform rotor, flap;
        Twinkle bulbs;
        readonly Image[] rows = new Image[6];
        readonly Text[] pays = new Text[6];
        float turn, kick;

        protected override int Choices => 6;
        internal override string Keys => $"[↑] [↓] Sayın: {BigWheel.Pay[Choice]}     [Boşluk] Çarkı çevir     [←] [→] Bahis     [E] Kalk";
        internal override string Running => "Çark dönüyor…";
        protected override float Fov => 80;
        static float Slice => 360f / BigWheel.Wheel.Length;

        internal static WheelMachine Build(Transform p, CareerRunner runner, HouseLayout layout, Vector3 at, float yaw)
        {
            var g = Group(p, "Dev Çarkıfelek", at, yaw);
            var m = g.gameObject.AddComponent<WheelMachine>();
            m.Stand();
            for (int i = 0; i < 5; i++)
            {
                var stool = new Vector3(-2.4f + 1.2f * i, 0, -3.5f);
                float face = Mathf.Atan2(-stool.x, 3.0f) * Mathf.Rad2Deg * .55f;
                m.Desk(stool, face, 0xdca32a, .98f);
                var chair = Stool(g, stool, face, 0x1c6b4c);
                var eye = stool + new Vector3(0, 1.44f, .1f);
                var target = new Vector3(0, Axis - 1.25f, 0);
                if (i == 0) m.Setup(runner, CareerVenue.RiskRich, "Dev Çarkıfelek", layout, chair, eye, target);
                else m.AddSeat(layout, chair, eye, target);
            }
            m.OpenScreen();
            m.Turn(Slice * 3);
            m.Freeze(m.rotor, m.flap, m.bulbs.transform, m.Screen.Root);
            m.Display();
            m.Near(false);
            return m;
        }

        void Turn(float a)
        {
            turn = Mathf.Repeat(a, 360);
            rotor.localRotation = Quaternion.Euler(0, 0, turn);
        }

        void Stand()
        {
            var g = transform;
            Material marble = Finish(0x101216, .9f), gold = Gold;
            Soft(g, new(0, .10f, .1f), new(3.6f, .20f, 1.1f), .03f, marble, "Kaide");
            Soft(g, new(0, .26f, .1f), new(3.0f, .14f, .8f), .03f, gold, "Kaide başı");
            foreach (int s in new[] { -1, 1 })
            {
                var leg = Soft(g, new(s * .62f, 1.46f, .30f), new(.24f, 2.6f, .20f), .04f, marble, "Ayak");
                leg.localEulerAngles = new(0, 0, s * 9);
                Block(g, new(s * .62f, 1.46f, .195f), new(.05f, 2.4f, .02f), gold, 0xd2a142).localEulerAngles = new(0, 0, s * 9);
            }
            // Sabit çerçeve: altın halka, içinde ampuller.
            Vector3 Rim(float deg, float r, float z) => new(Mathf.Sin(deg * Mathf.Deg2Rad) * r, Axis + Mathf.Cos(deg * Mathf.Deg2Rad) * r, z);
            var hoop = new List<Vector3>();
            for (int i = 0; i < 72; i++) hoop.Add(Rim(i * 5, R + .11f, .02f));
            Put(g, "Çerçeve", Tube(hoop, .085f, 10, true), gold);
            var spots = new List<Vector3>();
            for (int i = 0; i < 48; i++) spots.Add(Rim(i * 7.5f, R + .11f, -.075f));
            bulbs = Twinkle.Add(g, spots, .062f, 0xfff0b8, 0x8a5a18);

            rotor = Root(g, "Çark", new(0, Axis, 0));
            int n = BigWheel.Wheel.Length;
            for (int kind = 0; kind < 6; kind++)
            {
                var v = new List<Vector3>();
                var t = new List<int>();
                for (int i = 0; i < n; i++)
                {
                    if (BigWheel.Wheel[i] != kind) continue;
                    for (int b = 0; b < 3; b++)
                    {
                        float a0 = (i - .5f + b / 3f) * Slice * Mathf.Deg2Rad, a1 = (i - .5f + (b + 1) / 3f) * Slice * Mathf.Deg2Rad;
                        int k = v.Count;
                        v.Add(new(Mathf.Sin(a0) * .62f, Mathf.Cos(a0) * .62f, -.05f)); v.Add(new(Mathf.Sin(a0) * R, Mathf.Cos(a0) * R, -.05f));
                        v.Add(new(Mathf.Sin(a1) * R, Mathf.Cos(a1) * R, -.05f)); v.Add(new(Mathf.Sin(a1) * .62f, Mathf.Cos(a1) * .62f, -.05f));
                        t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
                    }
                }
                var mesh = new Mesh { name = "Dilim" };
                mesh.SetVertices(v);
                mesh.SetTriangles(t, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                Vessel(rotor, "Dilimler", mesh, Finish(Tones[kind], .55f, kind == 5 ? .2f : 0));
            }
            for (int i = 0; i < n; i++)
            {
                float a = (i - .5f) * Slice;
                var line = Block(rotor, Quaternion.Euler(0, 0, -a) * new Vector3(0, (R + .62f) / 2, -.056f), new(.014f, R - .62f, .012f), gold, 0xd2a142);
                line.localRotation = Quaternion.Euler(0, 0, -a);
                Ball(rotor, Quaternion.Euler(0, 0, -a) * new Vector3(0, R - .045f, -.085f), Vector3.one * .042f, 0xf4e2ae);
            }
            Disc(rotor, new(0, 0, .02f), 2 * R + .02f, .10f, 0x14161c).localEulerAngles = new(90, 0, 0);
            var ring = new List<Vector3>();
            for (int i = 0; i < 48; i++) ring.Add(Quaternion.Euler(0, 0, i * 7.5f) * new Vector3(0, .62f, -.06f));
            Put(rotor, "İç halka", Tube(ring, .032f, 8, true), gold);
            Disc(rotor, new(0, 0, -.045f), 1.24f, .03f, 0x0b3a2a).localEulerAngles = new(90, 0, 0);
            var hub = Put(rotor, "Göbek", Turned(new Vector2(0, 260), new Vector2(60, 250), new Vector2(110, 200), new Vector2(130, 120), new Vector2(230, 80), new Vector2(260, 0)), gold, new(0, 0, -.05f));
            hub.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.back);
            for (int i = 0; i < 8; i++) Block(rotor, Quaternion.Euler(0, 0, i * 45) * new Vector3(0, .42f, -.07f), new(.03f, .36f, .02f), gold, 0xd2a142).localRotation = Quaternion.Euler(0, 0, i * 45);
            Weld(rotor, 0);
            // Sayılar tek tuvalde: çark dönerken yeniden çizilmez.
            var face = new MachineScreen(rotor, new(0, 0, -.0605f), Vector3.zero, 2 * R, 1000, 1000, 0);
            face.Root.GetComponentInChildren<Image>().enabled = false;
            for (int i = 0; i < n; i++)
            {
                float a = i * Slice;
                int kind = BigWheel.Wheel[i];
                var at = Quaternion.Euler(0, 0, -a) * new Vector3(0, 418, 0);
                var text = face.Text(face.Root, BigWheel.Pay[kind].ToString(), at.x, at.y, 40, 80, kind == 5 ? 0x241400 : 0xfff2cc);
                text.transform.localRotation = Quaternion.Euler(0, 0, -a);
            }
            // Dil: çivilere takılan ibre.
            flap = Root(g, "Dil", new(0, Axis + R + .20f, -.10f));
            Put(flap, "Uç", Prism(new Vector2[] { new(-.075f, .02f), new(0, -.30f), new(.075f, .02f) }, .03f), Finish(0xd01c28, .7f)).localRotation = Quaternion.LookRotation(Vector3.up, Vector3.back);
            Ball(flap, new(0, .0f, -.02f), Vector3.one * .11f, 0xd2a142).GetComponent<Renderer>().sharedMaterial = gold;
            StreetKit.Blocker(g, new(0, 1.4f, .1f), new(4.3f, 2.8f, 1.1f));
        }

        protected override void Draw()
        {
            Screen.Text(Screen.Root, "HANGİ SAYIDA DURUR?", 0, 172, 26, W, 0xffdf9a);
            for (int i = 0; i < 6; i++)
            {
                int k = i;
                rows[i] = Screen.Button(null, i % 2 == 0 ? -180 : 180, 98 - i / 2 * 104, 340, 94, Tones[i], () => Choose(k), 30, 0xffffff, () => Idle);
                Screen.Text(rows[i].transform, "×" + BigWheel.Pay[i], -90, 0, 46, 150, i == 5 ? 0x241400 : 0xffffff);
                pays[i] = Screen.Text(rows[i].transform, "", 74, 0, 25, 190, i == 5 ? 0x241400 : 0xffe9b8);
            }
            Screen.Text(Screen.Root, "Sayı, bahsinin kaç katını alacağındır.", 0, -176, 20, W, 0x9aa6ba);
        }

        protected override void Display()
        {
            if (Screen == null) return;
            for (int i = 0; i < 6; i++)
            {
                pays[i].text = Num((long)Bet * BigWheel.Pay[i]);
                rows[i].rectTransform.localScale = Vector3.one * (i == Choice ? 1 : .88f);
                var c = Paint(Tones[i], true).GetColor("_BaseColor");
                rows[i].color = i == Choice ? c : new Color(c.r * .45f, c.g * .45f, c.b * .45f, 1);
            }
        }

        protected override IEnumerator Round(int bet)
        {
            int slot = BigWheel.Spin(Luck);
            float end = slot * Slice + ((float)Luck.NextDouble() - .5f) * Slice * .7f, from = turn;
            float way = Mathf.Repeat(end - from, 360) + 360 * 5;
            const float Length = 7.2f;
            bulbs.Pace = .12f;
            int peg = 0;
            for (float t = 0; t < Length; t += Time.deltaTime)
            {
                float u = t / Length, eased = 1 - Mathf.Pow(1 - u, 3.2f);
                Turn(from + way * eased);
                int now = Mathf.FloorToInt((from + way * eased) / Slice + .5f);
                if (now != peg)
                {
                    peg = now;
                    kick = 1;
                    MachineSounds.Play(Sound, MachineSounds.Cue.Click, .2f);
                }
                yield return null;
            }
            Turn(end);
            bulbs.Pace = .55f;
            int kind = BigWheel.Wheel[slot], prize = BigWheel.Prize(Choice, slot, bet);
            Prize(bet, prize, prize > 0 ? $"×{BigWheel.Pay[kind]} geldi: {Interface.Cash(prize)}" : $"×{BigWheel.Pay[kind]} geldi, bu kez olmadı");
        }

        void Update()
        {
            kick = Mathf.MoveTowards(kick, 0, Time.deltaTime * 7);
            if (flap) flap.localRotation = Quaternion.Euler(0, 0, 24 * kick);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (bulbs) bulbs.Pace = .55f;
        }
    }

    // ---------- Mekanik at yarışı ----------

    internal sealed class HorseMachine : BigMachine
    {
        internal static readonly int[] Silks = { 0xd02030, 0x2458c8, 0xe8b820, 0x1f9a58, 0x9a45c4, 0xf07020 };
        const float Top = .86f;
        readonly Transform[] horses = new Transform[6], fore = new Transform[6], hind = new Transform[6];
        readonly float[] ran = new float[6];
        readonly Image[] rows = new Image[6];
        readonly Text[] pays = new Text[6];
        Text title;
        int winner = -1;
        bool racing;

        protected override int Choices => 6;
        protected override int Minutes => 2;
        internal override string Keys => $"[↑] [↓] Atın: {HorseRace.Names[Choice]}     [Boşluk] Yarışı başlat     [←] [→] Bahis     [E] Kalk";
        internal override string Running => "Yarış sürüyor!";

        internal static HorseMachine Build(Transform p, CareerRunner runner, HouseLayout layout, Vector3 at, float yaw)
        {
            var g = Group(p, "At Yarışı", at, yaw);
            var m = g.gameObject.AddComponent<HorseMachine>();
            m.Course();
            for (int i = 0; i < 6; i++)
            {
                var stool = new Vector3(-3.0f + 1.2f * i, 0, -2.75f + .32f * Mathf.Abs(i - 2.5f) * .5f);
                float face = Mathf.Atan2(-stool.x, 2.75f) * Mathf.Rad2Deg * .6f;
                m.Desk(stool, face, 0x1f9a58, .80f);
                var chair = Stool(g, stool, face, 0x7a1a24);
                var eye = stool + new Vector3(0, 1.52f, .1f);
                var target = new Vector3(0, Top - .42f, -.25f);
                if (i == 0) m.Setup(runner, CareerVenue.RiskRich, "At Yarışı", layout, chair, eye, target);
                else m.AddSeat(layout, chair, eye, target);
            }
            m.OpenScreen();
            var moving = new List<Transform>(m.horses) { m.Screen.Root };
            m.Freeze(moving.ToArray());
            for (int i = 0; i < 6; i++) m.Ride(i, 0);
            m.Display();
            m.Near(false);
            return m;
        }

        // Parkur: 0 bitiş çizgisi (oyuncuya yakın uzun kenar), saat yönünde.
        static Vector3 Lane(int lane, float s)
        {
            float a = 1.46f + lane * .092f, b = .66f + lane * .078f, t = Mathf.PI + s * 2 * Mathf.PI;
            return new(a * Mathf.Sin(t), Top + .035f, b * Mathf.Cos(t));
        }

        void Ride(int i, float s)
        {
            ran[i] = s;
            var at = Lane(i, s);
            var ahead = Lane(i, s + .004f) - at;
            float beat = s * 128 + i * 1.7f;
            horses[i].localPosition = at + Vector3.up * (racing ? .012f * Mathf.Abs(Mathf.Sin(beat)) : 0);
            horses[i].localRotation = Quaternion.LookRotation(ahead) * Quaternion.Euler(racing ? 5 * Mathf.Sin(beat * 2) : 0, 0, 0);
            float swing = racing ? 38 * Mathf.Sin(beat * 2) : 4;
            fore[i].localRotation = Quaternion.Euler(-swing, 0, 0);
            hind[i].localRotation = Quaternion.Euler(swing, 0, 0);
        }

        void Course()
        {
            var g = transform;
            Material marble = Finish(0x101216, .9f), gold = Gold;
            List<Vector2> Oval(float a, float b)
            {
                var o = new List<Vector2>();
                for (int i = 0; i < 64; i++) { float t = i * 2 * Mathf.PI / 64; o.Add(new(a * Mathf.Cos(t), b * Mathf.Sin(t))); }
                return o;
            }
            List<Vector3> Loop(float a, float b, float y) => Oval(a, b).ConvertAll(q => new Vector3(q.x, y, q.y));
            Put(g, "Kaide", Prism(Oval(1.75f, .86f), .14f), gold);
            Put(g, "Gövde", Prism(Oval(1.90f, 1.0f), .60f), marble, new(0, .14f, 0));
            Put(g, "Tabla", Prism(Oval(2.12f, 1.22f), .12f), marble, new(0, Top - .12f, 0));
            Put(g, "Pist", Prism(Oval(2.02f, 1.13f), .012f, .5f), Tint(StreetKit.Dirt, 0xe8b48a), new(0, Top, 0));
            Put(g, "Çimen", Prism(Oval(1.38f, .59f), .024f), Finish(0x1c7a3c, .12f), new(0, Top, 0));
            Put(g, "Kenar", Tube(Loop(2.12f, 1.22f, Top - .02f), .035f, 8, true), gold);
            foreach (var (a, b) in new[] { (2.03f, 1.14f), (1.385f, .595f) })
            {
                Put(g, "Korkuluk", Tube(Loop(a, b, Top + .07f), .007f, 6, true), Finish(0xf4f2ea, .5f));
                for (int i = 0; i < 40; i++)
                {
                    float t = i * 2 * Mathf.PI / 40;
                    Disc(g, new(a * Mathf.Cos(t), Top + .038f, b * Mathf.Sin(t)), .009f, .06f, 0xf4f2ea);
                }
            }
            // Bitiş çizgisi: damalı şerit ve altın kemer.
            for (int i = 0; i < 12; i++)
                for (int j = 0; j < 2; j++)
                    Block(g, new(-.03f + j * .03f, Top + .014f, -.60f - (i + .5f) * .0445f), new(.03f, .004f, .0445f), Paint((i + j) % 2 == 0 ? 0xf6f6f2 : 0x101010), 0);
            foreach (float z in new[] { -.585f, -1.15f }) Disc(g, new(0, Top + .19f, z), .022f, .38f, 0xd2a142);
            Block(g, new(0, Top + .40f, -.867f), new(.03f, .09f, .62f), Finish(0x8c1420, .5f), 0x8c1420);
            foreach (float yaw in new[] { 90f, -90f }) StreetKit.Sign(g, "BİTİŞ", new(yaw > 0 ? -.017f : .017f, Top + .40f, -.867f), .065f, new Color(1, .88f, .5f), yaw);
            // Orta çim: altın at heykeli, ağaççıklar, küçük havuz.
            Disc(g, new(0, Top + .06f, 0), .34f, .09f, 0x14161c);
            Disc(g, new(0, Top + .11f, 0), .30f, .02f, 0xd2a142);
            var statue = Horse(g, 0xd2a142, 0xd2a142, true);
            statue.localPosition = new(0, Top + .12f, 0);
            statue.localScale = Vector3.one * 1.9f;
            statue.localEulerAngles = new(-16, 118, 0);
            var r = new System.Random(8);
            for (int i = 0; i < 16; i++)
            {
                float t = i * 2 * Mathf.PI / 16 + .1f, k = .55f + .3f * (float)r.NextDouble(), high = .10f + .06f * (float)r.NextDouble();
                var at = new Vector3(1.28f * k * Mathf.Cos(t), Top + .02f, .52f * k * Mathf.Sin(t));
                if (at.magnitude < .95f && Mathf.Abs(at.x) < .3f) continue;
                Disc(g, at + Vector3.up * .02f, .014f, .05f, 0x5a3a20);
                Ball(g, at + Vector3.up * (.04f + high / 2), new(high * .8f, high, high * .8f), i % 3 == 0 ? 0x2a8a44 : 0x1a6a34);
            }
            for (int i = 0; i < 6; i++)
            {
                horses[i] = Horse(g, new[] { 0x6a3a1c, 0x2a1a12, 0x9a6a3a, 0xd8d2c4, 0x4a2614, 0x7c4a26 }[i], Silks[i], false);
                fore[i] = horses[i].Find("Ön");
                hind[i] = horses[i].Find("Arka");
            }
            StreetKit.Blocker(g, new(0, .6f, 0), new(4.2f, 1.2f, 2.4f));
        }

        // Küçük at ve binicisi: +Z ileri. Boyu yirmi iki santim kadardır.
        static Transform Horse(Transform p, int coat, int silk, bool statue)
        {
            var h = Root(p, "At");
            var hide = Finish(coat, statue ? .62f : .35f, statue ? .35f : 0);
            int Mane = statue ? coat : 0x1c120c;
            var dark = Finish(Mane, .3f);
            Ball(h, new(0, .095f, 0), new(.052f, .060f, .135f), coat).GetComponent<Renderer>().sharedMaterial = hide;
            Ball(h, new(0, .100f, -.045f), new(.056f, .064f, .066f), coat).GetComponent<Renderer>().sharedMaterial = hide;
            var neck = Soft(h, new(0, .132f, .066f), new(.026f, .085f, .036f), .012f, hide, "Boyun");
            neck.localEulerAngles = new(38, 0, 0);
            var head = Soft(h, new(0, .166f, .103f), new(.024f, .028f, .062f), .011f, hide, "Baş");
            head.localEulerAngles = new(28, 0, 0);
            Soft(h, new(0, .148f, .054f), new(.010f, .078f, .018f), .004f, dark, "Yele").localEulerAngles = new(38, 0, 0);
            Soft(h, new(0, .092f, -.088f), new(.014f, .062f, .018f), .006f, dark, "Kuyruk").localEulerAngles = new(-32, 0, 0);
            Transform Legs(string name, float z)
            {
                var l = Root(h, name, new(0, .082f, z));
                foreach (int s in new[] { -1, 1 })
                {
                    Soft(l, new(s * .017f, -.038f, s * .008f), new(.012f, .082f, .014f), .005f, hide, "Bacak");
                    Soft(l, new(s * .017f, -.074f, s * .008f), new(.014f, .014f, .017f), .005f, dark, "Toynak");
                }
                Weld(l, 0);
                return l;
            }
            var a = Legs("Ön", .046f);
            var b = Legs("Arka", -.050f);
            if (!statue)
            {
                var cloth = Finish(silk, .4f);
                Soft(h, new(0, .118f, -.006f), new(.060f, .018f, .052f), .007f, cloth, "Örtü");
                var body = Soft(h, new(0, .158f, .006f), new(.034f, .056f, .028f), .013f, cloth, "Binici");
                body.localEulerAngles = new(34, 0, 0);
                Ball(h, new(0, .196f, .030f), Vector3.one * .029f, silk).GetComponent<Renderer>().sharedMaterial = cloth;
                Ball(h, new(0, .189f, .037f), Vector3.one * .022f, 0xe2b08a);
                foreach (int s in new[] { -1, 1 }) Soft(h, new(s * .028f, .130f, .004f), new(.012f, .046f, .016f), .005f, Finish(0xf2f0e8, .3f), "Bacak");
            }
            Weld(h, 0, a, b);
            return h;
        }

        protected override void Draw()
        {
            title = Screen.Text(Screen.Root, "", 0, 172, 26, W, 0x9df0b8);
            for (int i = 0; i < 6; i++)
            {
                int k = i;
                rows[i] = Screen.Button(null, i % 2 == 0 ? -180 : 180, 98 - i / 2 * 104, 340, 94, 0x14203a, () => Choose(k), 30, 0xffffff, () => Idle);
                Screen.Box(rows[i].transform, -146, 0, 26, 70, Silks[i], 6);
                Screen.Text(rows[i].transform, HorseRace.Names[i], 20, 18, 28, 280, 0xffffff, TextAnchor.MiddleLeft);
                pays[i] = Screen.Text(rows[i].transform, "", 20, -20, 22, 280, 0xffdf9a, TextAnchor.MiddleLeft);
            }
        }

        protected override void Display()
        {
            if (Screen == null) return;
            title.text = winner >= 0 && Idle ? $"KAZANAN: {HorseRace.Names[winner]}" : Idle ? "ATINI SEÇ" : "YARIŞ SÜRÜYOR";
            for (int i = 0; i < 6; i++)
            {
                pays[i].text = $"×{HorseRace.Pay[i] / 10f:0.#}    {Coin((long)Bet * HorseRace.Pay[i] * 10)}";
                Screen.Tint(rows[i], i == Choice ? 0x2a6a48 : 0x14203a);
            }
        }

        protected override IEnumerator Round(int bet)
        {
            winner = -1;
            Changed();
            var order = HorseRace.Run(Luck);
            var time = new float[6];
            var wave = new float[6];
            var phase = new float[6];
            float gap = 0;
            for (int place = 0; place < 6; place++)
            {
                time[order[place]] = 11.2f + gap;
                gap += .16f + .30f * (float)Luck.NextDouble();
            }
            for (int i = 0; i < 6; i++) { wave[i] = .020f + .022f * (float)Luck.NextDouble(); phase[i] = 6.28f * (float)Luck.NextDouble(); }
            MachineSounds.Play(Sound, MachineSounds.Cue.Lever, .5f);
            racing = true;
            float clop = 0, last = 0;
            foreach (float x in time) last = Mathf.Max(last, x);
            for (float t = 0; t < last + .9f; t += Time.deltaTime)
            {
                for (int i = 0; i < 6; i++)
                {
                    float u = t / time[i];
                    // Çıkışta hızlanır; ortada yer değiştirir, sonda kendi süresine oturur.
                    float s = u < 1 ? u - .035f * Mathf.Sin(Mathf.PI * u) * (1 - u) + wave[i] * Mathf.Sin(phase[i] + u * 11) * Mathf.Sin(Mathf.PI * u) * (1 - u * .55f)
                        : 1 + .10f * (1 - Mathf.Exp(-(t - time[i]) * 1.1f / .9f));
                    Ride(i, s);
                }
                if (winner < 0 && t >= time[order[0]])
                {
                    winner = order[0];
                    MachineSounds.Play(Sound, MachineSounds.Cue.Coin, .5f);
                }
                if (t > clop) { clop = t + .13f; MachineSounds.Play(Sound, MachineSounds.Cue.Stop, .10f); }
                yield return null;
            }
            racing = false;
            for (int i = 0; i < 6; i++) Ride(i, ran[i]);
            int prize = HorseRace.Prize(Choice, order, bet * 100);
            PrizeCents(bet, prize, prize > 0 ? $"{HorseRace.Names[winner]} birinci: {Interface.Coins(prize)}" : $"{HorseRace.Names[winner]} birinci geldi");
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            racing = false;
        }
    }

    // ---------- Plinko ----------

    internal sealed class PlinkoMachine : BigMachine
    {
        const float Step = .19f, Row = .168f, First = 3.02f, Bins = Plinko.Pegs + 1;
        Transform ball;
        MachineScreen strip;
        readonly Image[] bins = new Image[13], modes = new Image[3];
        readonly Text[] labels = new Text[13];
        int fell = -1;

        protected override int Choices => 3;
        internal override string Keys => $"[↑] [↓] Cesaret: {new[] { "az", "orta", "çok" }[Choice]}     [Boşluk] Topu bırak     [←] [→] Bahis     [E] Kalk";
        internal override string Running => "Top düşüyor…";

        internal static PlinkoMachine Build(Transform p, CareerRunner runner, HouseLayout layout, Vector3 at, float yaw)
        {
            var g = Group(p, "Plinko", at, yaw);
            var m = g.gameObject.AddComponent<PlinkoMachine>();
            m.Board();
            for (int i = 0; i < 2; i++)
            {
                var stool = new Vector3(-.75f + 1.5f * i, 0, -2.5f);
                m.Desk(stool, 0, 0x27b6e8);
                var chair = Stool(g, stool, 0, 0x1c6b4c);
                var eye = stool + new Vector3(0, 1.50f, .1f);
                var target = new Vector3(stool.x * .2f, 1.62f, 0);
                if (i == 0) m.Setup(runner, CareerVenue.RiskRich, "Plinko", layout, chair, eye, target);
                else m.AddSeat(layout, chair, eye, target);
            }
            m.OpenScreen();
            m.Freeze(m.ball, m.strip.Root, m.Screen.Root);
            m.Display();
            m.Near(false);
            return m;
        }

        static float BinX(int n) => (n - 6) * Step;

        void Board()
        {
            var g = transform;
            Material skin = Finish(0x0d0f14, .9f), gold = Gold, glow = Paint(0x27b6e8, true);
            Soft(g, new(0, .36f, .10f), new(3.0f, .72f, .62f), .04f, skin, "Alt gövde");
            Block(g, new(0, .38f, -.215f), new(2.5f, .44f, .01f), Paint(0x0c3550, true), 0x0c3550);
            StreetKit.Sign(g, "P L İ N K O", new(0, .39f, -.222f), .22f, new Color(.72f, .94f, 1));
            Block(g, new(0, 1.98f, .06f), new(2.72f, 2.62f, .08f), Finish(0x0a2238, .5f), 0x0a2238);
            foreach (int s in new[] { -1, 1 })
            {
                Soft(g, new(s * 1.42f, 1.98f, .0f), new(.14f, 2.80f, .30f), .04f, skin, "Yan");
                Block(g, new(s * 1.342f, 1.98f, -.12f), new(.018f, 2.6f, .02f), glow, 0x27b6e8);
                Block(g, new(s * 1.42f, 1.98f, -.152f), new(.03f, 2.7f, .01f), gold, 0xd2a142);
            }
            Soft(g, new(0, 3.40f, .0f), new(3.0f, .20f, .32f), .05f, skin, "Üst");
            Block(g, new(0, 3.40f, -.162f), new(2.8f, .03f, .01f), gold, 0xd2a142);
            Put(g, "Huni", Turned(new Vector2(130, 90), new Vector2(120, 80), new Vector2(60, 0), new Vector2(52, 0)), gold, new(0, 3.20f, -.06f));
            var chrome = Finish(0xdfe6ea, .92f, .5f);
            for (int row = 0; row < Plinko.Pegs; row++)
                for (int k = -1; k <= row + 1; k++)
                {
                    float x = (k - row / 2f) * Step;
                    if (Mathf.Abs(x) > 1.28f) continue;
                    var peg = Disc(g, new(x, First - row * Row, -.035f), .030f, .11f, 0xdfe6ea);
                    peg.localEulerAngles = new(90, 0, 0);
                    peg.GetComponent<Renderer>().sharedMaterial = chrome;
                }
            for (int i = 0; i <= 13; i++) Soft(g, new((i - 6.5f) * Step, .93f, -.04f), new(.014f, .26f, .12f), .005f, gold, "Göz arası");
            if (Bootstrap.Current.glass) Block(g, new(0, 2.05f, -.115f), new(2.66f, 2.46f, .004f), Bootstrap.Current.glass, 0x2d3440);
            ball = Ball(g, new(0, 3.18f, -.05f), Vector3.one * .092f, 0xffc93a);
            ball.GetComponent<Renderer>().sharedMaterial = Finish(0xffb81e, .95f, .3f);
            ball.gameObject.SetActive(false);
            strip = new MachineScreen(g, new(0, .79f, -.122f), Vector3.zero, 2.47f, 1300, 80, 0x070b14);
            for (int i = 0; i < 13; i++)
            {
                bins[i] = strip.Box(strip.Root, (i - 6) * 100, 0, 94, 72, 0x14203a, 10);
                labels[i] = strip.Text(bins[i].transform, "", 0, 0, 31, 96, 0xffffff);
            }
            StreetKit.Blocker(g, new(0, 1.7f, .08f), new(3.0f, 3.4f, .7f));
        }

        protected override void Draw()
        {
            Screen.Text(Screen.Root, "NE KADAR CESURSUN?", 0, 170, 27, W, 0x9fe6ff);
            string[] lines = { "az kaybeder, az kazanır · en çok ×10", "dengeli · en çok ×33", "ya hep ya hiç · en çok ×170" };
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                modes[i] = Screen.Button(null, 0, 98 - i * 104, 680, 94, 0x14203a, () => Choose(k), 30, 0xffffff, () => Idle);
                Screen.Text(modes[i].transform, Plinko.Names[i], -210, 0, 36, 220, 0xffffff);
                Screen.Text(modes[i].transform, lines[i], 110, 0, 23, 420, 0xbfd6ea);
            }
        }

        protected override void Display()
        {
            if (Screen == null) return;
            for (int i = 0; i < 3; i++) Screen.Tint(modes[i], i == Choice ? new[] { 0x1f8f58, 0xb8801a, 0xb02030 }[i] : 0x14203a);
            for (int i = 0; i < 13; i++)
            {
                int pay = Plinko.PayAt(Choice, i);
                labels[i].text = "×" + (pay / 100f).ToString(pay >= 1000 ? "0" : "0.#", System.Globalization.CultureInfo.GetCultureInfo("tr-TR"));
                float heat = Mathf.Abs(i - 6) / 6f;
                bins[i].color = i == fell ? Color.white : Color.Lerp(new Color(.85f, .62f, .10f), new Color(.80f, .08f, .16f), heat);
                labels[i].color = i == fell ? new Color(.1f, .05f, 0) : Color.white;
            }
        }

        protected override IEnumerator Round(int bet)
        {
            fell = -1;
            Changed();
            var path = Plinko.Drop(Luck);
            ball.gameObject.SetActive(true);
            Vector3 at = new(0, 3.26f, -.05f);
            float x = 0;
            IEnumerator Hop(Vector3 to, float high, float time)
            {
                var from = at;
                for (float t = 0; t < time; t += Time.deltaTime)
                {
                    float u = t / time;
                    ball.localPosition = Vector3.Lerp(from, to, u) + Vector3.up * (high * 4 * u * (1 - u) - (high > 0 ? 0 : .0f));
                    ball.Rotate(0, 0, (from.x - to.x) * 900 * Time.deltaTime, Space.World);
                    yield return null;
                }
                at = ball.localPosition = to;
            }
            yield return Hop(new(0, First + .06f, -.05f), 0, .22f);
            for (int i = 0; i < path.Length; i++)
            {
                MachineSounds.Play(Sound, MachineSounds.Cue.Click, .20f);
                x += path[i] ? Step / 2 : -Step / 2;
                float y = i + 1 < path.Length ? First - (i + 1) * Row + .06f : .93f;
                yield return Hop(new(x, y, -.05f), .055f, i + 1 < path.Length ? .20f : .24f);
            }
            fell = Plinko.Bin(path);
            MachineSounds.Play(Sound, MachineSounds.Cue.Stop, .5f);
            int prize = Plinko.Prize(Choice, fell, bet * 100);
            PrizeCents(bet, prize, $"×{Plinko.PayAt(Choice, fell) / 100f:0.#}: {Interface.Coins(prize)}");
            yield return new WaitForSeconds(.3f);
            ball.gameObject.SetActive(false);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (ball) ball.gameObject.SetActive(false);
        }
    }

    // ---------- Jeton itici ----------

    // Dört yüzlü ada: her yüzde kendi tepsisi ve gidip gelen itici rafı vardır.
    internal sealed class PusherMachine : BigMachine
    {
        const float Tray = .98f, Front = -1.02f, Deep = -.42f, Shelf = .075f;
        readonly Transform[] shelves = new Transform[4], heaps = new Transform[4], sides = new Transform[4];
        readonly TextMesh[] boards = new TextMesh[4];
        readonly List<Transform> loose = new();
        Transform crown;
        Material gold;

        protected override int Choices => 1;
        protected override string Action => "Jeton at";
        internal override string Running => "İtici ilerliyor…";
        protected override float Fov => 60;
        protected override bool Extra(Keyboard keys) => false;

        internal static PusherMachine Build(Transform p, CareerRunner runner, HouseLayout layout, Vector3 at, float yaw)
        {
            var g = Group(p, "Jeton İtici", at, yaw);
            var m = g.gameObject.AddComponent<PusherMachine>();
            m.gold = Finish(0xe0ac3c, .8f, .45f);
            m.Island();
            for (int i = 0; i < 4; i++)
            {
                var turn = Quaternion.Euler(0, i * 90, 0);
                var chair = Stool(g, turn * new Vector3(0, 0, -1.98f), i * 90, 0x1c6b4c);
                Vector3 eye = turn * new Vector3(0, 1.50f, -1.84f), target = turn * new Vector3(0, 1.17f, -.76f);
                if (i == 0) m.Setup(runner, CareerVenue.RiskRich, "Jeton İtici", layout, chair, eye, target);
                else m.AddSeat(layout, chair, eye, target);
            }
            var moving = new List<Transform>(m.shelves);
            moving.AddRange(m.heaps);
            moving.AddRange(m.loose);
            moving.Add(m.crown);
            m.Freeze(moving.ToArray());
            m.Display();
            return m;
        }

        void Island()
        {
            var g = transform;
            Material skin = Finish(0x0d0f14, .9f), felt = Finish(0x0d5a40, .3f), trim = Gold;
            const float A = 1.16f, C = .36f;
            var oct = new List<Vector2> { new(A, -A + C), new(A, A - C), new(A - C, A), new(-A + C, A), new(-A, A - C), new(-A, -A + C), new(-A + C, -A), new(A - C, -A) };
            Put(g, "Kaide", Prism(oct.ConvertAll(q => q * .92f), .10f), trim);
            Put(g, "Alt gövde", Prism(oct, .72f), skin, new(0, .10f, 0));
            Put(g, "Üst gövde", Prism(oct, .10f), skin, new(0, 1.86f, 0));
            Put(g, "Üst tabela", Prism(oct.ConvertAll(q => q * .94f), .34f), Paint(0x0c4a34, true), new(0, 1.96f, 0));
            Put(g, "Üst kenar", Prism(oct.ConvertAll(q => q * .98f), .06f), trim, new(0, 2.30f, 0));
            Put(g, "Orta direk", Prism(oct.ConvertAll(q => q * .33f), 1.1f), Paint(0x0a3a2a, true), new(0, .80f, 0));
            foreach (float a in new[] { 45f, 135f, 225f, 315f })
            {
                var q = Quaternion.Euler(0, a, 0) * new Vector3(0, 0, 1.36f);
                Block(g, new(q.x, 1.34f, q.z), new(.10f, 1.06f, .10f), trim, 0xd2a142).localEulerAngles = new(0, a, 0);
            }
            var r = new System.Random(77);
            for (int s = 0; s < 4; s++)
            {
                var side = sides[s] = Root(g, "Yüz " + s);
                side.localRotation = Quaternion.Euler(0, s * 90, 0);
                Block(side, new(0, Tray - .02f, (Front + Deep) / 2), new(1.40f, .04f, Deep - Front), felt, 0x0d5a40);
                // Ön kenardan jeton teknesine.
                Block(side, new(0, Tray - .01f, Front + .005f), new(1.40f, .02f, .012f), trim, 0xd2a142);
                Soft(side, new(0, .70f, -1.24f), new(.90f, .04f, .20f), .016f, Finish(0xc9ced2, .9f, .5f), "Tekne");
                Soft(side, new(0, .75f, -1.34f), new(.90f, .12f, .025f), .010f, Finish(0xc9ced2, .9f, .5f), "Tekne önü");
                foreach (int e in new[] { -1, 1 })
                {
                    Block(side, new(e * .71f, 1.32f, -.72f), new(.02f, .70f, .58f), Finish(0x7a1626, .6f), 0x7a1626);
                    Block(side, new(e * .735f, 1.36f, -1.165f), new(.05f, 1.0f, .02f), trim, 0xd2a142);
                }
                if (Bootstrap.Current.glass) Block(side, new(0, 1.42f, -1.16f), new(1.44f, .86f, .004f), Bootstrap.Current.glass, 0x2d3440);
                Block(side, new(0, .84f, -1.166f), new(1.52f, .035f, .02f), trim, 0xd2a142);
                StreetKit.Sign(side, "JETON İTİCİ", new(0, 2.14f, -1.098f), .15f, new Color(1, .86f, .42f));
                boards[s] = StreetKit.Sign(side, "", new(0, 1.70f, -.385f), .075f, new Color(1, .93f, .74f));
                Block(side, new(0, 1.70f, -.375f), new(.74f, .22f, .01f), Paint(0x05070c, true), 0x05070c);
                // Arka duvarda altın külçe rafı.
                for (int i = 0; i < 3; i++) Soft(side, new(-.26f + i * .26f, 1.50f, -.40f), new(.15f, .05f, .07f), .012f, gold, "Külçe");

                var shelf = shelves[s] = Root(side, "İtici");
                Soft(shelf, new(0, Tray + Shelf / 2, Deep - .02f), new(1.36f, Shelf, .52f), .008f, Finish(0xb8bec4, .85f, .5f), "Raf");
                Block(shelf, new(0, Tray + Shelf / 2, Deep - .284f), new(1.36f, Shelf * .7f, .006f), Finish(0x9a1424, .6f), 0x9a1424);
                for (int i = 0; i < 30; i++) Coin(shelf, new((float)r.NextDouble() * 1.22f - .61f, Tray + Shelf + .004f + i % 2 * .006f, Deep - .24f + (float)r.NextDouble() * .24f), r);
                Weld(shelf, 0);
                var heap = heaps[s] = Root(side, "Yığın");
                for (int i = 0; i < 150; i++)
                {
                    float z = Mathf.Lerp(Front + .02f, Deep - .24f, Mathf.Pow((float)r.NextDouble(), 1.2f));
                    Coin(heap, new((float)r.NextDouble() * 1.30f - .65f, Tray + .004f + i / 38 * .007f, z), r);
                }
                Soft(heap, new(-.34f, Tray + .05f, -.80f), new(.14f, .045f, .065f), .012f, gold, "Külçe").localEulerAngles = new(4, 24, 3);
                Soft(heap, new(.30f, Tray + .045f, -.88f), new(.14f, .045f, .065f), .012f, gold, "Külçe").localEulerAngles = new(-3, -38, 5);
                Weld(heap, 0);
            }
            crown = Root(g, "Dönen jeton", new(0, 2.86f, 0));
            Put(crown, "Jeton", Turned(new Vector2(0, 45), new Vector2(370, 45), new Vector2(380, 62), new Vector2(430, 62), new Vector2(440, 50), new Vector2(440, -50), new Vector2(430, -62), new Vector2(380, -62), new Vector2(370, -45), new Vector2(0, -45)), gold).localEulerAngles = new(90, 0, 0);
            foreach (float yaw in new[] { 0f, 180f }) StreetKit.Sign(crown, "R", Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, -.052f), .46f, new Color(.45f, .27f, .04f), yaw);
            Disc(g, new(0, 2.38f, 0), .10f, .12f, 0xd2a142);
            for (int i = 0; i < 20; i++)
            {
                var c = Coin(g, default, r);
                c.gameObject.SetActive(false);
                loose.Add(c);
            }
            StreetKit.Blocker(g, new(0, 1.1f, 0), new(2.32f, 2.2f, 2.0f));
            StreetKit.Blocker(g, new(0, 1.1f, 0), new(2.0f, 2.2f, 2.32f));
        }

        Transform Coin(Transform p, Vector3 at, System.Random r)
        {
            var c = Disc(p, at, .072f, .008f, 0xe0ac3c);
            c.GetComponent<Renderer>().sharedMaterial = r.Next(5) == 0 ? Finish(0xcfd4d8, .85f, .45f) : gold;
            c.localEulerAngles = new((float)r.NextDouble() * 7 - 3.5f, 0, (float)r.NextDouble() * 7 - 3.5f);
            return c;
        }

        float Push => .5f - .5f * Mathf.Cos(Time.time * 1.9f);

        void Update()
        {
            if (!crown) return;
            float k = Push;
            for (int s = 0; s < 4; s++)
            {
                shelves[s].localPosition = new(0, 0, -.13f * k);
                heaps[s].localPosition = new(0, 0, -.018f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.6f, 1, k)));
            }
            crown.localRotation = Quaternion.Euler(0, Time.time * 40, 0);
        }

        protected override void Display()
        {
            for (int s = 0; s < 4; s++) if (boards[s]) boards[s].text = Lang.T($"JETON  {Num(Bet)}\nKAZANÇ  {Coin(LastWin)}");
        }

        protected override IEnumerator Round(int bet)
        {
            int falls = CoinPusher.Drop(Luck);
            var side = sides[Chair];
            var coin = loose[0];
            coin.SetParent(side, false);
            coin.gameObject.SetActive(true);
            float x = (float)Luck.NextDouble() - .5f;
            Vector3 from = new(x, 1.78f, Deep - .10f), rest = new(x, Tray + Shelf + .012f, Deep - .16f);
            for (float t = 0; t < .42f; t += Time.deltaTime)
            {
                float u = t / .42f;
                coin.localPosition = Vector3.Lerp(from, rest, u * u);
                coin.localEulerAngles = new(u * 720, 0, 90 * (1 - u));
                yield return null;
            }
            coin.localEulerAngles = Vector3.zero;
            coin.localPosition = rest;
            MachineSounds.Play(Sound, MachineSounds.Cue.Stop, .4f);
            // İtici öne gelene kadar bekle; düşen jetonlar kenardan dökülür.
            for (float t = 0; t < 3 && Push < .93f; t += Time.deltaTime)
            {
                coin.localPosition = rest + new Vector3(0, 0, -.13f * Push);
                yield return null;
            }
            coin.gameObject.SetActive(false);
            if (falls > 0)
            {
                var edge = new Vector3[falls];
                for (int i = 0; i < falls; i++)
                {
                    loose[i].SetParent(side, false);
                    edge[i] = new((float)Luck.NextDouble() * 1.0f - .5f, Tray + .012f, Front + .05f);
                    loose[i].localPosition = edge[i];
                    loose[i].gameObject.SetActive(true);
                }
                int rung = 0;
                for (float t = 0; t < .62f + falls * .06f; t += Time.deltaTime)
                {
                    for (int i = 0; i < falls; i++)
                    {
                        float u = Mathf.Clamp01((t - i * .06f) / .55f);
                        loose[i].localPosition = edge[i] + new Vector3(0, -.24f * u * u - (u > .3f ? .02f : 0), -.20f * u);
                        loose[i].localEulerAngles = new(-260 * u, 0, 30 * u * (i % 2 == 0 ? 1 : -1));
                        if (u >= 1 && i >= rung) { rung = i + 1; MachineSounds.Play(Sound, MachineSounds.Cue.Coin, .16f); }
                    }
                    yield return null;
                }
            }
            Prize(bet, falls * bet, falls > 0 ? $"{falls} jeton düştü: {Interface.Cash(falls * bet)}" : "Kenarda kaldı, düşmedi");
            yield return new WaitForSeconds(.25f);
            foreach (var c in loose) c.gameObject.SetActive(false);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            foreach (var c in loose) if (c) c.gameObject.SetActive(false);
        }
    }

    // ---------- Uçak ----------

    internal sealed class CrashMachine : CasinoMachine
    {
        const int W = 1200, H = 676, Dots = 60;
        static readonly float[] Autos = { 0, 1.5f, 2, 3, 5, 10, 25 };
        readonly RectTransform[] curve = new RectTransform[Dots];
        readonly Text[] chips = new Text[8], guests = new Text[4];
        readonly float[] leaves = new float[4];
        static readonly string[] Names = { "Selin", "Baron", "Mösyö Leon", "Doktor" };
        readonly List<float> history = new();
        Text big, small, betText, autoText, button;
        Image go;
        RawImage plane, burst;
        bool flying, left;
        float factor = 1, taken;
        int auto;

        protected override string Action => "Havalan";
        internal override string Keys => "[Boşluk] Havalan     [↑] [↓] Kendiliğinden in     [←] [→] Bahis     [E] Kalk";
        internal override string Running => left ? $"×{taken:0.00} katında indin" : "[Boşluk] İN!";

        internal static CrashMachine Build(Transform p, CareerRunner runner, HouseLayout layout, Vector3 at, float yaw)
        {
            var g = Group(p, "Uçak", at, yaw);
            var m = g.gameObject.AddComponent<CrashMachine>();
            Material skin = Finish(0x0d0f14, .9f), gold = Gold, neon = Paint(0xff3b4e, true);
            Soft(g, new(0, .14f, .02f), new(4.4f, .28f, .70f), .05f, skin, "Kaide");
            Soft(g, new(0, 1.76f, .02f), new(4.3f, 3.0f, .46f), .06f, skin, "Duvar");
            foreach (int s in new[] { -1, 1 })
            {
                Block(g, new(s * 2.0f, 1.80f, -.214f), new(.03f, 2.32f, .02f), gold, 0xd2a142);
                Block(g, new(0, 1.80f + s * 1.15f, -.214f), new(4.03f, .03f, .02f), gold, 0xd2a142);
                Block(g, new(s * 2.09f, 1.80f, -.208f), new(.025f, 2.6f, .02f), neon, 0xff3b4e);
            }
            // Arkası: aynı tabela, dev uçak resmi.
            Block(g, new(0, 1.80f, .256f), new(3.96f, 2.26f, .01f), Paint(0x0b1c3c, true), 0x0b1c3c);
            var art = Vessel(g, "Resim", ReelMachine.Quad(10), ScreenMachine.GemArt).transform;
            art.localPosition = new(0, 1.98f, .263f);
            art.localEulerAngles = new(0, 180, 0);
            art.localScale = Vector3.one * 1.5f;
            StreetKit.Sign(g, "U Ç A K", new(0, .98f, .264f), .30f, new Color(1, .86f, .46f), 180);
            m.Screen = new MachineScreen(g, new(0, 1.80f, -.217f), Vector3.zero, 3.97f, W, H, 0x081226);
            m.Draw();
            for (int i = 0; i < 4; i++)
            {
                var stool = new Vector3(-1.575f + 1.05f * i, 0, -2.45f);
                float face = -stool.x * 13;
                var chair = Stool(g, stool, face, 0x7a1a24);
                Vector3 eye = stool + new Vector3(0, 1.48f, .1f), target = new(stool.x * .18f, 1.62f, 0);
                if (i == 0) m.Setup(runner, CareerVenue.RiskRich, "Uçak", layout, chair, eye, target);
                else m.AddSeat(layout, chair, eye, target);
            }
            m.Freeze(m.Screen.Root);
            var r = new System.Random(5);
            for (int i = 0; i < 6; i++) m.history.Add(CrashGame.Point(r));
            m.Display();
            m.Frame(0);
            StreetKit.Blocker(g, new(0, 1.6f, .02f), new(4.4f, 3.2f, .70f));
            return m;
        }

        void Draw()
        {
            var s = Screen;
            for (int i = 0; i < 6; i++) s.Box(s.Root, 130, -150 + i * 78, 880, 2, 0x1d3158);
            for (int i = 0; i < 7; i++) s.Box(s.Root, -310 + i * 146, 40, 2, 390, 0x16284a);
            for (int i = 0; i < Dots; i++)
            {
                curve[i] = s.Box(s.Root, 0, 0, 20, 9, 0xff4a5c).rectTransform;
                curve[i].pivot = new Vector2(0, .5f);
            }
            burst = s.Gem(s.Root, 14, 0, 0, 260);
            plane = s.Gem(s.Root, 10, 0, 0, 132);
            big = s.Text(s.Root, "", -60, 168, 112, 480, 0xffffff);
            small = s.Text(s.Root, "", -60, 84, 31, 480, 0xffdf9a);
            // Önceki uçuşlar.
            s.Box(s.Root, 130, 296, 900, 58, 0x0c1a36, 10);
            for (int i = 0; i < 8; i++) chips[i] = s.Text(s.Root, "", -266 + i * 112, 296, 27, 108, 0xffffff);
            // Diğer yolcular.
            s.Box(s.Root, -458, 60, 262, 528, 0x0c1a36, 12);
            s.Text(s.Root, "YOLCULAR", -458, 292, 24, 240, 0x8fb2e8);
            for (int i = 0; i < 4; i++) guests[i] = s.Text(s.Root, "", -458, 236 - i * 66, 24, 244, 0xdce6f6);
            s.Box(s.Root, 0, -272, W, 132, 0x0a1430);
            s.Text(s.Root, "BAHİS", -420, -228, 20, 200, 0x8fb2e8);
            betText = s.Text(s.Root, "", -420, -276, 38, 220, 0xffffff);
            s.Button("‹", -545, -278, 66, 78, 0x24386a, () => Step(-1), 46, 0xffffff, () => Idle);
            s.Button("›", -295, -278, 66, 78, 0x24386a, () => Step(1), 46, 0xffffff, () => Idle);
            s.Text(s.Root, "KENDİLİĞİNDEN İN", -30, -228, 20, 280, 0x8fb2e8);
            autoText = s.Text(s.Root, "", -30, -276, 34, 220, 0xffffff);
            s.Button("‹", -165, -278, 66, 78, 0x24386a, () => Auto(-1), 46, 0xffffff, () => Idle);
            s.Button("›", 105, -278, 66, 78, 0x24386a, () => Auto(1), 46, 0xffffff, () => Idle);
            go = s.Button(null, 385, -270, 380, 104, 0x1f9a58, Go, 40);
            button = s.Text(go.transform, "", 0, 0, 42, 370, 0xffffff);
        }

        void Go()
        {
            if (Idle) TryPlay();
            else Leave();
        }

        void Auto(int step)
        {
            auto = Mathf.Clamp(auto + step, 0, Autos.Length - 1);
            MachineSounds.Play(Sound, MachineSounds.Cue.Click);
            Changed();
        }

        protected override bool Extra(Keyboard keys)
        {
            int step = keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame ? 1 : keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame ? -1 : 0;
            if (step == 0) return false;
            Auto(step);
            return true;
        }

        protected override void During(Keyboard keys, bool click)
        {
            base.During(keys, click);
            if (keys.spaceKey.wasPressedThisFrame) Leave();
        }

        internal void Leave() { if (flying && !left) { left = true; taken = factor; } }

        protected override void Display()
        {
            betText.text = Num(Bet);
            autoText.text = auto == 0 ? "kapalı" : $"×{Autos[auto]:0.#}";
            for (int i = 0; i < 8; i++)
            {
                int k = history.Count - 1 - i;
                chips[i].text = k < 0 ? "" : $"×{history[k]:0.00}";
                if (k >= 0) chips[i].color = history[k] >= 10 ? new Color(1, .82f, .3f) : history[k] >= 2 ? new Color(.5f, .92f, .62f) : new Color(.95f, .48f, .48f);
            }
            button.text = Idle ? "HAVALAN" : left ? "İNDİN" : "İN!";
            Screen.Tint(go, Idle ? 0x1f9a58 : left ? 0x3a4660 : 0xd02a3a);
        }

        // Eğrinin ve uçağın o andaki hâli: eksenler uçuş uzadıkça küçülür.
        void Frame(float t)
        {
            float span = Mathf.Max(7, t * 1.12f), high = Mathf.Max(1.2f, (Mathf.Exp(t * .11f) - 1) * 1.25f);
            Vector2 At(float s) => new(-300 + 830 * s / span, -146 + 370 * (Mathf.Exp(s * .11f) - 1) / high);
            for (int i = 0; i < Dots; i++)
            {
                Vector2 a = At(t * i / Dots), b = At(t * (i + 1) / Dots), d = b - a;
                curve[i].anchoredPosition = a;
                curve[i].sizeDelta = new Vector2(d.magnitude + 3, 9);
                curve[i].localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            }
            Vector2 tip = At(t), slope = At(t + .05f) - tip;
            plane.rectTransform.anchoredPosition = tip + new Vector2(18, 16 + (flying ? 5 * Mathf.Sin(Time.time * 5) : 0));
            plane.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Clamp(Mathf.Atan2(slope.y, slope.x) * Mathf.Rad2Deg - 14, -14, 40));
            burst.rectTransform.anchoredPosition = tip;
            for (int i = 0; i < 4; i++)
            {
                bool out_ = leaves[i] > 0 && factor >= leaves[i];
                guests[i].text = $"{Names[i]}\n" + (leaves[i] == 0 ? "bekliyor" : out_ ? $"×{leaves[i]:0.00} indi" : flying ? "uçuyor" : "düştü");
                guests[i].color = out_ ? new Color(.5f, .92f, .62f) : !flying && leaves[i] > 0 ? new Color(.95f, .5f, .5f) : new Color(.86f, .9f, .97f);
            }
        }

        protected override IEnumerator Round(int bet) => Fly(bet);

        IEnumerator Fly(int bet)
        {
            string Worth(float at) => Coin((long)System.Math.Round(at * 100) * bet);
            float point = CrashGame.Point(Luck);
            for (int i = 0; i < 4; i++) leaves[i] = Mathf.Round((1.1f + Mathf.Pow((float)Luck.NextDouble(), 3) * 7) * 100) / 100;
            left = false;
            flying = true;
            Changed(); // tuş satırı bir önceki inişi göstermesin
            burst.enabled = false;
            plane.enabled = true;
            factor = 1;
            bool paid = false;
            float after = 0;
            MachineSounds.Play(Sound, MachineSounds.Cue.Lever, .5f);
            Display();
            float t = 0;
            for (; ; t += Time.deltaTime)
            {
                float now = CrashGame.At(t);
                if (bet > 0 && !left && auto > 0 && now >= Autos[auto] && Autos[auto] <= point) { left = true; taken = Autos[auto]; }
                if (left && !paid)
                {
                    paid = true;
                    int prize = CrashGame.Prize(taken, point, bet * 100);
                    PrizeCents(bet, prize, $"×{taken:0.00} katında indin: {Interface.Coins(prize)}");
                }
                if (now >= point) { factor = point; break; }
                factor = now;
                if (paid && (after += Time.deltaTime) > 3.5f) break; // inen, uçağın sonunu uzun uzun beklemez
                big.text = $"×{factor:0.00}";
                small.text = bet == 0 ? "" : left ? $"İndin: {Worth(taken)}" : $"Şimdi insen {Worth(factor)}";
                Frame(t);
                yield return null;
            }
            flying = false;
            bool fell = factor >= point;
            if (fell)
            {
                burst.enabled = true;
                plane.enabled = false;
                MachineSounds.Play(Sound, MachineSounds.Cue.Stop, .7f);
            }
            history.Add(point);
            if (history.Count > 8) history.RemoveAt(0);
            big.text = $"×{point:0.00}";
            small.text = fell ? "UÇAK DÜŞTÜ" : "Uçak yoluna devam etti";
            Frame(t);
            if (!paid && bet > 0) Prize(bet, 0, $"Uçak ×{point:0.00} katında düştü");
            Display();
            yield return new WaitForSeconds(bet > 0 ? .6f : 2.5f);
        }

        internal override float Sight => 24;
        bool showing;
        internal override void Demo() { if (Idle && !Occupied && !showing && isActiveAndEnabled) StartCoroutine(Show()); }
        IEnumerator Show()
        {
            showing = true;
            yield return Fly(0);
            showing = false;
        }

        protected override void Seated()
        {
            // Konukların uçuşu yarıda kesilir, sıra oyuncunundur.
            StopAllCoroutines();
            showing = flying = false;
            burst.enabled = false;
            plane.enabled = true;
            factor = 1;
            for (int i = 0; i < 4; i++) leaves[i] = 0;
            big.text = "×1,00";
            small.text = "Uçak düşmeden in";
            Frame(0);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            showing = flying = false;
        }
    }
}
