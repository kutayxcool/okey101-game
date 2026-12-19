using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // 33-bead Turkish amber tespih resting on the side table; swings and clicks in the left hand.
    internal sealed class Rosary
    {
        public static readonly Vector3 Rest = new(-.785f, .793f, -1.805f);
        public static readonly Bounds Target = new(Rest + Vector3.up * .018f, new(.135f, .075f, .135f));

        public readonly Transform Body;
        readonly Transform chain;
        readonly Transform[] beads = new Transform[20];
        readonly Transform tassel;
        readonly AudioSource sfx;
        static AudioClip clackClip;

        float phase, swayAngle, swayVel, nextClick;
        Vector3 lastWorldPos;

        public Rosary(Transform seat)
        {
            Body = Root(seat, "Tespih", Rest);
            chain = Root(Body, "TespihZincir");
            const int count = 20;
            for (int i = 0; i < count; i++)
            {
                bool imame = i == 0;
                int col = imame ? 0x6e280d : (i % 7 == 0 ? 0x9c3d12 : 0xd9731e);
                var sz = imame ? new Vector3(.014f, .028f, .014f) : Vector3.one * .0145f;
                beads[i] = Ball(chain, Vector3.zero, sz, col);
            }
            tassel = Root(chain, "Püskül");
            Disc(tassel, new(0, -.022f, 0), .009f, .034f, 0xd4a44a);
            Disc(tassel, new(0, -.044f, 0), .015f, .022f, 0x8a2412);

            sfx = Body.gameObject.AddComponent<AudioSource>();
            sfx.spatialBlend = 1f;
            sfx.minDistance = .5f;
            sfx.maxDistance = 4.5f;
            if (!clackClip) clackClip = MakeClackClip();

            LayoutLoop(0f, false);
            lastWorldPos = Body.position;
        }

        static AudioClip MakeClackClip()
        {
            float[] s = new float[2600];
            var r = new System.Random(33);
            Ambience.StampTileHit(s, 0, 1.48f, .62f, false, r);
            Ambience.StampTileHit(s, 820, 1.62f, .44f, false, r);
            var clip = AudioClip.Create("TespihTıkırtı", s.Length, 1, 44100, false);
            clip.SetData(s, 0);
            return clip;
        }

        // Karakterim tesbih çeşidi: imame, ara boncuk ve dizi rengi.
        public void SetColors(int variant)
        {
            var c = Cosmetics.RosaryColors[Mathf.Clamp(variant, 0, Cosmetics.RosaryColors.Length - 1)];
            for (int i = 0; i < beads.Length; i++)
                if (beads[i]) beads[i].GetComponent<Renderer>().sharedMaterial = Paint(i == 0 ? c[0] : i % 7 == 0 ? c[1] : c[2]);
        }

        void LayoutLoop(float offset, bool hanging)
        {
            int n = beads.Length;
            // Discrete bead-by-bead snapping step so you visibly see each bead click over the top!
            float whole = Mathf.Floor(offset);
            float frac = offset - whole;
            float snapped = whole + Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((frac - .35f) / .45f));
            for (int i = 0; i < n; i++)
            {
                float u = (i + snapped) / n;
                float ang = u * Mathf.PI * 2f;
                if (hanging)
                {
                    // Prominent teardrop draped cleanly in front/side of the turned fingers.
                    float x = Mathf.Sin(ang) * .034f;
                    float y = -.064f + Mathf.Cos(ang) * .068f;
                    float z = Mathf.Sin(ang) * .014f;
                    beads[i].localPosition = new Vector3(x, y, z);
                }
                else
                {
                    // Coiled flat neatly on the wooden side table.
                    float r = .038f + .004f * Mathf.Sin(ang * 3f);
                    beads[i].localPosition = new Vector3(Mathf.Cos(ang) * r, .007f, Mathf.Sin(ang) * r);
                }
            }
            tassel.localPosition = hanging
                ? new Vector3(0, -.136f, 0)
                : new Vector3(.048f, .007f, .014f);
            tassel.localRotation = hanging ? Quaternion.identity : Quaternion.Euler(90, 0, -65);
        }

        public void Tick(bool held, bool pulling)
        {
            float dt = Time.deltaTime;
            if (!held)
            {
                swayAngle = Mathf.Lerp(swayAngle, 0f, 1f - Mathf.Exp(-10f * dt));
                swayVel = 0f;
                chain.localRotation = Quaternion.identity;
                LayoutLoop(0f, false);
                lastWorldPos = Body.position;
                return;
            }

            // Pendulum sway driven by hand movement + pulling rhythm.
            Vector3 vel = dt > 1e-4f ? (Body.position - lastWorldPos) / dt : Vector3.zero;
            lastWorldPos = Body.position;
            float drive = Mathf.Clamp(vel.x + vel.z, -2f, 2f) * 28f + (pulling ? Mathf.Sin(Time.time * 11f) * 34f : Mathf.Sin(Time.time * 2.6f) * 7f);
            float accel = -32f * swayAngle - 4.5f * swayVel + drive;
            swayVel += accel * dt;
            swayAngle = Mathf.Clamp(swayAngle + swayVel * dt, -38f, 38f);
            chain.localRotation = Quaternion.Euler(swayAngle * .35f, 0, swayAngle);

            if (pulling)
            {
                float prevStep = Mathf.Floor(phase);
                phase = (phase + dt * 3.4f) % beads.Length;
                if (Mathf.Floor(phase) != prevStep && Time.time >= nextClick)
                {
                    nextClick = Time.time + .18f;
                    sfx.pitch = Random.Range(.90f, 1.14f);
                    sfx.PlayOneShot(clackClip, .75f);
                }
            }
            LayoutLoop(phase, true);
        }
    }
}
