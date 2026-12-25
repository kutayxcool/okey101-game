// Telefon oyunlarının simgeleri: dönerken dikey bulanıklık, üstünden geçen ışık, beyaz parlama ve soluklaşma.
// Köşe verisi: uv1 = simgenin dokudaki kutusu (sol, alt, sağ, üst), uv2 = (bulanıklık, ışık süzmesi, parlama, soluklaşma).
Shader "Okey/EkranSimge"
{
    Properties
    {
        [PerRendererData] _MainTex ("Doku", 2D) = "white" {}
        _Color ("Renk", Color) = (1,1,1,1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 cell : TEXCOORD1; float4 fx : TEXCOORD2; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 at : TEXCOORD1; float4 cell : TEXCOORD2; float4 fx : TEXCOORD3; };

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _ClipRect;

            v2f vert (appdata v)
            {
                v2f o;
                o.at = v.vertex;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Color;
                o.uv = v.uv;
                o.cell = v.cell;
                o.fx = v.fx;
                return o;
            }

            // Kutunun dışı boştur: bulanıklık komşu simgeyi taşımaz.
            float4 Tap (float2 uv, float4 cell)
            {
                float2 s = step(cell.xy, uv) * step(uv, cell.zw);
                float4 c = tex2Dlod(_MainTex, float4(uv, 0, 0));
                c.a *= s.x * s.y;
                c.rgb *= c.a;
                return c;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 inside = step(i.cell.xy, i.uv) * step(i.uv, i.cell.zw);
                float4 c = tex2D(_MainTex, i.uv);
                c.a *= inside.x * inside.y;
                float2 box = i.cell.zw - i.cell.xy;
                if (i.fx.x > .002)
                {
                    float4 sum = 0;
                    float weight = 0;
                    // Örnekler noktadan noktaya kaydırılır: basamak yerine düzgün bir iz kalır.
                    float shift = frac(52.9829189 * frac(dot(floor(i.pos.xy), float2(.06711056, .00583715)))) - .5;
                    for (int k = -11; k <= 11; k++)
                    {
                        float w = 1 - abs(k + shift) / 13.0;
                        sum += Tap(i.uv + float2(0, (k + shift) / 22.0 * i.fx.x * box.y), i.cell) * w;
                        weight += w;
                    }
                    sum /= weight;
                    c = float4(sum.rgb / max(sum.a, .001), saturate(sum.a * (1 + i.fx.x * .55)));
                }
                float2 l = (i.uv - i.cell.xy) / max(box, .0001);
                float d = l.x * .72 + l.y * .5 - i.fx.y * 1.9 + .32;
                float band = i.fx.y > 0 ? 1 - smoothstep(0, .11, abs(d)) : 0;
                float grey = dot(c.rgb, float3(.3, .59, .11));
                c.rgb = lerp(c.rgb, grey.xxx, i.fx.w);
                c *= i.color;
                c.rgb = lerp(c.rgb + band * .6, 1, saturate(i.fx.z));
                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.at.xy, _ClipRect);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
