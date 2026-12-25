using System;
using System.Collections.Generic;
using UnityEngine;
using Okey.Core;
using Okey.Core.Party;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Eğlence masalarının ortak parçaları: baskılı yüzler, kısa hareketler ve kıvılcımlar.
    internal sealed partial class ParlorTable
    {
        // Koltuk renkleri: tombala kartının çerçevesi, Kızma Birader'in piyonları.
        static readonly int[] SeatPaint = { 0xc62b2b, 0x1f5fae, 0x2b8a45, 0xe0a417, 0x7a4a93, 0x2d8a8a };

        internal static int SeatColor(int seat) => SeatPaint[seat % SeatPaint.Length];

        static readonly Dictionary<string, Material> sheets = new();
        static readonly Dictionary<int, Material> glossy = new();

        /// <summary>Resources/Masa altındaki baskılı yüzün malzemesi (Tools/Masa/dokular.py).</summary>
        static Material Sheet(string name)
        {
            if (sheets.TryGetValue(name, out var m) && m) return m;
            m = Print("Masa " + name);
            var t = Resources.Load<Texture2D>("Masa/" + name);
            if (t) { t.anisoLevel = 8; m.SetTexture("_BaseMap", t); }
            m.SetColor("_BaseColor", Color.white);
            return sheets[name] = m;
        }

        /// <summary>Cilalı boya: piyon, halka ve çiviler.</summary>
        static Material Gloss(int rgb, float smooth = .66f)
        {
            if (glossy.TryGetValue(rgb, out var m) && m) return m;
            m = new Material(Paint(rgb)) { name = "Cila" };
            m.SetFloat("_Smoothness", smooth);
            return glossy[rgb] = m;
        }

        static Transform Quad(Transform parent, Vector3 at, Vector2 size, Material m)
        {
            var q = Part(parent, PrimitiveType.Quad, at, new(size.x, size.y, 1), 0);
            q.localRotation = Quaternion.Euler(90, 0, 0);
            q.GetComponent<Renderer>().sharedMaterial = m;
            return q;
        }

        // ---------- Kısa hareketler ----------

        sealed class Tween { public Transform on; public float delay, time, t; public Action<float> step; public Action end; }
        readonly List<Tween> tweens = new();

        /// <summary>on yok olursa hareket de durur; step 0-1 arası ilerlemeyi alır.</summary>
        void Run(Transform on, float delay, float time, Action<float> step, Action end = null) =>
            tweens.Add(new Tween { on = on, delay = delay, time = Mathf.Max(.01f, time), step = step, end = end });

        void Stop(Transform on) => tweens.RemoveAll(w => w.on == on);

        void TickTweens(float dt)
        {
            for (int i = 0; i < tweens.Count; i++)
            {
                var w = tweens[i];
                if (!w.on) { tweens.RemoveAt(i--); continue; }
                if (w.delay > 0) { w.delay -= dt; if (w.delay > 0) continue; }
                w.t = Mathf.Min(1, w.t + dt / w.time);
                w.step?.Invoke(w.t);
                if (w.t < 1) continue;
                tweens.Remove(w);
                i--;
                w.end?.Invoke();
            }
        }

        void Hop(Transform on, Vector3 to, float lift, float time, float delay = 0, Action end = null)
        {
            var from = Vector3.zero;
            bool first = true;
            Run(on, delay, time, t =>
            {
                if (first) { from = on.localPosition; first = false; }
                float u = Mathf.SmoothStep(0, 1, t);
                on.localPosition = Vector3.Lerp(from, to, u) + Vector3.up * (lift * 4 * u * (1 - u));
            }, end);
        }

        /// <summary>Bir noktadan saçılan küçük parçalar: kıvılcım, su damlası, duman.</summary>
        void Burst(Transform parent, Vector3 at, int color, int count, float speed, float size, float life, float gravity, bool glow, float up = 1)
        {
            for (int i = 0; i < count; i++)
            {
                var b = Ball(parent, at, Vector3.one * size, color, glow);
                b.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                float a = UnityEngine.Random.value * Mathf.PI * 2, own = UnityEngine.Random.Range(.6f, 1.25f);
                var v = new Vector3(Mathf.Cos(a) * .55f, up * UnityEngine.Random.Range(.7f, 1.3f), Mathf.Sin(a) * .55f) * speed * own;
                float s = size * UnityEngine.Random.Range(.6f, 1.3f);
                Run(b, 0, life * own, t =>
                {
                    float sec = t * life * own;
                    b.localPosition = at + v * sec + Vector3.down * (.5f * gravity * sec * sec);
                    b.localScale = Vector3.one * (s * (1 - t * t));
                }, () => UnityEngine.Object.Destroy(b.gameObject));
            }
        }

        void Knock(float volume, float pitch) { if (wood != null && wood.Length > 0) Play(wood[UnityEngine.Random.Range(0, wood.Length)], volume, pitch * UnityEngine.Random.Range(.95f, 1.05f)); }
        void Pat(float volume, float pitch) { if (cloth != null && cloth.Length > 0) Play(cloth[UnityEngine.Random.Range(0, cloth.Length)], volume, pitch * UnityEngine.Random.Range(.95f, 1.05f)); }

        // Tools/Masa/sesler.py ile üretilen sesler (Resources/Sounds/Parti).
        static readonly Dictionary<string, AudioClip> partyClips = new();
        void Sound(string name, float volume, float pitch = 1)
        {
            if (!partyClips.TryGetValue(name, out var c) || !c) partyClips[name] = c = Resources.Load<AudioClip>("Sounds/Parti/" + name);
            if (c) Play(c, volume, pitch * UnityEngine.Random.Range(.96f, 1.04f));
        }

        // ---------- Oyuna göre dağıtım ----------

        void BuildParty()
        {
            LoadKnocks();
            centerText.text = "";
            switch (game)
            {
                case RoomRules.Tombala: BuildTombala(); break;
                case RoomRules.KizmaBirader: BuildKizma(); break;
                case RoomRules.AmiralBatti: BuildSea(); break;
                case RoomRules.BilekGuresi: BuildArms(); break;
            }
        }

        void RefreshParty(Snapshot v)
        {
            switch (game)
            {
                case RoomRules.Tombala: RefreshTombala(); break;
                case RoomRules.KizmaBirader: RefreshKizma(); break;
                case RoomRules.Blof: RefreshBlof(); break;
                case RoomRules.AmiralBatti: RefreshSea(); break;
                case RoomRules.BilekGuresi: RefreshArms(); break;
            }
        }

        void TickParty(float dt)
        {
            TickTweens(dt);
            switch (game)
            {
                case RoomRules.KizmaBirader: TickDiceFlight(dt); TickKizma(); break;
                case RoomRules.Blof: TickBlof(); break;
                case RoomRules.AmiralBatti: TickSea(); break;
                case RoomRules.BilekGuresi: TickArms(dt); break;
            }
        }

        void CueParty(int seat, int code, string message)
        {
            if (!RoomRules.IsPartyGame(game) || code <= ParlorHost.PartyCueBase) return;
            var kind = (PartyEventKind)(code - ParlorHost.PartyCueBase - 1);
            int.TryParse((message ?? "").Split('|')[0], out int value);
            switch (kind)
            {
                case PartyEventKind.Marked: if (seat != me) Knock(.22f, 1.5f); break;
                case PartyEventKind.FirstRow: case PartyEventKind.SecondRow: case PartyEventKind.Tombala: RowWon(seat, kind == PartyEventKind.Tombala); break;
                case PartyEventKind.Laid: Play(CardTable.SweepClip, .45f, 1.15f); break;
                case PartyEventKind.Called: Knock(1f, .7f); break;
                case PartyEventKind.Caught: case PartyEventKind.Honest: Play(CardTable.SweepClip, .75f, .85f); break;
                case PartyEventKind.Pushed: ArmPushed(seat, value == 2); Sound("itis", value == 2 ? .75f : .45f, value == 2 ? 1.12f : .95f); break;
                case PartyEventKind.Slipped: Pat(.28f, .7f); break;
                case PartyEventKind.RoundWon: Sound("bilek", 1f); break;
            }
        }
    }
}
