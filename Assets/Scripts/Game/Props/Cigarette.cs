using UnityEngine;
using static Okey.Game.Shapes;

namespace Okey.Game
{
    internal sealed class Cigarette
    {
        static readonly Vector3 tray = new(-.828f, .7835f, -1.565f);
        public static readonly Bounds Target = new(tray + Vector3.up * .025f, new(.16f, .086f, .15f));
        public static readonly Vector3 Rest = tray + new Vector3(.072f, .037f, -.032f);
        public static readonly Quaternion RestRotation = Quaternion.Euler(6, -66, 0);
        public readonly Transform Body;
        readonly Renderer ember;
        readonly MaterialPropertyBlock tint = new();
        readonly ParticleSystem smoke;
        static Material haze, metal;
        static Mesh dish;

        public Cigarette(Transform seat)
        {
            if (!dish) dish = Lathe(new(0, 0), new(51, 0), new(58, 4), new(65, 28), new(64, 31),
                new(58, 31), new(55, 28), new(49, 10), new(45, 8), new(0, 8));
            if (!metal)
            {
                metal = new Material(Paint(0xb4b4af));
                metal.SetFloat("_Metallic", .54f);
                metal.SetFloat("_Smoothness", .73f);
            }
            Vessel(seat, "Küllük", dish, metal).transform.localPosition = tray;
            Disc(seat, tray + Vector3.up * .009f, .084f, .002f, 0x585451);
            Body = Root(seat, "Sigara", Rest);
            Body.localRotation = RestRotation;
            Disc(Body, new(0, 0, .011f), .0085f, .022f, 0xd48137).localRotation = Quaternion.Euler(90, 0, 0);
            Disc(Body, new(0, 0, .052f), .0084f, .060f, 0xfff9ed).localRotation = Quaternion.Euler(90, 0, 0);
            var tip = Part(Body, PrimitiveType.Sphere, new(0, 0, .082f), Vector3.one * .009f, 0xff5916, true);
            ember = tip.GetComponent<Renderer>();
            smoke = Root(Body, "Duman", tip.localPosition).gameObject.AddComponent<ParticleSystem>();
            smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = smoke.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 48;
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(.04f, .068f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.8f);
            var shape = smoke.shape;
            shape.enabled = false;
            var emission = smoke.emission;
            emission.rateOverTime = 9;
            var velocity = smoke.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-.017f, .032f);
            velocity.y = new ParticleSystem.MinMaxCurve(.11f, .16f);
            velocity.z = new ParticleSystem.MinMaxCurve(-.018f, .018f);
            var size = smoke.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(
                new Keyframe(0, .2f), new Keyframe(.56f, 1), new Keyframe(1, 0)));
            if (!haze)
            {
                var texture = new Texture2D(32, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float a = Mathf.Clamp01(1 - new Vector2(x - 15.5f, y - 15.5f).sqrMagnitude / 240);
                    texture.SetPixel(x, y, new Color(1, 1, 1, a * a));
                }
                texture.Apply(false, true);
                haze = new Material(Bootstrap.Current.smokeBillboard);
                haze.SetTexture("_BaseMap", texture);
            }
            smoke.GetComponent<ParticleSystemRenderer>().sharedMaterial = haze;
            smoke.Play();
        }

        public void Glow(bool atMouth)
        {
            float pulse = .5f + .5f * Mathf.Sin(Time.time * 8);
            float light = atMouth ? .74f + .26f * pulse : .18f + .09f * pulse;
            tint.SetColor("_BaseColor", Color.Lerp(new Color(.5f, .035f, .01f), new Color(2, .68f, .08f), light));
            ember.SetPropertyBlock(tint);
        }

        public void Puff(Vector3 origin, Vector3 forward)
        {
            for (int i = 0; i < 10; i++)
                smoke.Emit(new ParticleSystem.EmitParams
                {
                    position = origin,
                    velocity = forward * (.19f + i * .025f) + Random.insideUnitSphere * .065f,
                    startLifetime = 1.05f,
                    startSize = .115f
                }, 1);
        }
    }
}
