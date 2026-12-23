// Fenerin ve sahne projektörlerinin ışık demeti: derinlik testli, eklenerek parlayan, köşe rengine göre sönen saydam yüzey.
Shader "Okey/Huzme"
{
    Properties
    {
        _Color ("Renk", Color) = (1,1,1,1)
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

            fixed4 _Color;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float3 normal : TEXCOORD0; float3 view : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Color;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.view = _WorldSpaceCameraPos - mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Demetin kenarı yumuşak görünsün: yüzey göze ne kadar dönükse o kadar parlar.
                fixed4 c = i.color;
                float face = abs(dot(normalize(i.normal), normalize(i.view)));
                c.a *= face * face;
                return c;
            }
            ENDCG
        }
    }
}
