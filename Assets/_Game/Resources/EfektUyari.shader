// Düşman saldırı uyarısı: zemine yaslanan daire. Yarı saydam dolgu, gürültülü parlak kenar,
// merkezden kenara dolan zamanlayıcı (_Progress 0→1), sona yaklaştıkça hızlanan nabız.
Shader "KulSunagi/EfektUyari"
{
    Properties
    {
        _BaseColor ("Renk", Color) = (1, 0.3, 0.1, 1)
        _Progress ("İlerleme", Range(0, 1)) = 0
        _Seed ("Tohum", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-40" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Offset -3, -3
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "AlevOrtak.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Progress;
                float _Seed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 c = i.uv * 2.0 - 1.0;
                float r = length(c);
                if (r > 1.0) return 0;
                float ang = atan2(c.y, c.x);
                float n = Fbm(float2(ang * 3.0 + _Seed, r * 4.0 - _Time.y * 1.5));
                float p = saturate(_Progress);

                float rim = smoothstep(0.86, 0.95, r) * (1.0 - smoothstep(0.96, 1.0, r));
                rim *= 0.7 + n * 0.6;
                float inner = 1.0 - smoothstep(p - 0.02, p, r);                 // dolmuş kısım
                float front = smoothstep(p - 0.08, p, r) * (1.0 - smoothstep(p, p + 0.015, r));
                float pulse = 0.75 + 0.25 * sin(_Time.y * lerp(6.0, 22.0, p));
                float fill = 0.16 + (0.5 + n * 0.5) * 0.12;

                float a = fill + inner * 0.2 + front * 0.55 * step(0.02, p) + rim * 0.95 * pulse;
                a *= _BaseColor.a;
                float3 col = _BaseColor.rgb * (1.0 + rim * 1.4 * pulse + front * 1.2);
                return half4(col, saturate(a));
            }
            ENDHLSL
        }
    }
}
