// Silah izleri ve ışınlar için eklemeli, gürültülü, kenarı yumuşak iz.
// TrailRenderer/LineRenderer: uv.x boyuna (0 baş, 1 kuyruk; Stretch doku modu), uv.y enine.
Shader "KulSunagi/EfektIz"
{
    Properties
    {
        _Intensity ("Parlaklık", Float) = 2.0
        _Core ("Çekirdek rengi", Color) = (1, 1, 1, 1)
        _Streak ("Çizgi gürültüsü", Range(0, 1)) = 0.6
        _Scroll ("Kayma hızı", Float) = 3.0
        _Tile ("Boyuna sıklık", Float) = 6.0
        _TailFade ("Kuyruk sönmesi", Range(0, 1)) = 1.0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "AlevOrtak.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Intensity;
                float4 _Core;
                float _Streak;
                float _Scroll;
                float _Tile;
                float _TailFade;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float across = abs(i.uv.y * 2.0 - 1.0);          // 0 merkez, 1 kenar
                float t = _Time.y * _Scroll;
                float n = Fbm(float2(i.uv.x * _Tile - t, i.uv.y * 3.0));
                float edge = 1.0 - smoothstep(0.25 + n * 0.35, 1.0, across);
                float tail = lerp(1.0, saturate(1.0 - i.uv.x), _TailFade);
                float core = pow(saturate(1.0 - across), 6.0) * tail;
                float streak = lerp(1.0, 0.45 + n * 1.1, _Streak);
                float a = i.color.a * edge * streak * tail;
                float3 col = i.color.rgb * a + _Core.rgb * core * i.color.a * 0.8;
                return half4(col * _Intensity, 0);
            }
            ENDHLSL
        }
    }
}
