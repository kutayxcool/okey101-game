using UnityEngine;

namespace Okey.Game
{
    // Yan masalarda oturan NPC: ara ara masaya taş atar, ıstakasını düzeltir, masadakilere ve etrafa bakar.
    // Koordinatlar seat yerelindedir; masa ortası seat'in önünde (0, 0, -(HipDepth - sandalye uzaklığı)) civarıdır.
    internal sealed class NpcPlayer : MonoBehaviour
    {
        SeatedFigure figure;
        System.Random rng;
        System.Random soundRng;
        AudioSource hits;
        static readonly AudioClip[] TileSounds = new AudioClip[3];
        Vector2 look, lookTarget;
        Vector3 right, rightTarget, left, leftTarget, lean;
        float nextLook, nextMove, moveUntil, tableZ;
        static readonly Vector3 RightRest = new(.39f, .84f, -1.36f), LeftRest = new(-.39f, .84f, -1.36f);

        public void Init(SeatedFigure seated, int seed, float edgeToChair)
        {
            figure = seated;
            rng = new System.Random(seed * 7919 + 17);
            tableZ = -SeatedFigure.HipDepth + edgeToChair + .82f; // masanın ortası
            right = rightTarget = RightRest;
            left = leftTarget = LeftRest;
            look = lookTarget = new Vector2(0, -24);
            nextLook = Time.time + R(.5f, 3f);
            nextMove = Time.time + R(1f, 6f);
            soundRng = new System.Random(seed + 419);
            if (!hits) hits = gameObject.AddComponent<AudioSource>();
            hits.playOnAwake = false;
            hits.spatialBlend = 1f;
            hits.minDistance = .6f;
            hits.maxDistance = 8f;
            hits.rolloffMode = AudioRolloffMode.Logarithmic;
            hits.volume = .5f;

            // Koltuk → taraf → masa. Her masada tek sohbet kaynağı.
            var table = transform.parent?.parent;
            if (table && !table.GetComponentInChildren<NpcChatter>(true))
            {
                var center = new GameObject("Sohbet");
                center.transform.SetParent(table, false);
                center.transform.localPosition = Vector3.up * 1.3f;
                center.AddComponent<NpcChatter>().Init(seed);
            }
        }

        void Hit()
        {
            if (!hits) return;
            var s = Bootstrap.Current?.settings;
            if (s != null && !s.randomAmbientSfx) return;
            hits.volume = .5f * (s != null ? Mathf.Clamp01(s.sfxVolume) : 1f);
            var clip = SoundBank.Pick("Sounds/Tiles", "tas_");
            if (!clip)
            {
                int i = soundRng.Next(TileSounds.Length);
                if (!TileSounds[i])
                    TileSounds[i] = Ambience.MakeTileClip($"Yan taş {i}", felt: false, doubleBounce: true, seed: 731 + i);
                clip = TileSounds[i];
            }
            hits.pitch = .92f + .16f * (float)soundRng.NextDouble();
            hits.PlayOneShot(clip);
        }

        void OnDisable() => CancelInvoke(nameof(Hit));

        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        void Update()
        {
            if (figure == null) return;
            float now = Time.time;
            if (now >= nextLook)
            {
                // Çoğunlukla masaya, bazen yandakilere ya da salona bakar.
                double roll = rng.NextDouble();
                lookTarget = roll < .55 ? new Vector2(R(-14, 14), R(-34, -22)) :
                    roll < .85 ? new Vector2(R(-55, 55), R(-16, -4)) : new Vector2(R(-70, 70), R(-2, 8));
                nextLook = now + R(1.2f, 4.5f);
            }
            if (now >= nextMove)
            {
                double roll = rng.NextDouble();
                if (roll < .55)
                {
                    // Ortaya taş at.
                    Invoke(nameof(Hit), .45f);
                    if (soundRng.Next(4) == 0) Invoke(nameof(Hit), .57f);
                    rightTarget = new Vector3(R(-.18f, .22f), .82f, tableZ - R(.08f, .22f));
                    lean = rightTarget;
                    lookTarget = new Vector2(R(-8, 8), -36);
                }
                else if (roll < .8)
                {
                    // Istakadaki taşları düzelt (iki el).
                    rightTarget = new Vector3(R(.05f, .25f), .88f, -1.27f);
                    leftTarget = new Vector3(R(-.25f, -.05f), .88f, -1.27f);
                    lean = default;
                    lookTarget = new Vector2(0, -42);
                }
                else
                {
                    // Elini çenesine/dizine koyup bekle.
                    leftTarget = new Vector3(-.12f, 1.12f, -1.55f);
                    lean = default;
                }
                moveUntil = now + R(.8f, 1.6f);
                nextMove = now + R(3.5f, 9f);
            }
            if (now >= moveUntil)
            {
                rightTarget = RightRest;
                leftTarget = LeftRest;
                lean = default;
            }
            float t = 1 - Mathf.Exp(-Time.deltaTime * 5f);
            look = Vector2.Lerp(look, lookTarget, 1 - Mathf.Exp(-Time.deltaTime * 3f));
            right = Vector3.Lerp(right, rightTarget, t);
            left = Vector3.Lerp(left, leftTarget, t);
            figure.Pose(look, t, lean);
            figure.MoveRight(right, 1f);
            figure.MoveLeft(left, 1f);
        }
    }
}
