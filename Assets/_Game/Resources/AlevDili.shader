// Alev dili / duman parçacığı (dik billboard). Dokusuz: şekil ve hareket gürültüyle hesaplanır.
// Köşe akışları: TEXCOORD0.xy = uv, .z = parçacığa sabit rastgele sayı, .w = yaş (0-1). Renk alfası = solma.
// _Mode 0: eklemeli alev dili (uç kıvrılır, yukarı akar). _Mode 1: saydam duman bulutu.
Shader "KulSunagi/AlevDili"
{
    Properties
    {
        _Mode ("Mod (0 alev, 1 duman)", Float) = 0
        _Intensity ("Parlaklık", Float) = 1.6
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Kaynak", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Hedef", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend [_SrcBlend] [_DstBlend]
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "AlevOrtak.hlsl"

            struct Attributes { float4 positionOS : POSITION; float4 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 uv : TEXCOORD0; float4 color : COLOR; };

            float _Mode, _Intensity;

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float2 uv = i.uv.xy;
                float seed = i.uv.z * 61.7;
                float age = i.uv.w;

                if (_Mode > 0.5)
                {
                    float n = Fbm(uv * 2.6 + float2(seed, seed * 0.7 - t * 0.6));
                    float d = length(uv - 0.5) + (n - 0.5) * 0.28;
                    float a = (1.0 - smoothstep(0.12, 0.48, d)) * i.color.a;
                    return half4(i.color.rgb * (0.7 + 0.3 * n), a);
                }

                // Alev dili: yukarı hızla akan gürültü, tabanda sıcak ve geniş, yükseldikçe incelip soğuyan bir sıcaklık alanı.
                // Sert eşik yok: kenarlar kızıl ve saydam, yalnız tabanın ortası turuncu-sarı.
                float rise = t * 2.6 + seed;
                float n = Fbm(float2(uv.x * 3.2 + seed, uv.y * 2.4 - rise));
                float n2 = Fbm(float2(uv.x * 6.5 - seed, uv.y * 5.0 - rise * 1.6));
                // Yanlara salınım: yükseldikçe artar, her parçacıkta farklı evre (seed) → aynı koni tekrar etmez
                float sway = sin(uv.y * 5.0 - t * 7.0 + seed * 6.3) * 0.09 + (n - 0.5) * 0.75;
                float x = uv.x - 0.5 + sway * uv.y;
                // Damla silueti: yuvarlak taban, sivri uç (düz üçgen değil)
                float halfW = 0.44 * sqrt(saturate(1.0 - uv.y)) * sqrt(smoothstep(0.0, 0.3, uv.y)) + 0.01;
                float horiz = pow(saturate(1.0 - abs(x) / halfW), 1.2);
                float vert = pow(saturate(1.0 - uv.y), 0.9) * smoothstep(0.0, 0.1, uv.y);
                float heat = horiz * vert * 2.4 - (1.0 - n2) * 0.95 * uv.y * uv.y - (1.0 - n) * 0.25;
                heat = saturate(heat) * (1.0 - age * 0.45) * i.color.a;
                heat = heat * heat * (3.0 - 2.0 * heat);
                return half4(FireRamp(heat * 0.82) * heat * _Intensity, 1.0);
            }
            ENDHLSL
        }
    }
}
