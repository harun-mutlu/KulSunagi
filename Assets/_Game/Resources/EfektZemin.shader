// Zemin izi (yanık, buz, kül): araziye yaslanan dörtgen, gürültülü kenar, sönen sıcak çekirdek.
Shader "KulSunagi/EfektZemin"
{
    Properties
    {
        _BaseColor ("İz rengi (alfa = koyuluk)", Color) = (0.06, 0.04, 0.03, 0.8)
        _GlowColor ("Kor (HDR)", Color) = (0, 0, 0, 0)
        _Seed ("Tohum", Float) = 0
        _Ring ("Halka", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-50" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Offset -2, -2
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
                float4 _GlowColor;
                float _Seed;
                float _Ring;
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
                float2 s = float2(_Seed * 13.1, _Seed * 7.7);
                float n = Fbm(c * 3.0 + s);
                float d = Fbm(c * 9.0 - s) ;
                float rr = r + (n - 0.5) * 0.55;
                float disc = 1.0 - smoothstep(0.35, 0.95, rr);
                float ring = smoothstep(0.25, 0.75, rr) * disc;
                float mark = lerp(disc, ring * 1.6, _Ring) * (0.65 + d * 0.6);
                float hot = pow(saturate(disc), 3.0) * smoothstep(0.58, 0.85, d + (1.0 - r) * 0.3);
                hot = lerp(hot, ring * d, _Ring);
                float a = saturate(mark * _BaseColor.a);
                float g = saturate(hot) * max(_GlowColor.r, max(_GlowColor.g, _GlowColor.b));
                float3 col = _BaseColor.rgb * a + _GlowColor.rgb * saturate(hot);
                float outA = saturate(a + g);
                return half4(col / max(outA, 1e-3), outA);
            }
            ENDHLSL
        }
    }
}
