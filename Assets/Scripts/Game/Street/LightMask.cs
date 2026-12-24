using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Okey.Game
{
    /// <summary>
    /// Hangi lambanın neyi aydınlattığı. Işıklar Forward+ ile hesaplanır: bir yüzeye düşen lamba sayısında sınır yoktur,
    /// zeminin yan yana parçaları aynı ışığı alır. Bu yöntem Light.cullingMask'i tanımaz; aynı ayrım (güneş yalnız dışarıya,
    /// merdiven lambası yalnız merdivene) çizim katmanlarıyla yapılır. Lamba AddLight ile eklenir, maskesi Only ile,
    /// nesnenin katmanı Layer ya da StreetBuilder.SetLayer ile verilir.
    /// </summary>
    internal static class LightMask
    {
        // Işık ayrımında kullanılan katmanlar ve çizim katmanı sıraları (ProjectSetup.LightLayers aynı sırayla adlandırır).
        static readonly int[] layers = { 0, 1, StreetBuilder.Outside, Apartman.Inside, Apartman.DoorLayer, 31 };

        static uint Bit(int layer) => 1u << Mathf.Max(0, System.Array.IndexOf(layers, layer));

        internal static Light AddLight(this GameObject g)
        {
            var light = g.AddComponent<Light>();
            light.Only(~0);
            return light;
        }

        /// <summary>Lambayı yalnız verilen katmanlara çalıştırır (Light.cullingMask biçiminde).</summary>
        internal static void Only(this Light light, int mask)
        {
            light.cullingMask = mask;
            uint bits = 0;
            foreach (int layer in layers) if ((mask & 1 << layer) != 0) bits |= Bit(layer);
            light.GetUniversalAdditionalLightData().renderingLayers = bits;
        }

        /// <summary>Birden çok yerin lambasından ışık alan nesnenin (gezen arkadaş) çizim katmanları.</summary>
        internal static uint Both(params int[] many)
        {
            uint bits = 0;
            foreach (int layer in many) bits |= Bit(layer);
            return bits;
        }

        internal static void Layer(this GameObject g, int layer)
        {
            g.layer = layer;
            if (g.TryGetComponent<Renderer>(out var r)) r.renderingLayerMask = Bit(layer);
        }
    }
}
