// Alev İzi zemini: yerde akan, kenarları yırtık, titreyen kor yanığı.
// Şerit (LineRenderer) üstünde çalışır: uv.y = şeridin enine konumu, köşe rengi alfası = kuyruk sönmesi.
// Gürültü dünya koordinatından alınır; şerit uzayıp kısalırken desen kaymaz, yalnız alev akar.
Shader "KulSunagi/AlevZemin"
{
    Properties
    {
        _Intensity ("Parlaklık", Float) = 1.9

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

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; float3 positionWS : TEXCOORD1; };

            float _Intensity;

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float2 p = i.positionWS.xz;
                // Alan bükme: büyük ölçekli akış, üstüne yanan ayrıntı
                float2 w = float2(Fbm(p * 0.35 + float2(0.0, t * 0.22)), Fbm(p * 0.35 + float2(5.2, -t * 0.18)));
                float n = Fbm(p * 0.9 + w * 2.2 + float2(t * 0.12, -t * 0.38));
                float fine = ValueNoise(p * 5.5 + float2(t * 0.4, -t * 2.6));

                float across = 1.0 - abs(i.uv.y * 2.0 - 1.0);   // ortada 1, kenarda 0
                float life = i.color.a;                         // kuyrukta 0'a iner
                // Kenar gürültüyle yırtılır: düz çizgi yerine dalgalı, yer yer içeri giren sınır
                float edge = smoothstep(0.0, 0.6, across + (n - 0.5) * 0.7);
                // Kor çatlakları: gürültünün yüksek yerleri parlar, arası koyu kızıl kalır
                float cracks = pow(saturate(n * 1.25), 2.2);
                float heat = edge * (0.12 + 0.85 * cracks) + (fine - 0.5) * 0.22 * edge;
                // Sönen kısımda delikler açılır; yeni yanan kısım dolu
                heat *= smoothstep(0.2, 0.5, n + life * 0.55 - 0.25);
                heat = saturate(heat * (0.35 + 0.65 * life));

                float flick = 0.85 + 0.15 * sin(t * 11.0 + p.x * 2.7 + p.y * 1.9 + n * 6.0);
                return half4(FireRamp(heat) * heat * _Intensity * flick, 1.0);
            }
            ENDHLSL
        }
    }
}
