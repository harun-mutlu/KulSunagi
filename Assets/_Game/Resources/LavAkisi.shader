// Lav nehri: akış yönünde kayan, kabuklanan ve çatlaklarından parlayan lav (dokusuz, hesapla).
// Şerit uv'si: x enine (0..genişlik/8), y akış boyunca (metre/8). Kenarlar soğuyup kararır.
Shader "KulSunagi/LavAkisi"
{
    Properties
    {
        _Genislik ("Enine uv genişliği", Float) = 1.625
        _Hiz ("Akış hızı", Float) = 0.35
        _Parlaklik ("Parlaklık", Float) = 1.0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "AlevOrtak.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float fog : TEXCOORD1; };

            CBUFFER_START(UnityPerMaterial)
            float _Genislik, _Hiz, _Parlaklik;
            CBUFFER_END

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _Hiz;
                float2 p = float2(i.uv.x * 2.2, i.uv.y * 1.4);
                float akis = Fbm(p + float2(0.0, -t));
                float kabuk = Fbm(p * 1.9 + float2(akis * 1.3, -t * 1.6));
                float kenar = abs(i.uv.x / max(_Genislik, 0.01) - 0.5) * 2.0;
                float soguk = smoothstep(0.42, 0.68, kabuk + kenar * 0.35);
                float nabiz = 0.85 + 0.15 * sin(_Time.y * 2.0 + i.uv.y * 3.0);
                float3 sicak = lerp(float3(1.0, 0.62, 0.12) * 3.2, float3(0.95, 0.22, 0.03) * 1.7, saturate(akis * 1.4 - 0.2));
                float3 renk = lerp(sicak * nabiz, float3(0.1, 0.025, 0.015), soguk);
                renk *= _Parlaklik;
                renk = MixFog(renk, i.fog);
                return half4(renk, 1.0);
            }
            ENDHLSL
        }
    }
}
