// Kart çerçevesi ve gövdesi (dokusuz, piksel ölçülü). Kenarlar fwidth ile ekran pikseline göre
// yumuşatılır: 1080p'de de 4K'da da tam bir piksel keskinliğinde kalır.
// _Mode 0: kalın eğimli metal çerçeve, köşe süsleri + taşlar, yan perçinler, üst mücevher, nadirliğe göre parıltı
// _Mode 1: gövde — dumanlı taş, ikon madalyonu, nadirlik kurdelesi, isim levhası
Shader "KulSunagi/KartCerceve"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Renk", Color) = (1, 1, 1, 1)
        _Tint ("Nadirlik rengi", Color) = (0.7, 0.75, 0.85, 1)
        _Size ("Boyut (px)", Vector) = (340, 470, 0, 0)
        _Tier ("Kademe 0-3", Float) = 0
        _Mode ("Mod", Float) = 0
        _Hover ("Üstünde", Float) = 0
        _Layout ("Kart düzeni (1) / düz levha (0)", Float) = 1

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

            fixed4 _Color, _Tint;
            float4 _Size, _ClipRect;
            float _Tier, _Mode, _Hover, _Layout;
            float _KartZaman;   // ölçeksiz zaman (kart ekranında oyun durur)

            float H21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float VN(float2 p)
            {
                float2 i = floor(p), f = frac(p), u = f * f * (3 - 2 * f);
                return lerp(lerp(H21(i), H21(i + float2(1, 0)), u.x), lerp(H21(i + float2(0, 1)), H21(i + float2(1, 1)), u.x), u.y);
            }
            float Fbm(float2 p) { float s = 0, a = 0.5; for (int k = 0; k < 4; k++) { s += a * VN(p); p = p * 2.03 + 17.1; a *= 0.5; } return s; }

            // İçeride pozitif uzaklık (px) → kaplama; geçiş tam bir ekran pikseli
            float Cov(float d) { float w = max(fwidth(d), 1e-4); return saturate(d / w + 0.5); }

            float EdgeDist(float2 p, float2 hs, float r)
            {
                float2 q = abs(p) - (hs - r);
                return -(length(max(q, 0)) + min(max(q.x, q.y), 0) - r);
            }

            // Metal: nadirlik rengine çalan sıcak gümüş; b = 0 koyu oyuk … 1 parlak sırt
            float3 Metal(float3 tint, float b)
            {
                float3 baseM = lerp(float3(0.4, 0.37, 0.33), tint, 0.42);
                return baseM * lerp(0.14, 1.12, saturate(b));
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

            // Taş/mücevher: elmas biçimli, yüzeyli, parlayan
            float4 Gem(float2 gp, float size, float3 tint, float glow)
            {
                float gd = abs(gp.x) * 0.85 + abs(gp.y);
                float inside = Cov(size - gd);
                float facet = saturate(0.5 + 0.35 * sign(gp.x) * sign(gp.y) + (gp.y / size) * 0.3);
                float3 c = lerp(tint * 0.45, lerp(tint, 1, 0.55) * (1.15 + glow), facet);
                float rim = Cov(gd - (size - 2.2));
                c = lerp(c, Metal(tint, 1.0), rim);
                c += float3(1, 1, 1) * 0.8 * Cov(2.0 - length(gp - float2(-size * 0.25, size * 0.3)));
                return float4(c, inside);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 hs = _Size.xy * 0.5;
                float2 p = (i.uv - 0.5) * _Size.xy;            // merkezden px
                float vert = i.uv.y;
                float t = _KartZaman;
                float3 tint = _Tint.rgb;
                float4 outc = 0;

                if (_Mode > 0.5)
                {
                    // ---- Gövde ----
                    float n = Fbm(p * 0.012 + float2(0, -t * 0.04));
                    float n2 = Fbm(p * 0.035 - float2(t * 0.02, 0));
                    float3 c = lerp(float3(0.035, 0.04, 0.055), tint * 0.12, n * n * 1.2 * (0.25 + vert * 0.85));
                    c += tint * 0.022 * n2;
                    float ed = EdgeDist(p, hs, 16);
                    c *= lerp(0.55, 1.0, saturate(ed / 60.0));

                    if (_Layout > 0.5)
                    {
                        // İkon madalyonu: metal halka + nadirlik renginde parlayan iç disk
                        float2 mc = p - float2(0, hs.y - 160);
                        float mr = length(mc);
                        const float rOut = 98, rIn = 89;
                        float disc = Cov(rIn - mr);
                        float3 discC = lerp(float3(0.02, 0.02, 0.03), tint * (0.42 + 0.1 * _Tier), pow(saturate(1 - mr / rIn), 1.4));
                        discC += tint * 0.06 * VN(mc * 0.06 + t * 0.3);
                        c = lerp(c, discC, disc);
                        float ring = Cov(rOut - mr) * Cov(mr - rIn);
                        float rb = 1 - abs(mr - (rIn + rOut) * 0.5) / ((rOut - rIn) * 0.5);
                        float3 ringC = Metal(tint, rb * lerp(0.85, 1.15, vert));
                        // Halka üstünde oyma çentikler; kademe 2+ yavaşça döner ve parlar
                        float ang = atan2(mc.y, mc.x);
                        float ticks = Cov(0.35 - abs(frac(ang / 6.2831853 * 24 + t * 0.05 * step(1.5, _Tier)) - 0.5)) * Cov(2.5 - abs(mr - (rIn + rOut) * 0.5));
                        ringC = lerp(ringC, _Tier > 1.5 ? lerp(tint, 1, 0.5) * 1.4 : ringC * 0.45, ticks);
                        c = lerp(c, ringC, ring);
                        // Halkanın dışında ince gölge
                        c *= lerp(0.55, 1, saturate((mr - rOut) / 6.0) + Cov(rOut - mr));

                        // Nadirlik kurdelesi (kırlangıç kuyruklu)
                        float2 rp = p - float2(0, hs.y - 31);
                        float ribD = min(15 - abs(rp.y), 118 + abs(rp.y) * 0.9 - abs(rp.x));
                        float rib = Cov(ribD);
                        float3 ribC = tint * 0.2 + 0.015;
                        ribC = lerp(ribC, lerp(tint, 1, 0.25) * 0.85, Cov(1.4 - abs(abs(rp.y) - 12.6)));
                        c = lerp(c, ribC, rib);

                        // İsim levhası
                        float2 tp = p - float2(0, hs.y - 300);
                        float plD = min(24 - abs(tp.y), hs.x - 20 - abs(tp.x) - abs(tp.y) * 0.6);
                        float pl = Cov(plD);
                        float3 plC = float3(0.015, 0.015, 0.02) + tint * 0.05;
                        plC = lerp(plC, Metal(tint, 0.9), Cov(1.3 - abs(abs(tp.y) - 22.3)));
                        // Uçlarda küçük elmaslar
                        float2 dp = float2(abs(tp.x) - (hs.x - 34), tp.y);
                        plC = lerp(plC, Metal(tint, 1.1), Cov(5 - (abs(dp.x) + abs(dp.y))));
                        c = lerp(c, plC, pl);
                    }
                    outc = float4(c, 0.95 * Cov(ed));
                }
                else
                {
                    // ---- Çerçeve ----
                    float d = EdgeDist(p, hs, 16);            // dış kenardan içeri px
                    const float BW = 12;
                    float band = Cov(d) * Cov(BW - d);

                    // Eğim profili: koyu dış kenar → parlak eğim → orta metal → oluk → parlak iç dudak
                    float prof = 0.15;
                    prof = lerp(prof, 1.1, Cov(d - 1.5));
                    prof = lerp(prof, 0.62, Cov(d - 4.0));
                    prof = lerp(prof, 0.1, Cov(d - 9.0));
                    prof = lerp(prof, 0.95, Cov(d - 10.5));
                    // Orta metalde tırtıl deseni
                    float knurl = Cov(0.25 - abs(frac((p.x + p.y) * 0.09) - 0.5)) * Cov(d - 4.5) * Cov(8.5 - d);
                    prof *= 1 - knurl * 0.25;
                    prof *= lerp(0.8, 1.15, vert);
                    float3 c = Metal(tint, prof);
                    float a = band;

                    // Köşe süsleri: kenar boyunca uzanıp sivrilen kalın kollar
                    float2 q = hs - abs(p);                   // köşeye göre içeri uzaklıklar (x: yan kenardan, y: üst/alt kenardan)
                    float w1 = lerp(24, BW, saturate((q.x - 30) / 30));   // üst/alt kenar kolu
                    float w2 = lerp(24, BW, saturate((q.y - 30) / 30));   // yan kenar kolu
                    float arm1 = w1 - q.y, arm2 = w2 - q.x;
                    float br = max(arm1, arm2);
                    float bracket = Cov(br) * Cov(d + 0.5);
                    float bb = saturate(br / 5.0);
                    float3 brC = Metal(tint, lerp(0.35, 1.25, bb) * lerp(0.85, 1.15, vert));
                    brC *= 1 - 0.5 * Cov(1.2 - abs(br - 3.0)); // iç kenarda oyuk çizgi
                    c = lerp(c, brC, bracket); a = max(a, bracket);

                    // Köşe taşları
                    float4 cg = Gem(abs(p) - (hs - 15), 8 + _Tier, tint, 0.2 + 0.3 * step(0.5, _Tier) * (0.6 + 0.4 * sin(t * 2 + p.x * 0.01)));
                    c = lerp(c, cg.rgb, cg.a); a = max(a, cg.a);

                    // Yan perçinler
                    float2 sp = float2(abs(p.x) - (hs.x - 6), p.y);
                    float stud = Cov(7 - (abs(sp.x) + abs(sp.y)));
                    c = lerp(c, Metal(tint, 1.2 - (abs(sp.x) + abs(sp.y)) / 9.0), stud); a = max(a, stud);

                    // Üst mücevher + hâle (nadirlikle büyür)
                    float2 gp = p - float2(0, hs.y - 5);
                    float gs = 13 + _Tier * 3;
                    float4 tg = Gem(gp, gs, tint, 0.15 * _Tier + 0.1 * sin(t * 3));
                    float halo = exp(-length(gp) / (10 + _Tier * 7)) * step(0.5, _Tier) * (0.35 + 0.15 * sin(t * 3)) * (1 - tg.a);
                    c = lerp(c, lerp(tint, 1, 0.3), saturate(halo / max(a + halo, 1e-3))); a = max(a, halo);
                    c = lerp(c, tg.rgb, tg.a); a = max(a, tg.a);
                    // Alt mücevher (küçük)
                    float4 bg = Gem(p - float2(0, -hs.y + 4), 9, tint, 0.1);
                    c = lerp(c, bg.rgb, bg.a); a = max(a, bg.a);

                    // Kademe 2+: kenarda dolaşan parıltı
                    float ang = atan2(p.y / hs.y, p.x / hs.x) / 6.2831853 + 0.5;
                    if (_Tier > 1.5)
                    {
                        float swp = frac(ang - t * 0.22);
                        float sweep = exp(-pow((swp - 0.5) * 18.0, 2)) + exp(-pow((frac(swp + 0.5) - 0.5) * 18.0, 2)) * step(2.5, _Tier);
                        c += lerp(tint, 1, 0.6) * sweep * max(band, bracket) * 1.1;
                    }
                    // Kademe 3: kıvılcımlar + içe sızan ışık
                    if (_Tier > 2.5)
                    {
                        float cell = floor(ang * 90.0);
                        float h = H21(float2(cell, floor(t * 3.0 + cell * 0.37)));
                        c += float3(1, 0.95, 0.75) * step(0.86, h) * band * (0.6 + 0.4 * sin(t * 20 + cell)) * 1.5;
                        float fringe = exp(-max(d - BW, 0) / 6.0) * Cov(d - BW) * 0.4;
                        c = lerp(c, tint * 1.3, saturate(fringe / max(a + fringe, 1e-3)));
                        a = max(a, fringe);
                    }
                    c *= 1 + _Hover * 0.25;
                    outc = float4(c, a);
                }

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
