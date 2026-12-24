// Baskılı yüzler (okey taşı, iskambil kâğıdı): URP Lit gibi ışık alır ama ışık belli bir parlaklıkta yumuşakça durur.
// Lambanın tam altındaki kâğıt bembeyaz patlamaz, kırmızı mürekkep turuncuya kaymaz.
Shader "Okey/Baski"
{
    Properties
    {
        [MainTexture] _BaseMap("Doku", 2D) = "white" {}
        [MainColor] _BaseColor("Renk", Color) = (1,1,1,1)
        _Smoothness("Pürüzsüzlük", Range(0.0, 1.0)) = 0.3
        [NoScaleOffset] _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Normal gücü", Float) = 1.0
        [HideInInspector] _Cull("__cull", Float) = 2.0
        [HideInInspector] _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5
        [HideInInspector] _Metallic("Metallic", Range(0.0, 1.0)) = 0.0
        [HideInInspector] _SpecColor("Specular", Color) = (0.2, 0.2, 0.2)
        [HideInInspector] _OcclusionStrength("Strength", Range(0.0, 1.0)) = 1.0
        [HideInInspector] _EmissionColor("Color", Color) = (0,0,0)
        [HideInInspector] _Surface("__surface", Float) = 0.0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex LitPassVertex
            #pragma fragment BaskiFragment

            #pragma multi_compile_local _ _NORMALMAP // malzemeler oyun içinde kurulur: çeşit derlemede ayıklanmasın
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _LIGHT_LAYERS
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            half4 BaskiFragment(Varyings input) : SV_Target0
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                SurfaceData surface;
                InitializeStandardLitSurfaceData(input.uv, surface);
                half3 paint = surface.albedo;
                surface.albedo = 1; // önce yalnız ışığı ölç

                InputData data;
                InitializeInputData(input, surface.normalTS, data);
                InitializeBakedGIData(input, data);
                half3 light = UniversalFragmentPBR(data, surface).rgb;

                const half knee = .55, limit = 1.0;
                half level = max(dot(light, half3(.2126, .7152, .0722)), 1e-4);
                half soft = level < knee ? level : knee + (limit - knee) * (1 - exp((knee - level) / (limit - knee)));
                light *= soft / level;
                light = lerp(dot(light, half3(.2126, .7152, .0722)).xxx, light, .72); // sıcak lamba baskının rengini boyamasın
                return half4(MixFog(paint * light, data.fogCoord), 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
        UsePass "Universal Render Pipeline/Lit/DEPTHNORMALS"
    }
}
