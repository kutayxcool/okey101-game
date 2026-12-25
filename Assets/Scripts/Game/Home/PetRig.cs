using UnityEngine;

namespace Okey.Game
{
    internal enum PetMood { Stand, Walk, Sit, Sleep, Jump }

    // Kedi ve köpeğin duruşları: yürüyüş, oturuş, uyku, sıçrama; kuyruk, soluk, göz ve oyuncuya bakış. Evdeki de sokaktaki de bunu kullanır.
    internal sealed class PetRig
    {
        readonly Creature body;
        readonly bool dog;
        readonly System.Random rand;
        internal PetMood Mood;
        internal float Phase, Jump, Happy;      // adımın evresi, sıçramanın yeri (0–1), okşanmanın kalan süresi
        readonly Vector3[] pose = new Vector3[20], shown = new Vector3[20];
        float drop, shownDrop, blinkAt;
        float Next(float a, float b) => a + (float)rand.NextDouble() * (b - a);

        internal PetRig(Creature body, bool dog, System.Random rand) => (this.body, this.dog, this.rand) = (body, dog, rand);

        /// <summary>me: oyuncunun ayağı, frame'in üstündeki uzayda. look: oyuncuya baksın mı.</summary>
        internal void Pose(Transform frame, Vector3 me, bool look, float dt)
        {
            for (int i = 0; i < 20; i++) pose[i] = Vector3.zero;
            float t = Time.time, breath = Mathf.Sin(t * (Mood == PetMood.Sleep ? 1.5f : 2.4f));
            drop = 0;
            void Legs(float frontUp, float frontLow, float frontPaw, float thigh, float shank, float foot, float splay = 0)
            {
                for (int s = 0; s < 2; s++)
                {
                    int f = Creature.Front + s * 3, h = Creature.Hind + s * 3, k = s == 0 ? -1 : 1;
                    pose[f] = new(frontUp, 0, 0); pose[f + 1] = new(frontLow, 0, 0); pose[f + 2] = new(frontPaw, 0, 0);
                    pose[h] = new(thigh, k * splay, 0); pose[h + 1] = new(shank, 0, 0); pose[h + 2] = new(foot, 0, 0);
                }
            }
            float scale = dog ? 2.15f : 1;
            switch (Mood)
            {
                case PetMood.Walk:
                    for (int s = 0; s < 2; s++)
                    {
                        // Çapraz ayaklar birlikte; öne giden ayak bükülür.
                        float a = Phase + s * Mathf.PI, b = Phase + (1 - s) * Mathf.PI + .5f;
                        int f = Creature.Front + s * 3, h = Creature.Hind + s * 3;
                        float liftF = Mathf.Max(0, Mathf.Cos(a)), liftH = Mathf.Max(0, Mathf.Cos(b));
                        pose[f] = new(-22 * Mathf.Sin(a) - 8 * liftF, 0, 0);
                        pose[f + 1] = new(6 + 42 * liftF, 0, 0);
                        pose[f + 2] = new(-6 + 26 * liftF, 0, 0);
                        pose[h] = new(-20 * Mathf.Sin(b) - 14 * liftH, 0, 0);
                        pose[h + 1] = new(30 * liftH, 0, 0);
                        pose[h + 2] = new(-18 * liftH, 0, 0);
                    }
                    drop = -.004f * scale + .005f * scale * Mathf.Sin(Phase * 2);
                    pose[Creature.Spine] = new(0, 3 * Mathf.Sin(Phase), 0);
                    pose[Creature.Chest] = new(0, -4 * Mathf.Sin(Phase), 0);
                    break;
                case PetMood.Sit:
                    drop = -.122f * scale * (dog ? 1.03f : 1);
                    pose[Creature.Hips] = new(-37, 0, 0);
                    pose[Creature.Spine] = new(-9, 0, 0);
                    pose[Creature.Chest] = new(3, 0, 0);
                    pose[Creature.Neck] = new(8, 0, 0);
                    pose[Creature.Head] = new(32, 0, 0);
                    Legs(43, 2, -2, -38, 68, -32, 14);
                    break;
                case PetMood.Sleep:
                    drop = -.142f * scale * (dog ? 1.02f : 1);
                    // Kedi kıvrılır, köpek başını patilerine koyar.
                    pose[Creature.Spine] = new(0, dog ? 6 : 26, 0);
                    pose[Creature.Chest] = new(2, dog ? 6 : 30, 0);
                    pose[Creature.Neck] = new(dog ? 26 : 30, dog ? 4 : 32, 0);
                    pose[Creature.Head] = new(dog ? -14 : 2, dog ? 0 : 22, dog ? 0 : 14);
                    Legs(-72, -8, -4, -62, 128, -62, 10);
                    pose[Creature.Tail] = new(dog ? 40 : 24, dog ? 20 : -62, 0);
                    pose[Creature.Tail + 1] = new(dog ? 20 : 10, dog ? 10 : -44, 0);
                    pose[Creature.Tail + 2] = new(dog ? 10 : 22, -40, 0);
                    break;
                case PetMood.Jump:
                    float air = Mathf.Sin(Jump * Mathf.PI);
                    Legs(-38 * air, 20 * air, 0, 34 * air, -10 * air, 14 * air);
                    pose[Creature.Hips] = new(Mathf.Lerp(-26, 24, Jump) * air, 0, 0);
                    break;
            }
            pose[Creature.Spine].x += breath * .7f;
            float wag = dog ? Happy > 0 ? 34 * Mathf.Sin(t * 17) : Mood == PetMood.Sleep ? 0 : 9 * Mathf.Sin(t * 5) : Mood == PetMood.Sleep ? 3 * Mathf.Sin(t * .8f) : 15 * Mathf.Sin(t * 1.3f);
            if (dog || Mood != PetMood.Sit) { pose[Creature.Tail].y += wag; pose[Creature.Tail + 1].y += wag * .6f; pose[Creature.Tail + 2].y += wag * .5f; }
            else { pose[Creature.Tail] = new(34, 30, 0); pose[Creature.Tail + 1] = new(-6, 42, 0); pose[Creature.Tail + 2] = new(-12, 40 + 14 * Mathf.Sin(t * 1.6f), 0); } // patilerine dolar
            // Yakındaki oyuncuya bakar.
            if (look && (Mood is PetMood.Sit or PetMood.Stand || Happy > 0 && Mood == PetMood.Sleep))
            {
                var eye = me + Vector3.up * 1.55f - frame.localPosition - Vector3.up * (dog ? .7f : .3f);
                var local = Quaternion.Inverse(frame.localRotation) * eye;
                float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -72, 72), pitch = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -42, 15);
                pose[Creature.Neck] += new Vector3(pitch * .4f, yaw * .45f, 0);
                pose[Creature.Head] += new Vector3(pitch * .5f, yaw * .5f, Happy > 0 ? 9 * Mathf.Sin(t * 1.9f) : 0);
            }
            Settle(dt);
            bool shut = Mood == PetMood.Sleep && Happy <= 0 || Happy > 0 && !dog;
            if (!shut)
            {
                if (t > blinkAt + .13f) blinkAt = t + Next(2, 6);
                shut = t > blinkAt;
            }
            body.Blink(shut);
        }

        internal void Snap(Transform frame) { Pose(frame, Vector3.one * 50, false, 0); Settle(9); }

        void Settle(float dt)
        {
            float k = 1 - Mathf.Exp(-dt * (Mood == PetMood.Walk ? 22 : 7));
            shownDrop = Mathf.Lerp(shownDrop, drop, k);
            body.Bones[Creature.Hips].localPosition = body.RestHips + Vector3.up * shownDrop;
            for (int i = 0; i < 20; i++)
            {
                shown[i] = Vector3.Lerp(shown[i], pose[i], k);
                body.Bones[i].localRotation = Quaternion.Euler(shown[i]);
            }
        }
    }
}
