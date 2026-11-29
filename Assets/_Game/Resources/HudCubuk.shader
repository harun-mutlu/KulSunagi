// HUD çubuğu (can / tecrübe): metal çerçeve, koyu oluk, akışkan dolgu, gecikme izi, parlak uç.
// Tek Image çizer; _Fill ve _Lag C# tarafından her kare verilir.
Shader "KulSunagi/HudCubuk"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Renk", Color) = (1, 1, 1, 1)
        _FillColor ("Dolgu", Color) = (0.9, 0.22, 0.2, 1)
        _LagColor ("Gecikme", Color) = (1, 0.85, 0.7, 0.9)
        _FrameColor ("Çerçeve", Color) = (0.62, 0.58, 0.52, 1)
        _Size ("Boyut (px)", Vector) = (360, 30, 0, 0)
        _Radius ("Köşe (px)", Float) = 8
        _Border ("Çerçeve kalınlığı (px)", Float) = 3
        _Fill ("Doluluk", Range(0, 1)) = 1
        _Lag ("Gecikme", Range(0, 1)) = 1
        _Low ("Az kalınca nabız eşiği", Range(0, 1)) = 0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float4 world : TEXCOORD1; };

            fixed4 _Color, _FillColor, _LagColor, _FrameColor;
            float4 _Size, _ClipRect;
            float _Radius, _Border, _Fill, _Lag, _Low;

            float H21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float VN(float2 p)
            {
                float2 i = floor(p), f = frac(p), u = f * f * (3 - 2 * f);
                return lerp(lerp(H21(i), H21(i + float2(1, 0)), u.x), lerp(H21(i + float2(0, 1)), H21(i + float2(1, 1)), u.x), u.y);
            }

            float Cov(float d) { float w = max(fwidth(d), 1e-4); return saturate(d / w + 0.5); }

            float EdgeDist(float2 p, float2 hs, float r)
            {
                float2 q = abs(p) - (hs - r);
                return -(length(max(q, 0)) + min(max(q.x, q.y), 0) - r);
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.world = v.vertex;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 sz = _Size.xy;
                float2 hs = sz * 0.5;
                float2 p = (i.uv - 0.5) * sz;
                float r = min(_Radius, hs.y);
                float d = EdgeDist(p, hs, r);                 // dış kenardan içeri px
                float t = _Time.y;

                float outer = Cov(d);
                float innerD = d - _Border;                   // oluk kenarından içeri px
                float inner = Cov(innerD);

                // Çerçeve: üstten ışık alan metal, ortada sırt
                float ridge = 1 - abs(d - _Border * 0.5) / max(_Border * 0.5, 0.5);
                float3 frame = _FrameColor.rgb * lerp(0.35, 1.15, saturate(ridge)) * lerp(0.75, 1.1, i.uv.y);

                // Oluk: koyu, üstte iç gölge
                float3 col = float3(0.03, 0.025, 0.035) + 0.03 * (1 - i.uv.y);

                // İç alanda x konumu (0-1)
                float innerW = sz.x - _Border * 2;
                float x = saturate((p.x + hs.x - _Border) / innerW);
                float edgeAA = 1.5 / innerW;

                // Gecikme izi
                float lagM = Cov((_Lag - x) * innerW);
                col = lerp(col, _LagColor.rgb, lagM * _LagColor.a);

                // Dolgu: dikey degrade + akışkan gürültü + üstte parlak şerit
                float fillM = Cov((_Fill - x) * innerW);
                float yv = saturate((p.y + hs.y - _Border) / max(sz.y - _Border * 2, 1));
                float n = VN(float2(p.x * 0.05 - t * 1.2, p.y * 0.12 + t * 0.3)) * 0.6 + VN(float2(p.x * 0.11 + t * 0.7, p.y * 0.2)) * 0.4;
                float3 fc = _FillColor.rgb * lerp(0.55, 1.05, yv) * (0.88 + n * 0.24);
                fc += _FillColor.rgb * 0.5 * smoothstep(0.62, 0.8, yv) * (1 - smoothstep(0.85, 1.0, yv));
                // Uçta parlak çizgi
                float tipPx = (_Fill - x) * innerW;
                fc += lerp(_FillColor.rgb, 1, 0.6) * exp(-max(tipPx, 0) / 3.0) * step(0.001, _Fill) * 0.8;
                // Az kalınca nabız
                float low = step(_Fill, _Low) * (0.5 + 0.5 * sin(t * 7.0));
                fc *= 1 + low * 0.45;
                col = lerp(col, fc, fillM);

                // Oluğun üst kenarında ince iç gölge
                col *= lerp(0.55, 1, saturate(innerD / 3.0));

                float3 c = lerp(frame, col, inner);
                float4 outc = float4(c, outer * lerp(1, 0.92, inner));
                outc *= i.color;
                #ifdef UNITY_UI_CLIP_RECT
                outc.a *= UnityGet2DClipping(i.world.xy, _ClipRect);
                #endif
                return outc;
            }
            ENDCG
        }
    }
}
