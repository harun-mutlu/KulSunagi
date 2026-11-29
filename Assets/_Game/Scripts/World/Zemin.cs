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
        public const float OynanisYaricapi = 220f;
        /// <summary>Arazinin yarım kenarı (m): Terrain (-280..280).</summary>
        public const float HaritaYarisi = 280f;
        /// <summary>Başlangıç meydanı: düz ve boş.</summary>
        public const float MeydanYaricapi = 16f;
        public const float AzamiYukseklik = 80f;

        // Arazi tabanı: uzun dalgalı bayırlar + orta tümsekler + ince dalgalanma
        const float A1 = 9f, F1 = 1f / 140f, Am = 4f, Fm = 1f / 55f, A2 = 1.2f, F2 = 1f / 22f;
        const float MeydanGecis = 70f;              // meydan → tepeler geçiş genişliği (m)
        const float DagBas = OynanisYaricapi - 6f, DagGenislik = 36f, DagTaban = 30f, DagDeg = 22f;
        const float O1 = 137.1f, O2 = 59.3f, O3 = 211.7f, O4 = 18.9f, O5 = 91.4f;

        public static float Yukseklik(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            if (r <= MeydanYaricapi) return 0f; // meydan düz: gürültü hesaplamaya gerek yok
            float tepe = A1 * Mathf.PerlinNoise(x * F1 + O1, z * F1 + O2)
                       + Am * Mathf.PerlinNoise(x * Fm + O4, z * Fm + O5)
                       + A2 * Mathf.PerlinNoise(x * F2 + O3, z * F2 + O4);
            tepe *= Smooth(MeydanYaricapi, MeydanYaricapi + MeydanGecis, r);
            if (r > 22f) tepe += TepeKatkisi(x, z);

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

        // ---------- tepeler ----------

        /// <summary>Tepe yolunun bir parçası: uçurumun dibinden tepeye sarılan kaya yolu.</summary>
        public readonly struct Rampa
        {
            /// <summary>Yolun tepeye vardığı açı (rad), yolun açı uzunluğu (rad), yön (+1: açı arttıkça yükselir), genişlik (m).</summary>
            public readonly float bit, uz, yon, gen;
            public Rampa(float bit, float uz, float yon, float gen = RampaGen) { this.bit = bit; this.uz = uz; this.yon = yon; this.gen = gen; }
        }

        /// <summary>
        /// Uçurumlu tepe: kenarı gürültülü daire; kenar <see cref="UcurumGen"/> m içinde yükselir (atlanır),
        /// varsa yamaç yönünde <see cref="YamacGen"/> m'lik yumuşak bayır (yürünür). taban &gt; 0 ise alttaki tepenin üst katıdır.
        /// </summary>
        public readonly struct Tepe
        {
            public readonly float x, z, r, h, taban, yamac, yg;
            public readonly Rampa[] rampalar;
            public bool YamacVar => !float.IsNaN(yamac);
            public Tepe(float x, float z, float r, float h, float taban, float yamac, float yg, params Rampa[] rampalar)
            { this.x = x; this.z = z; this.r = r; this.h = h; this.taban = taban; this.yamac = yamac; this.yg = yg; this.rampalar = rampalar; }
            /// <summary>Tepenin etkilediği en uzak yarıçap (kenar gürültüsü + yamaç + yol).</summary>
            public float Etki => r * (1f + KenarGurultu) + Mathf.Max(YamacVar ? YamacGen : 0f, UcurumGen + RampaGen) + 1f;
        }

        public const float UcurumGen = 3f, RampaGen = 6f, YamacGen = 48f, KenarGurultu = 0.18f;
        const float Yok = float.NaN;

        /// <summary>8 tepe (Kara Tepe iki katlı). Sıra: sunak sırası; üst kat kendi tepesinin sunağını taşır.</summary>
        public static readonly Tepe[] Tepeler =
        {
            new Tepe(-70f, -40f, 30f, 20f, 0f, 2.2f, 0.75f),                                          // Kara Tepe
            new Tepe(-74f, -44f, 13f, 13f, 20f, Yok, 0f, new Rampa(3.6f, 2.6f, -1f, 4f)),            //  üst katı (sarmal yol)
            new Tepe(85f, -85f, 40f, 16f, 0f, 3.9f, 0.9f, new Rampa(0.9f, 1.3f, -1f)),               // Geniş Yayla
            new Tepe(110f, 70f, 22f, 28f, 0f, Yok, 0f, new Rampa(3.9f, 2.8f, -1f)),                  // Kül Kulesi (yalnız sarmal yol)
            new Tepe(-30f, 125f, 36f, 15f, 0f, 4.6f, 1.0f),                                          // Kuzey tepesi
            new Tepe(-150f, 60f, 28f, 24f, 0f, 5.9f, 0.6f, new Rampa(2.0f, 1.6f, 1f)),               // Batı tepesi
            new Tepe(20f, -150f, 30f, 18f, 0f, 1.3f, 0.8f),                                          // Güney tepesi
            new Tepe(165f, -10f, 20f, 12f, 0f, 3.1f, 0.9f),                                          // Doğu tepesi
            new Tepe(-120f, -130f, 24f, 10f, 0f, 0.8f, 1.3f),                                        // Güneybatı sırtı
        };

        static float KenarR(in Tepe t, float ca, float sa)
            => t.r * (1f + KenarGurultu * 2f * (Mathf.PerlinNoise(ca * 1.7f + t.x * 0.01f + O3 + 50f, sa * 1.7f + t.z * 0.01f + O1 + 50f) - 0.5f));

        /// <summary>Tepenin a açısındaki (rad) gürültülü uçurum kenarı yarıçapı.</summary>
        public static float KenarYaricapi(int tepe, float a) => KenarR(Tepeler[tepe], Mathf.Cos(a), Mathf.Sin(a));

        static float AciFark(float a, float b)
        {
            float d = a - b;
            while (d > Mathf.PI) d -= 2f * Mathf.PI;
            while (d < -Mathf.PI) d += 2f * Mathf.PI;
            return d;
        }

        /// <summary>Tepelerin araziye eklediği yükseklik (en yükseği).</summary>
        static float TepeKatkisi(float x, float z)
        {
            float P = 0f;
            for (int i = 0; i < Tepeler.Length; i++)
            {
                ref readonly var t = ref Tepeler[i];
                float dx = x - t.x, dz = z - t.z;
                float r2 = dx * dx + dz * dz, etki = t.Etki;
                if (r2 > etki * etki) continue;
                float r = Mathf.Sqrt(r2), inv = 1f / Mathf.Max(r, 1e-3f);
                float ca = dx * inv, sa = dz * inv;
                float a = Mathf.Atan2(dz, dx);
                float R = KenarR(t, ca, sa);
                float gf = t.YamacVar ? Smooth(t.yg, t.yg * 0.35f, Mathf.Abs(AciFark(a, t.yamac))) : 0f;
                float w = UcurumGen + (YamacGen - UcurumGen) * gf;
                float e = Mathf.Clamp01(1f - (r - R) / w);
                e = e * e * (3f - 2f * e) * (1f - gf) + e * gf;
                // Düzlük pürüzü; rampa da aynısını taşır ki yol düzlüğe basamaksız bağlansın.
                float u = 1.6f * (Mathf.PerlinNoise(x * 0.06f + O2, z * 0.06f + O4) - 0.5f);
                float ust = u * Smooth(0.9f, 1f, e);
                float p = t.taban > 0f ? (e > 0f ? t.taban + t.h * e + ust : 0f) : t.h * e + ust;
                var rs = t.rampalar;
                if (rs != null)
                    for (int k = 0; k < rs.Length; k++)
                    {
                        var rp = rs[k];
                        if (r < R - 0.5f || r > R + UcurumGen + rp.gen) continue;
                        float d = rp.yon > 0f ? AciFark(a, rp.bit - rp.uz) : AciFark(rp.bit + rp.uz, a);
                        if (d < 0f) continue;
                        float s = d / rp.uz;
                        if (s > 1.08f) continue;
                        s = Mathf.Min(1f, s);
                        // Üst kat yolu alt katın düzlüğünden başlar (giriş sönümü yok); yerdeki yol sıfırdan yükselir.
                        float giris = t.taban > 0f ? 1f : Smooth(-0.02f, 0.04f, s);
                        float kenar = Smooth(R + UcurumGen + rp.gen, R + UcurumGen + rp.gen - 1.2f, r) * giris;
                        float hr = (t.taban + t.h * s + u * (t.taban > 0f ? 1f : Smooth(0.75f, 1f, s))) * kenar;
                        if (hr > p) p = hr;
                    }
                if (p > P) P = p;
            }
            return P;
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

        public const int SunakSayisi = 8;

        /// <summary>
        /// Sunak yerleri (XZ): her tepenin en üst düzlüğünün ortası (Kara Tepe'de üst kat). Tepeler sabit olduğundan tohumdan bağımsız.
        /// </summary>
        public static Vector2[] SunakYerleri(int seed)
        {
            var p = new Vector2[SunakSayisi];
            int n = 0;
            for (int i = 0; i < Tepeler.Length; i++)
            {
                var t = Tepeler[i];
                bool ustKatiVar = i + 1 < Tepeler.Length && Tepeler[i + 1].taban > 0f;
                if (ustKatiVar) continue;   // sunak üst katta
                p[n++] = new Vector2(t.x, t.z);
            }
            return p;
        }

        public const int MiknatisSayisi = 3;

        /// <summary>
        /// Mıknatıs sunaklarının yerleri (XZ): üç yöne yayılmış, tepelerin etkisi dışında düz zeminde, öbür sunaklardan uzak.
        /// Arama sabit adımlarla yapılır, rastgelelik yok: dünya kurucu her seferinde aynı yeri bulur.
        /// </summary>
        public static Vector2[] MiknatisYerleri()
        {
            var sunak = SunakYerleri(0);
            var aday = new System.Collections.Generic.List<Vector2>();
            for (float x = -OynanisYaricapi; x <= OynanisYaricapi; x += 6f)
                for (float z = -OynanisYaricapi; z <= OynanisYaricapi; z += 6f)
                {
                    var q = new Vector2(x, z);
                    float d = q.magnitude;
                    if (d < 50f || d > OynanisYaricapi - 25f || Egim(x, z) > 6f || !TepeDisinda(q, 8f)) continue;
                    bool uzak = true;
                    for (int i = 0; uzak && i < sunak.Length; i++) uzak = (q - sunak[i]).magnitude > 40f;
                    if (uzak) aday.Add(q);
                }
            // En uzak nokta seçimi: her yeni sunak, öbür sunaklara (tepe sunakları + seçilenler) en uzak aday
            var secilen = new System.Collections.Generic.List<Vector2>();
            for (int k = 0; k < MiknatisSayisi && aday.Count > 0; k++)
            {
                Vector2 eniyi = aday[0]; float enUzak = -1f;
                foreach (var q in aday)
                {
                    float m = float.MaxValue;
                    foreach (var s in sunak) m = Mathf.Min(m, (q - s).magnitude);
                    foreach (var s in secilen) m = Mathf.Min(m, (q - s).magnitude);
                    // Merkeze yakın olanı biraz öne al: haritanın en ucuna gitmek zorunda kalınmasın
                    m -= q.magnitude * 0.15f;
                    if (m > enUzak) { enUzak = m; eniyi = q; }
                }
                secilen.Add(eniyi);
            }
            return secilen.ToArray();
        }

        /// <summary>Nokta ve çevresi (pay m) tepelerin etkisi dışında, düz arazide mi.</summary>
        public static bool TepeDisinda(Vector2 q, float pay)
        {
            if (TepeKatkisi(q.x, q.y) > 0f) return false;
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI * 0.25f;
                if (TepeKatkisi(q.x + Mathf.Cos(a) * pay, q.y + Mathf.Sin(a) * pay) > 0f) return false;
            }
            return true;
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
