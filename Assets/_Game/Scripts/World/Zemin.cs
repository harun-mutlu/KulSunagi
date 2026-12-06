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
        /// <summary>Etkin haritanın elle yerleştirilen yapısı (platolar, dere, sunaklar).</summary>
        public static HaritaVerisi Harita = HaritaVerisi.KulluOrman;

        // Arka plan iş parçacığı başka bir haritayı hesaplarken onu kullanır (harita geçişi için ön hesap); genel harita değişmez.
        [System.ThreadStatic] static HaritaVerisi yerel;
        static HaritaVerisi Aktif => yerel ?? Harita;

        /// <summary>f'yi bu iş parçacığında h haritası etkinmiş gibi çalıştırır (yükseklik, lav, platolar).</summary>
        public static void Haritada(HaritaVerisi h, System.Action f)
        {
            var e = yerel; yerel = h;
            try { f(); } finally { yerel = e; }
        }

        /// <summary>Oynanabilir dairenin yarıçapı (m); dışı orman ve dağ halkası.</summary>
        public const float OynanisYaricapi = 310f;
        /// <summary>Arazinin yarım kenarı (m): Terrain (-370..370).</summary>
        public const float HaritaYarisi = 370f;
        /// <summary>Başlangıç meydanı: düz ve boş.</summary>
        public const float MeydanYaricapi = 16f;
        public const float AzamiYukseklik = 80f;
        /// <summary>Plato kenarındaki uçurumun yatay genişliği (m): atlanarak inilir, çıkılmaz.</summary>
        public const float UcurumGen = 3f;
        public const float KenarGurultu = 0.05f;

        /// <summary>Oyuncunun koşuya ve her bölgeye başladığı nokta (XZ).</summary>
        public static Vector2 Baslangic => Aktif.baslangic;
        public static Vector3 BaslangicNoktasi => Yere(new Vector3(Aktif.baslangic.x, 0f, Aktif.baslangic.y));

        // Arazi tabanı: hafif dalgalı açık orman zemini (platolar ve dere üstüne eklenir)
        const float A1 = 4.5f, F1 = 1f / 150f, Am = 2.2f, Fm = 1f / 60f, A2 = 0.7f, F2 = 1f / 22f;
        const float DuzGecis = 40f;
        const float DagBas = OynanisYaricapi - 6f, DagGenislik = 36f, DagTaban = 30f, DagDeg = 22f;
        const float O1 = 137.1f, O2 = 59.3f, O3 = 211.7f, O4 = 18.9f, O5 = 91.4f;

        public static float Yukseklik(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            float h = Taban(x, z);
            if (r < OynanisYaricapi + 10f)
            {
                h = Mathf.Max(h, PlatoKatkisi(x, z));
                h -= DereKatkisi(x, z) * (1f - Smooth(OynanisYaricapi - 30f, OynanisYaricapi, r));
            }

            float m = Smooth(DagBas, DagBas + DagGenislik, r);
            if (m > 0f)
            {
                // Açıya bağlı değişkenlik: çember üstünde örneklenir, dikiş olmaz
                float ca = x / Mathf.Max(r, 1e-3f), sa = z / Mathf.Max(r, 1e-3f);
                float zirve = Mathf.PerlinNoise(ca * 5f + O5, sa * 5f + O5) * 0.6f + Mathf.PerlinNoise(x * 0.035f + O2, z * 0.035f + O3) * 0.4f;
                float sirt = 1f - Mathf.Abs(2f * Mathf.PerlinNoise(x * 0.022f + O1, z * 0.022f + O4) - 1f);
                h += m * m * (DagTaban + DagDeg * zirve) + m * sirt * sirt * 12f;
            }
            return Mathf.Clamp(h, 0f, AzamiYukseklik);
        }

        /// <summary>Dalgalı taban; meydan ve simge yapıların çevresinde düzleşir.</summary>
        public static float Taban(float x, float z)
        {
            var H = Aktif;
            var q = new Vector2(x, z);
            float duz = Smooth(H.baslangicYaricapi, H.baslangicYaricapi + DuzGecis, Vector2.Distance(q, H.baslangic));
            foreach (var s in H.simgeler)
                duz = Mathf.Min(duz, Smooth(s.r + 8f, s.r + 8f + DuzGecis, Vector2.Distance(q, s.Merkez)));
            if (duz <= 0f) return 0f;
            float t = A1 * Mathf.PerlinNoise(x * F1 + O1, z * F1 + O2)
                    + Am * Mathf.PerlinNoise(x * Fm + O4, z * Fm + O5)
                    + A2 * Mathf.PerlinNoise(x * F2 + O3, z * F2 + O4);
            return t * duz;
        }

        // ---------- platolar ----------

        static float KenarR(in HaritaVerisi.Plato p, float ca, float sa)
            => p.r * (1f + KenarGurultu * 2f * (Mathf.PerlinNoise(ca * 1.7f + p.x * 0.01f + O3 + 50f, sa * 1.7f + p.z * 0.01f + O1 + 50f) - 0.5f));

        /// <summary>Platonun a açısındaki (rad) uçurum kenarı yarıçapı.</summary>
        public static float KenarYaricapi(int plato, float a) => KenarR(Aktif.platolar[plato], Mathf.Cos(a), Mathf.Sin(a));

        /// <summary>Platonun düzlük yüksekliği (merkezdeki taban + h).</summary>
        public static float PlatoUstu(int plato)
        {
            var h = Aktif;
            float[] u;
            lock (ustler) { if (!ustler.TryGetValue(h, out u)) u = null; }
            if (u == null)
            {
                u = new float[h.platolar.Length];
                for (int i = 0; i < u.Length; i++) { var p = h.platolar[i]; u[i] = Taban(p.x, p.z) + p.h; }
                lock (ustler) ustler[h] = u;
            }
            return u[plato];
        }
        static readonly System.Collections.Generic.Dictionary<HaritaVerisi, float[]> ustler = new System.Collections.Generic.Dictionary<HaritaVerisi, float[]>();

        /// <summary>Platoların ve rampalarının yüksekliği (etki dışında 0); en yükseği.</summary>
        static float PlatoKatkisi(float x, float z)
        {
            float P = 0f;
            var ps = Aktif.platolar;
            for (int i = 0; i < ps.Length; i++)
            {
                ref readonly var p = ref ps[i];
                float dx = x - p.x, dz = z - p.z;
                float etki = p.r * (1f + KenarGurultu) + UcurumGen + p.RampaBoyu + 2f;
                float r2 = dx * dx + dz * dz;
                if (r2 > etki * etki) continue;
                float r = Mathf.Sqrt(r2), inv = 1f / Mathf.Max(r, 1e-3f);
                float ust = PlatoUstu(i);
                float taban = Taban(x, z);
                float R = KenarR(p, dx * inv, dz * inv);
                float e = Mathf.Clamp01(1f - (r - R) / UcurumGen);
                e = e * e * (3f - 2f * e);
                float v = Mathf.Lerp(taban, ust, e);
                float yG = HaritaVerisi.RampaGen * 0.5f;
                foreach (float aci in p.rampalar)
                {
                    float a = aci * Mathf.Deg2Rad;
                    float cx = Mathf.Cos(a), cz = Mathf.Sin(a);
                    float boy = dx * cx + dz * cz;
                    if (boy <= 0f) continue;
                    float yan = Mathf.Abs(-dx * cz + dz * cx);
                    if (yan > yG + UcurumGen) continue;
                    float L = p.RampaBoyu;
                    float u = boy - KenarR(p, cx, cz);
                    if (u > L) continue;
                    float rv = Mathf.Lerp(ust, taban, Mathf.Clamp01(u / L));
                    float s = Mathf.Clamp01(1f - (yan - yG) / UcurumGen);
                    s = s * s * (3f - 2f * s);
                    rv = Mathf.Lerp(taban, rv, s);
                    if (rv > v) v = rv;
                }
                if (v > P) P = v;
            }
            return P;
        }

        /// <summary>Nokta ve çevresi (pay m) platoların ve rampaların etkisi dışında, düz tabanda mı.</summary>
        public static bool PlatoDisinda(Vector2 q, float pay)
        {
            if (PlatoKatkisi(q.x, q.y) > Taban(q.x, q.y) + 0.05f) return false;
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI * 0.25f;
                float x = q.x + Mathf.Cos(a) * pay, z = q.y + Mathf.Sin(a) * pay;
                if (PlatoKatkisi(x, z) > Taban(x, z) + 0.05f) return false;
            }
            return true;
        }

        // ---------- kuru dere ----------

        /// <summary>Noktanın en yakın dere orta çizgisine uzaklığı (dere yoksa çok büyük).</summary>
        public static float DereUzakligi(float x, float z)
        {
            float m = float.MaxValue;
            foreach (var d in Aktif.dereler)
                for (int i = 1; i < d.Length; i++)
                {
                    var a = d[i - 1]; var b = d[i];
                    float abx = b.x - a.x, abz = b.y - a.y;
                    float t = Mathf.Clamp01(((x - a.x) * abx + (z - a.y) * abz) / (abx * abx + abz * abz));
                    float ex = x - a.x - t * abx, ez = z - a.y - t * abz;
                    m = Mathf.Min(m, ex * ex + ez * ez);
                }
            return Mathf.Sqrt(m);
        }

        /// <summary>Lav haritasında nokta lav nehrinin içinde mi (köprü altı ve kıyı değil).</summary>
        public static bool LavdaMi(float x, float z) => Aktif.lav && DereKatkisi(x, z) > Aktif.dereDerinlik * 0.45f;

        /// <summary>Derenin oyduğu derinlik: yumuşak kenarlı, her yerinden inilip çıkılır; köprülerin altı dolu.</summary>
        static float DereKatkisi(float x, float z)
        {
            var H = Aktif;
            if (H.dereler.Length == 0) return 0f;
            float yari = H.dereGen * 0.5f;
            float d = DereUzakligi(x, z);
            if (d >= yari) return 0f;
            float k = H.dereDerinlik * (1f - Smooth(yari * 0.1f, yari, d));
            for (int i = 0; i < H.kopruler.Length; i++)
            {
                H.Kopru(i, out var o, out var yon);
                float ox = x - o.x, oz = z - o.y;
                if (ox * ox + oz * oz > (H.dereGen + H.kopruGen) * (H.dereGen + H.kopruGen)) continue;
                float boy = Mathf.Abs(ox * yon.x + oz * yon.y);
                // geçiş boyu derinlikle büyür: derin lav yatağında da köprü başı yürünebilir eğimde
                float gecis = Mathf.Max(2f, H.dereDerinlik * 2f);
                k *= Smooth(H.kopruGen * 0.5f - 0.5f, H.kopruGen * 0.5f - 0.5f + gecis, boy);
            }
            return k;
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

        /// <summary>Uyanma sırasına giren sunak sayısı (mıknatıs hariç).</summary>
        public const int SunakSayisi = 12;
        public const int MiknatisSayisi = 1;

        /// <summary>Ödül sunaklarının yerleri ve türleri (mıknatıs hariç), harita verisindeki sırayla.</summary>
        public static HaritaVerisi.SunakYeri[] Sunaklar()
        {
            var l = new System.Collections.Generic.List<HaritaVerisi.SunakYeri>();
            foreach (var s in Aktif.sunaklar) if (s.tur != Altar.AltarType.Miknatis) l.Add(s);
            return l.ToArray();
        }

        /// <summary>Ödül sunaklarının yerleri (XZ).</summary>
        public static Vector2[] SunakYerleri(int seed)
        {
            var s = Sunaklar();
            var p = new Vector2[s.Length];
            for (int i = 0; i < s.Length; i++) p[i] = s[i].Konum;
            return p;
        }

        /// <summary>Mıknatıs sunaklarının yerleri (XZ).</summary>
        public static Vector2[] MiknatisYerleri()
        {
            var l = new System.Collections.Generic.List<Vector2>();
            foreach (var s in Aktif.sunaklar) if (s.tur == Altar.AltarType.Miknatis) l.Add(s.Konum);
            return l.ToArray();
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
