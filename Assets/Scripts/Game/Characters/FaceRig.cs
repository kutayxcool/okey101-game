using UnityEngine;

namespace Okey.Game
{
    // Yüz: göz kırpma, sese göre açılan çene, gülme, üzülme, kaş ve göz hareketi.
    // Şekiller modelin yüz ağında (_Portrait) hazırdır; Tools/Blender/cizgi/yuz.py yontar.
    internal sealed class FaceRig
    {
        // Çizgi film başının ölçüleri: baş kemiğinden uzaklık, boyu 1 olan figürde metre.
        internal const float EyeUp = .174f, EyeOut = .168f, EyeSide = .060f, MouthUp = .031f, MouthOut = .194f, EarSide = .165f, Crown = .37f, Top = .45f;

        enum Shape { Half, Shut, Jaw, Smile, Sad, BrowUp, Frown, Side, Up }
        static readonly string[] Names = { "Kirp1", "Kirp2", "Cene", "Gulus", "Uzgun", "KasYukari", "KasCatik", "BakYan", "BakUst" };

        // Hareket kaydı: bütün yüzlere aynı çene ve göz kapağı konumu (0-1).
        internal static (float jaw, float blink)? Force;
        // Deneme çekimi: bütün yüzler aynı duyguda dursun.
        internal static float? ForceMood;

        readonly SkinnedMeshRenderer face;
        readonly int[] index = new int[Names.Length];
        readonly float[] shown = new float[Names.Length];
        readonly float calm;
        float nextBlink, blinkAt = -1, jaw, jawTarget, mood, moodTarget, talked, nextDart, browUntil;
        Vector2 dart, glance, eyes;

        FaceRig(SkinnedMeshRenderer face)
        {
            this.face = face;
            var mesh = face.sharedMesh;
            for (int i = 0; i < Names.Length; i++)
            {
                index[i] = -1;
                for (int k = 0; k < mesh.blendShapeCount; k++)
                    if (mesh.GetBlendShapeName(k).EndsWith(Names[i])) index[i] = k;
            }
            for (int k = 0; k < mesh.blendShapeCount; k++) face.SetBlendShapeWeight(k, 0); // yüz her zaman dinlenik başlasın
            calm = Random.Range(.10f, .38f); // herkesin durağan yüzü biraz farklı: hafif tebessüm
            nextBlink = Time.time + Random.Range(.4f, 4f);
        }

        public static FaceRig Attach(Transform model)
        {
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                if (skin.sharedMesh && skin.sharedMesh.blendShapeCount > 0) return new FaceRig(skin);
            return null;
        }

        /// <summary>Çene: 0 kapalı, 1 tam açık.</summary>
        public void Talk(float level) => jawTarget = level;

        /// <summary>Duygu: -1 üzgün, 0 sakin, 1 neşeli.</summary>
        public void Feel(float value) => moodTarget = value;

        /// <summary>Gözlerin başa göre bakışı (derece): baş dönene kadar gözler önden gider. x sağa, y yukarı.</summary>
        public void Glance(Vector2 degrees) => glance = degrees;

        public void Tick()
        {
            if (!face) return;
            if (Force is { } f)
            {
                Blink(f.blink);
                Set(Shape.Jaw, f.jaw);
                return;
            }
            float now = Time.time, dt = Time.deltaTime;
            if (now >= nextBlink)
            {
                blinkAt = now;
                nextBlink = now + (Random.value < .18f ? .28f : Random.Range(2.2f, 6.5f)); // arada bir çift kırpma
            }
            float u = (now - blinkAt) / .19f;
            Blink(u is >= 0 and < 1 ? Mathf.Clamp01(Mathf.Sin(u * Mathf.PI) * 1.25f) : 0);

            jaw = Mathf.Lerp(jaw, jawTarget, 1 - Mathf.Exp(-dt * 22));
            Set(Shape.Jaw, jaw < .01f ? 0 : jaw);
            talked = Mathf.Lerp(talked, jawTarget > .08f ? 1 : 0, 1 - Mathf.Exp(-dt * 3));

            mood = Mathf.Lerp(mood, ForceMood ?? moodTarget, 1 - Mathf.Exp(-dt * 6));
            Set(Shape.Smile, Mathf.Clamp01(mood + calm * (1 - Mathf.Abs(mood))));
            Set(Shape.Sad, Mathf.Clamp01(-mood));

            // Konuşurken ve neşelenince kaşlar kalkar, sıkılınca çatılır.
            if (talked > .5f && now >= browUntil && Random.value < dt * .9f) browUntil = now + Random.Range(.35f, .9f);
            float raise = Mathf.Max(now < browUntil ? .8f * talked : 0, Mathf.Clamp01(mood) * .55f);
            Set(Shape.BrowUp, Mathf.Lerp(shown[(int)Shape.BrowUp], raise, 1 - Mathf.Exp(-dt * 9)));
            Set(Shape.Frown, Mathf.Clamp01(-mood) * .35f);

            // Gözler küçük sıçramalarla gezinir, bakılan yere baştan önce varır.
            if (now >= nextDart)
            {
                dart = Random.value < .45f ? Vector2.zero : new Vector2(Random.Range(-7f, 7f), Random.Range(-3f, 4f));
                nextDart = now + Random.Range(.7f, 2.8f);
            }
            eyes = Vector2.Lerp(eyes, glance + dart, 1 - Mathf.Exp(-dt * 20));
            Set(Shape.Side, Mathf.Clamp(-eyes.x / 20, -1.1f, 1.1f));
            Set(Shape.Up, Mathf.Clamp(eyes.y / 14, -1.1f, 1.1f));
        }

        // Kapak yay çizerek iner: yarı yolda ara şekil, sonunda tam kapalı şekil.
        void Blink(float t)
        {
            Set(Shape.Half, 1 - Mathf.Abs(2 * t - 1));
            Set(Shape.Shut, Mathf.Max(0, 2 * t - 1));
        }

        void Set(Shape shape, float weight)
        {
            int i = (int)shape;
            if (index[i] < 0 || Mathf.Abs(weight - shown[i]) < (weight == 0 ? 1e-6f : .004f)) return;
            face.SetBlendShapeWeight(index[i], (shown[i] = weight) * 100);
        }
    }
}
