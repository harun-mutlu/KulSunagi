// Menü arka planı "Kor Gecesi": haritayı tamamen örter; karanlıktan yükselen korlar, alttan kızıl ışık, akan duman.
// Dokusuz, tamamen hesapla. Saat _T'den gelir (menüde oyun duraklatılı olduğu için _Time donar).
Shader "KulSunagi/MenuArkaPlan"
{
    Properties
    {
        [PerRendererData] _MainTex ("Doku", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "AlevOrtak.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };

            float _T;


            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float2 Hash22(float2 p) { return float2(Hash21(p), Hash21(p + 19.19)); }

            // Yükselen kor tanecikleri: ızgara hücresi başına en fazla bir kor, yukarı akar ve salınır
            float3 Embers(float2 p, float scale, float speed, float density, float t)
            {
                float2 q = p * scale;
                q.y -= t * speed;
                q.x += sin(q.y * 0.6 + t * 0.8) * 0.35;
                float2 cell = floor(q);
                float2 f = frac(q) - 0.5;
                float h = Hash21(cell);
                if (h < 1.0 - density) return 0;
                float2 off = (Hash22(cell) - 0.5) * 0.6;
                float d = length(f - off);
                float flick = 0.6 + 0.4 * sin(t * (3.0 + h * 5.0) + h * 40.0);
                float core = smoothstep(0.07, 0.0, d);
                float halo = smoothstep(0.3, 0.0, d) * 0.25;
                return (core + halo) * flick * lerp(float3(1.0, 0.35, 0.05), float3(1.0, 0.75, 0.3), h);
            }

            float3 KorGecesi(float2 uv, float2 p, float t)
            {
                float3 c = lerp(float3(0.11, 0.03, 0.012), float3(0.012, 0.008, 0.018), smoothstep(0.0, 0.85, uv.y));
                float smoke = Fbm(p * 1.4 + float2(t * 0.025, -t * 0.05));
                float smoke2 = Fbm(p * 3.0 + float2(-t * 0.04, -t * 0.09) + smoke);
                c += float3(0.07, 0.035, 0.03) * smoke * smoke2 * (1.2 - uv.y);
                c += float3(0.55, 0.13, 0.02) * exp(-uv.y * 4.5) * (0.65 + 0.35 * Fbm(p * 2.0 + t * 0.12));
                c += Embers(p, 6.0, 0.35, 0.18, t) * 0.55;
                c += Embers(p + 3.1, 11.0, 0.6, 0.14, t) * 0.4;
                c += Embers(p + 7.7, 20.0, 1.0, 0.12, t) * 0.25;
                return c;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _T; // duraklatmadan etkilenmeyen saat (CharacterSelectUI her kare verir)
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float2 uv = i.uv;
                float2 p = float2(uv.x * aspect, uv.y);
                float3 c = KorGecesi(uv, p, t);
                // Kenar kararması
                float2 v = uv - 0.5;
                c *= 1.0 - dot(v, v) * 1.1;
                return half4(c, i.color.a);
            }
            ENDHLSL
        }
    }
}
