// Yumuşak, dokusuz parçacık: parıltı/kor (eklemeli) ya da duman (alfa, gürültülü).
Shader "KulSunagi/EfektParcacik"
{
    Properties
    {
        [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Kaynak", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Hedef", Float) = 1
        _Intensity ("Parlaklık", Float) = 1.5
        _Noise ("Duman gürültüsü", Range(0, 1)) = 0
        _Falloff ("Kenar sertliği", Float) = 1.6
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend [_Src] [_Dst]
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
                float _Src, _Dst, _Intensity, _Noise, _Falloff;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float2 seed : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                o.seed = v.positionOS.xz * 0.37;   // dünya uzayı parçacık: her parçacık farklı gürültü
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 c = i.uv * 2.0 - 1.0;
                float r = length(c);
                float n = Fbm(c * 1.8 + i.seed + _Time.y * 0.15);
                r += (n - 0.5) * _Noise * 0.8;
                float a = pow(saturate(1.0 - r), _Falloff) * i.color.a;
                a *= lerp(1.0, 0.55 + n * 0.9, _Noise);
                // Eklemelide alfa çarpılmış renk, alfa harmanında düz renk + alfa
                float3 col = i.color.rgb * _Intensity;
                return (_Dst == 1) ? half4(col * a, 0) : half4(col, saturate(a));
            }
            ENDHLSL
        }
    }
}
