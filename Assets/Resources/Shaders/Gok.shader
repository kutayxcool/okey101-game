// Kariyerde gökyüzü: ufuktan tepeye renk geçişi, ağır ağır kayan bulutlar, gece yıldız ve ay. Sis uygulanmaz;
// ufuk rengi sis rengiyle aynıdır, uzaktaki evler göğe karışır.
Shader "Okey/Gok"
{
    Properties
    {
        _Bulut ("Bulut dokusu", 2D) = "black" {}
        _Ufuk ("Ufuk", Color) = (.6,.7,.8,1)
        _Tepe ("Tepe", Color) = (.3,.5,.8,1)
        _BulutRengi ("Bulut rengi", Color) = (1,1,1,1)
        _Kapali ("Bulutsuzluk", Range(0,1)) = .52
        _Gece ("Yıldız ve ay", Range(0,1)) = 0
        _Ay ("Ayın yönü", Vector) = (.36,.58,-.73,0)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "IgnoreProjector" = "True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Fog { Mode Off }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            sampler2D _Bulut;
            fixed4 _Ufuk, _Tepe, _BulutRengi;
            float _Kapali, _Gece;
            float4 _Ay;

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float Cloud (float2 uv, float2 drift)
            {
                return tex2D(_Bulut, uv * .085 + drift).r * .68 + tex2D(_Bulut, uv * .27 + drift * 1.8).r * .32;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float up = saturate(d.y);
                float3 c = lerp(_Ufuk.rgb, _Tepe.rgb, pow(up, .6));

                float2 uv = d.xz / (max(d.y, 0) + .20);
                float2 drift = _Time.x * float2(.020, .008);
                float n = Cloud(uv, drift);
                float lit = saturate(.62 + (n - Cloud(uv + float2(.22, .30), drift)) * 2.6);
                float k = smoothstep(_Kapali, _Kapali + .24, n) * smoothstep(.03, .26, d.y);

                float3 q = d * 95, cell = floor(q);
                float h = frac(sin(dot(cell, float3(12.9898, 78.233, 37.719))) * 43758.5453);
                float star = step(.982, h) * saturate(1 - length(frac(q) - .5) * 3.4) * (.35 + .65 * frac(h * 913.7)) * smoothstep(.06, .32, d.y);
                float m = dot(d, normalize(_Ay.xyz));
                float disc = smoothstep(.99952, .99966, m) * (.80 + .20 * tex2D(_Bulut, d.xy * 5).r);
                float halo = pow(saturate(m), 420) * .20;
                c += _Gece * (star * (1 - k) * float3(.92, .95, 1) + (disc * (1 - k * .75) + halo) * float3(.92, .90, .80));

                c = lerp(c, _BulutRengi.rgb * lerp(.70, 1.05, lit), k * .88);
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
