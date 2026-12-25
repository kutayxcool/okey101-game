// Havai fişek kıvılcımı: kenarı yumuşak, ortası beyaza yakın, eklenerek parlayan ışık. Sisten etkilenmez.
Shader "Okey/Kivilcim"
{
    Properties
    {
        _Gain ("Parlaklık", Float) = 1.6
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            ZTest LEqual
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _Gain;

            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv * 2 - 1;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float r = saturate(1 - dot(i.uv, i.uv));
                float core = r * r * r;
                fixed4 c;
                c.rgb = lerp(i.color.rgb, fixed3(1, 1, 1), core * .55) * _Gain;
                c.a = i.color.a * r * r;
                return c;
            }
            ENDCG
        }
    }
}
