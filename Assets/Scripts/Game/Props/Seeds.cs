using System.Collections.Generic;
using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    // Yan sehpadaki porselen çekirdek kâsesi: E ile avuçla, B ile çıtlat (çıt sesi + minik kabuk parçacıkları).
    internal sealed class Seeds
    {
        public static readonly Vector3 Rest = new(-.615f, .790f, -1.785f);
        public static readonly Bounds Target = new(Rest + Vector3.up * .025f, new(.14f, .08f, .14f));

        public readonly Transform Bowl;
        public readonly Transform HandCluster;
        readonly AudioSource sfx;
        readonly Transform root;
        readonly List<Shell> shells = new();
        static AudioClip crackClip;
        float nextCrack;

        sealed class Shell
        {
            public Transform T;
            public Vector3 Vel;
            public float Life;
        }

        public Seeds(Transform seat)
        {
            root = seat;
            Bowl = Root(seat, "CekirdekKasesi", Rest);
            // Küçük krem porselen kâse + koyu kenar çizgisi
            Disc(Bowl, new(0, .008f, 0), .092f, .016f, 0xddd3c2);
            Disc(Bowl, new(0, .025f, 0), .118f, .026f, 0xeae2d2);
            Disc(Bowl, new(0, .037f, 0), .120f, .005f, 0x2b5f66);
            Disc(Bowl, new(0, .032f, 0), .104f, .008f, 0x252424);

            // Kâse içindeki çekirdek taneleri
            var rng = new System.Random(107);
            for (int i = 0; i < 16; i++)
            {
                float a = (float)(rng.NextDouble() * Mathf.PI * 2f);
                float r = (float)(rng.NextDouble() * .038f);
                var p = new Vector3(Mathf.Cos(a) * r, .037f + (float)rng.NextDouble() * .005f, Mathf.Sin(a) * r);
                var seed = Ball(Bowl, p, new(.009f, .005f, .016f), i % 3 == 0 ? 0x4b4a4a : 0x1e1e20);
                seed.localRotation = Quaternion.Euler((float)(rng.NextDouble() * 35f - 17f), (float)(rng.NextDouble() * 360f), 0);
            }

            // Elde tutulan küçük çekirdek avucu (yalnızca held iken görünür)
            HandCluster = Root(seat, "AvucCekirdek", Rest);
            for (int i = 0; i < 6; i++)
            {
                var p = new Vector3((i % 3 - 1) * .009f, .004f * (i / 3), (i / 3 - .5f) * .011f);
                var s = Ball(HandCluster, p, new(.008f, .0045f, .014f), i % 2 == 0 ? 0x232325 : 0x555454);
                s.localRotation = Quaternion.Euler(12f * i, 45f * i, 0);
            }
            HandCluster.gameObject.SetActive(false);

            sfx = Bowl.gameObject.AddComponent<AudioSource>();
            sfx.spatialBlend = 1f;
            sfx.minDistance = .5f;
            sfx.maxDistance = 4.5f;
            if (!crackClip) crackClip = MakeCrackClip();
        }

        static AudioClip MakeCrackClip()
        {
            const int n = 4410; // ~0.10 sn kısa kuru "çıt" sesi
            float[] s = new float[n];
            var r = new System.Random(77);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / 44100f;
                float w = (float)(r.NextDouble() * 2 - 1);
                lp += (w - lp) * .55f;
                float hp = w - lp;
                float env1 = Mathf.Exp(-140f * t);
                float t2 = t - .022f;
                float env2 = t2 > 0 ? Mathf.Exp(-170f * t2) * .65f : 0f;
                float snap = Mathf.Sin(2f * Mathf.PI * 2950f * t) * env1 * .25f;
                s[i] = Mathf.Clamp((hp * (env1 + env2) * .72f + snap) * .85f, -.95f, .95f);
            }
            var c = AudioClip.Create("CekirdekCit", n, 1, 44100, false);
            c.SetData(s, 0);
            return c;
        }

        public void Tick(bool held, bool cracking, Vector3 mouthWorld)
        {
            HandCluster.gameObject.SetActive(held);
            if (held && cracking && Time.time >= nextCrack)
            {
                nextCrack = Time.time + Random.Range(.26f, .44f);
                sfx.transform.position = mouthWorld;
                sfx.pitch = Random.Range(.88f, 1.18f);
                sfx.PlayOneShot(crackClip, .62f);
                SpawnShell(mouthWorld);
            }

            float dt = Time.deltaTime;
            for (int i = shells.Count - 1; i >= 0; i--)
            {
                var sh = shells[i];
                sh.Life -= dt;
                if (sh.Life <= 0f || !sh.T)
                {
                    if (sh.T) Object.Destroy(sh.T.gameObject);
                    shells.RemoveAt(i);
                    continue;
                }
                sh.Vel.y -= 3.8f * dt;
                sh.T.position += sh.Vel * dt;
                sh.T.Rotate(240f * dt, 180f * dt, 90f * dt);
            }
        }

        void SpawnShell(Vector3 mouthWorld)
        {
            if (shells.Count > 12 || !root) return;
            var obj = Ball(root, root.InverseTransformPoint(mouthWorld), new(.005f, .003f, .009f), 0x3a3939);
            var forward = root.forward;
            var vel = forward * Random.Range(.18f, .36f) + root.right * Random.Range(-.14f, .14f) + Vector3.up * Random.Range(.06f, .18f);
            shells.Add(new Shell { T = obj, Vel = vel, Life = .75f });
        }
    }
}
