// Alev shader'larının ortak gürültü ve renk fonksiyonları (dokusuz, tamamen hesapla).
#ifndef KULSUNAGI_ALEV_ORTAK
#define KULSUNAGI_ALEV_ORTAK

float Hash21(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float ValueNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(Hash21(i), Hash21(i + float2(1, 0)), u.x),
                lerp(Hash21(i + float2(0, 1)), Hash21(i + float2(1, 1)), u.x), u.y);
}

float Fbm(float2 p)
{
    float s = 0.0, a = 0.5;
    [unroll] for (int k = 0; k < 4; k++)
    {
        s += a * ValueNoise(p);
        p = p * 2.03 + 17.1;
        a *= 0.5;
    }
    return s;
}

// Sıcaklık (0-1) → renk: koyu kırmızı kor → turuncu → sarı → beyazımsı çekirdek
float3 FireRamp(float heat)
{
    float3 c = lerp(float3(0.30, 0.02, 0.0), float3(1.0, 0.22, 0.02), smoothstep(0.05, 0.4, heat));
    c = lerp(c, float3(1.0, 0.6, 0.15), smoothstep(0.4, 0.72, heat));
    c = lerp(c, float3(1.0, 0.93, 0.68), smoothstep(0.82, 1.0, heat));
    return c;
}

#endif
