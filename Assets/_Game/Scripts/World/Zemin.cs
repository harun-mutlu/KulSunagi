using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Arazinin tek yükseklik kaynağı. Saf ve belirlenimci: editördeki Terrain bu fonksiyondan örneklenir,
    /// çalışma anında düşmanlar, kristaller, efektler yüksekliği buradan alır. Oyun mantığı XZ düzlemindedir;
    /// yalnız "yerdeki konum" anlamındaki noktalar <see cref="Yere"/> ile y alır.
    /// </summary>
    public static class Zemin
    {
        /// <summary>Oynanabilir dairenin yarıçapı (m); dışı dağ halkası.</summary>
        public const float OynanisYaricapi = 150f;
        /// <summary>Arazinin yarım kenarı (m): Terrain (-200..200).</summary>
        public const float HaritaYarisi = 200f;
        /// <summary>Başlangıç meydanı: düz ve boş.</summary>
        public const float MeydanYaricapi = 16f;
        public const float AzamiYukseklik = 60f;

        // Tepeler: iki katman gürültü
        // Tepeler: uzun dalgalı büyük tepeler + orta bayırlar + ince dalgalanma
        const float A1 = 10f, F1 = 1f / 120f, Am = 3f, Fm = 1f / 48f, A2 = 0.9f, F2 = 1f / 22f;
        const float MeydanGecis = 70f;              // meydan → tepeler geçiş genişliği (m)
        const float DagBas = OynanisYaricapi - 6f, DagGenislik = 36f, DagTaban = 30f, DagDeg = 22f;
        const float O1 = 137.1f, O2 = 59.3f, O3 = 211.7f, O4 = 18.9f, O5 = 91.4f;

        public static float Yukseklik(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            float tepe = A1 * Mathf.PerlinNoise(x * F1 + O1, z * F1 + O2)
                       + Am * Mathf.PerlinNoise(x * Fm + O4, z * Fm + O5)
                       + A2 * Mathf.PerlinNoise(x * F2 + O3, z * F2 + O4);
            tepe *= Smooth(MeydanYaricapi, MeydanYaricapi + MeydanGecis, r);

            float m = Smooth(DagBas, DagBas + DagGenislik, r);
            float dag = 0f;
            if (m > 0f)
            {
                // Açıya bağlı değişkenlik: çember üstünde örneklenir, dikiş olmaz
                float ca = x / Mathf.Max(r, 1e-3f), sa = z / Mathf.Max(r, 1e-3f);
                float zirve = Mathf.PerlinNoise(ca * 5f + O5, sa * 5f + O5) * 0.6f + Mathf.PerlinNoise(x * 0.035f + O2, z * 0.035f + O3) * 0.4f;
                // Sırtlar: keskin tepeli gürültü (1 - |2n - 1|), zirve ve vadiler oluşturur
                float sirt = 1f - Mathf.Abs(2f * Mathf.PerlinNoise(x * 0.022f + O1, z * 0.022f + O4) - 1f);
                dag = m * m * (DagTaban + DagDeg * zirve) + m * sirt * sirt * 12f;
            }
            return Mathf.Clamp(tepe + dag, 0f, AzamiYukseklik);
        }

        // ---------- doku katmanları ----------
        /// <summary>Arazi doku katmanları: 0 toprak/kül, 1 çakıl, 2 kaya, 3 yosun.</summary>
        public const int KatmanSayisi = 4, ToprakKatmani = 0, CakilKatmani = 1, KayaKatmani = 2, YosunKatmani = 3;

        /// <summary>
        /// Katman ağırlıkları (toplam 1): dik yamaç (yaklaşık 28° üstü) ve dağ halkası kaya; orta eğim ve dağ eteği çakıl;
        /// düz ve alçak yerlerde gürültüyle yosun lekeleri; kalan toprak.
        /// </summary>
        public static void Agirliklar(float x, float z, float[] w)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            float egim = Egim(x, z);
            float h = Yukseklik(x, z);
            float n1 = Mathf.PerlinNoise(x * 0.045f + O3, z * 0.045f + O1);   // ~22 m lekeler
            float n2 = Mathf.PerlinNoise(x * 0.11f + O2, z * 0.11f + O5);     // ~9 m ayrıntı

            float kaya = Mathf.Max(Smooth(22f, 30f, egim), Smooth(OynanisYaricapi + 8f, OynanisYaricapi + 30f, r) * 0.85f);
            float cakil = Mathf.Max(Smooth(10f, 20f, egim) * 0.7f, Smooth(OynanisYaricapi - 18f, OynanisYaricapi + 4f, r) * 0.8f)
                        + Smooth(0.62f, 0.78f, n2 * 0.6f + n1 * 0.4f) * 0.5f;
            float yosun = Smooth(0.5f, 0.78f, n1 * 0.75f + n2 * 0.25f) * (1f - Smooth(4f, 12f, egim)) * (1f - Smooth(9f, 14f, h)) * 0.7f;

            kaya = Mathf.Clamp01(kaya);
            cakil = Mathf.Clamp01(cakil) * (1f - kaya);
            yosun = Mathf.Clamp01(yosun) * (1f - kaya) * (1f - cakil);
            float toprak = Mathf.Max(0f, 1f - kaya - cakil - yosun);
            float sum = kaya + cakil + yosun + toprak;
            w[ToprakKatmani] = toprak / sum;
            w[CakilKatmani] = cakil / sum;
            w[KayaKatmani] = kaya / sum;
            w[YosunKatmani] = yosun / sum;
        }

        public const int SunakSayisi = 12;

        /// <summary>
        /// Sunak yerleri (XZ): 12 eşit dilim (±5° oynar), çift dilimler iç kuşakta (30–72 m), tekler dış kuşakta (82–128 m).
        /// Bu düzen her tohumda iki sunak arasını ≥20 m tutar (komşu dilim ≥27 m, aynı kuşak ≥25 m).
        /// </summary>
        public static Vector2[] SunakYerleri(int seed)
        {
            var rng = new System.Random(seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var p = new Vector2[SunakSayisi];
            float start = R(0f, 360f);
            for (int i = 0; i < SunakSayisi; i++)
            {
                float a = (start + i * 360f / SunakSayisi + R(-5f, 5f)) * Mathf.Deg2Rad;
                float d = i % 2 == 0 ? R(30f, 72f) : R(82f, 128f);
                p[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
            }
            return p;
        }

        /// <summary>Noktayı zemine indirir/kaldırır: (x, yükseklik + lift, z).</summary>
        public static Vector3 Yere(Vector3 p, float lift = 0f) => new Vector3(p.x, Yukseklik(p.x, p.z) + lift, p.z);

        /// <summary>Yerden <paramref name="h"/> yükseklikte (mermi, uçan efekt).</summary>
        public static Vector3 Ustunde(Vector3 p, float h) => Yere(p, h);

        /// <summary>
        /// Efekt noktası: oyun mantığı düz (y=0) kayıt tutar, efekt onu "yerden yükseklik" diye verir.
        /// Zeminin altında kalan nokta yerden göreli sayılıp yükseltilir; zaten yerde/üstündeki nokta değişmez.
        /// </summary>
        public static Vector3 EfektNoktasi(Vector3 p)
        {
            float g = Yukseklik(p.x, p.z);
            if (p.y < g + 0.02f) p.y += g;
            return p;
        }

        /// <summary>Yüzey normali (merkezi fark, 0.5 m).</summary>
        public static Vector3 Normal(float x, float z) => Normal(x, z, 0.5f);

        /// <summary>Yüzey normali, <paramref name="e"/> yarı aralıklı (geniş halkalar için ortalama eğim).</summary>
        public static Vector3 Normal(float x, float z, float e)
        {
            float dx = Yukseklik(x + e, z) - Yukseklik(x - e, z);
            float dz = Yukseklik(x, z + e) - Yukseklik(x, z - e);
            return new Vector3(-dx, 2f * e, -dz).normalized;
        }

        /// <summary>Eğim (derece).</summary>
        public static float Egim(float x, float z) => Vector3.Angle(Vector3.up, Normal(x, z));

        static float Smooth(float a, float b, float v)
        {
            float t = Mathf.Clamp01((v - a) / (b - a));
            return t * t * (3f - 2f * t);
        }
    }
}
