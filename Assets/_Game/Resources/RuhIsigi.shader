// Kayıp ruh: içten parlayan, kenarları titreyen turkuaz ışık küresi (eklemeli, dokusuz).
// Merkez beyaza yakın ve parlak, kenara doğru turkuaza dönüp söner; kenar gürültüyle kıpırdar.
Shader "KulSunagi/RuhIsigi"
{
    Properties
    {
        _Color ("Renk", Color) = (0.35, 0.95, 1, 1)
        _Intensity ("Parlaklık", Float) = 1.0
        _Fade ("Solma", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend One One
        ZWrite Off
        Cull Back

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "AlevOrtak.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 viewWS : TEXCOORD1; };

            float4 _Color;
            float _Intensity, _Fade;

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(p);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.viewWS = GetWorldSpaceViewDir(p);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float3 n = normalize(i.normalWS);
                float ndv = saturate(dot(n, normalize(i.viewWS)));
                // Ekrandaki yönüne göre gürültü: kenar dili dili kıpırdar, dikiş yok
                float2 vn = mul((float3x3)UNITY_MATRIX_V, n).xy;
                float2 d = vn / max(length(vn), 1e-3);
                float k = Fbm(d * 1.7 + float2(t * 0.9, -t * 1.2));
                float edge = smoothstep(0.02 + (k - 0.5) * 0.45, 0.75, ndv);
                float core = pow(ndv, 7.0);
                float pulse = 0.9 + 0.1 * sin(t * 5.0);
                float3 col = _Color.rgb * edge * edge + float3(0.6, 1.0, 1.0) * core * 0.25;
                return half4(col * _Intensity * _Fade * pulse, 1.0);
            }
            ENDHLSL
        }
    }
}
