using System;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Mobların yol bulması (akış alanı): arazi ızgarasında hedeften (oyuncu) geriye en kısa yürüme mesafesi.
    /// Bir hücreden komşuya geçiş, yükselme sınırı aşılmıyorsa serbesttir; inmek her zaman serbesttir (uçurumdan atlanır),
    /// uçurum yüzüne tırmanılmaz. Hepsi aynı alanı paylaşır: maliyet mob sayısından bağımsızdır.
    /// Hesap arka planda yapılabilir (<see cref="ArkaPlanda"/>): yeni alan ayrı tamponda kurulur, bitince ana iş parçacığında
    /// <see cref="Topla"/> ile yer değiştirir; o ana kadar moblar eski alanı izler.
    /// </summary>
    public sealed class AkisAlani
    {
        static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 };
        static readonly int[] DZ = { 0, 0, 1, -1, 1, -1, 1, -1 };
        static readonly float[] L = { 1f, 1f, 1f, 1f, 1.41421356f, 1.41421356f, 1.41421356f, 1.41421356f };

        readonly int n;
        readonly float half, cell;
        readonly byte[] gecis;          // bit k: bu hücreden k. komşuya yürünür
        readonly bool[] kapali;         // engel (kaya, mezar, ağaç): girilmez
        readonly Func<float, float, float> yukseklik;
        readonly float yuruEgim;

        sealed class Katman
        {
            public float[] dist;
            public int[] damga;         // dist bu güncellemeye mi ait
            public int tur;
        }

        Katman on, arka;                // on: okunan (ana iş parçacığı), arka: hesaplanan
        readonly int[] heap, heapPos;
        float[] dist;                   // hesap sırasında arka.dist
        int[] damga;
        int heapN, tur;
        volatile bool hazir;
        bool calisiyor;

        /// <summary>Son hesabın süresi (ms).</summary>
        public float SonMs { get; private set; }

        /// <param name="yukseklik">Arazi yüksekliği (x, z).</param>
        /// <param name="half">Izgaranın yarı kenarı (m).</param>
        /// <param name="cell">Hücre boyu (m).</param>
        /// <param name="azamiEgim">Metre başına en çok yükselme (yürünebilir eğimin tanjantı).</param>
        /// <param name="yaricap">Bu yarıçapın dışı kapalı (arena).</param>
        /// <param name="yuruEgim">Hareketteki duvar sınırı (adım başına yükselme/yatay); yön seçerken ilk adım bununla denetlenir.</param>
        public AkisAlani(Func<float, float, float> yukseklik, float half, float cell, float azamiEgim, float yaricap, float yuruEgim = 1f)
        {
            this.yukseklik = yukseklik;
            // Yön seçimi hareketin gerçek duvar sınırını kullanır; alanın kendisi bundan sıkıdır (GuvenPayi):
            // alanın onayladığı her geçiş, mob hücre merkezinden biraz kaymış olsa da yön seçiminde kabul edilir.
            this.yuruEgim = yuruEgim;
            float alanEgim = yuruEgim * GuvenPayi;
            this.half = half;
            this.cell = cell;
            n = Mathf.CeilToInt(half * 2f / cell) + 1;
            int N = n * n;
            var ic = new bool[N];
            for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                float wx = -half + x * cell, wz = -half + z * cell;
                ic[x + z * n] = wx * wx + wz * wz <= yaricap * yaricap;
            }
            // İnce ızgara (hücrenin 1/İnce'si): geçiş, hareketteki duvar kuralıyla her ince parçada denetlenir; böylece
            // alanın "geçilir" dediği her yerden mob gerçekten yürür (hücre ortalaması dik bir kenarı gizlemez).
            int nf = (n - 1) * Ince + 1;
            float sub = cell / Ince, sinir2 = (yaricap + 2f * cell) * (yaricap + 2f * cell);
            var hf = new float[nf * nf];
            for (int z = 0; z < nf; z++)
            for (int x = 0; x < nf; x++)
            {
                float wx = -half + x * sub, wz = -half + z * sub;
                if (wx * wx + wz * wz <= sinir2) hf[x + z * nf] = yukseklik(wx, wz);
            }
            gecis = new byte[N];
            kapali = new bool[N];
            for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                int i = x + z * n;
                if (!ic[i]) continue;
                int mask = 0;
                for (int k = 0; k < 8; k++)
                {
                    int ox = x + DX[k], oz = z + DZ[k];
                    if (ox < 0 || oz < 0 || ox >= n || oz >= n || !ic[ox + oz * n]) continue;
                    // Çapraz: iki dik komşu da açıksa (uçurum köşesi kesilmez)
                    if (k >= 4)
                    {
                        int kx = DX[k] > 0 ? 0 : 1, kz = DZ[k] > 0 ? 2 : 3;
                        if ((mask & (1 << kx)) == 0 || (mask & (1 << kz)) == 0) continue;
                    }
                    int fx = x * Ince, fz = z * Ince;
                    float bas = hf[fx + fz * nf], onceki = bas;
                    bool acik = true;
                    for (int j = 1; j <= Ince && acik; j++)
                    {
                        float y = hf[fx + DX[k] * j + (fz + DZ[k] * j) * nf];
                        if (y - onceki > alanEgim * sub * L[k]) acik = false;
                        onceki = y;
                    }
                    if (acik && onceki - bas <= azamiEgim * cell * L[k]) mask |= 1 << k;
                }
                gecis[i] = (byte)mask;
            }
            on = new Katman { dist = new float[N], damga = new int[N] };
            arka = new Katman { dist = new float[N], damga = new int[N] };
            heap = new int[N];
            heapPos = new int[N];
        }

        int Hucre(float x, float z, out int cx, out int cz)
        {
            cx = Mathf.Clamp(Mathf.RoundToInt((x + half) / cell), 0, n - 1);
            cz = Mathf.Clamp(Mathf.RoundToInt((z + half) / cell), 0, n - 1);
            return cx + cz * n;
        }

        /// <summary>Hedefe olan yürüme mesafelerini <paramref name="menzil"/> m'ye kadar hemen yeniden hesaplar.</summary>
        public void Guncelle(Vector2 hedef, float menzil)
        {
            if (calisiyor) throw new InvalidOperationException("Arka plan hesabı sürerken olmaz.");
            Hesapla(hedef, menzil);
            Degistir();
        }

        /// <summary>Hesabı arka planda başlatır; önceki hesap sürüyorsa false.</summary>
        public bool ArkaPlanda(Vector2 hedef, float menzil)
        {
            if (calisiyor) return false;
            calisiyor = true;
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                try { Hesapla(hedef, menzil); }
                catch (Exception e) { Debug.LogException(e); }
                finally { hazir = true; }
            });
            return true;
        }

        /// <summary>Ana iş parçacığında her kare: arka plan hesabı bittiyse yeni alanı devreye alır.</summary>
        public bool Topla()
        {
            if (!hazir) return false;
            hazir = false;
            Degistir();
            calisiyor = false;
            return true;
        }

        void Degistir() { var t = on; on = arka; arka = t; }

        void Hesapla(Vector2 hedef, float menzil)
        {
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            dist = arka.dist; damga = arka.damga;
            tur++;
            arka.tur = tur;
            heapN = 0;
            int s = Hucre(hedef.x, hedef.y, out _, out _);
            dist[s] = 0f; damga[s] = tur; Ekle(s);
            while (heapN > 0)
            {
                int c = Cikar();
                int cx = c % n, cz = c / n;
                float dc = dist[c];
                for (int k = 0; k < 8; k++)
                {
                    // Geriye: c'ye k yönünde yürüyerek gelen hücre a = c - (DX, DZ)
                    int ax = cx - DX[k], az = cz - DZ[k];
                    if (ax < 0 || az < 0 || ax >= n || az >= n) continue;
                    int a = ax + az * n;
                    if ((gecis[a] & (1 << k)) == 0 || kapali[a]) continue;
                    float d = dc + L[k] * cell;
                    if (d > menzil) continue;
                    if (damga[a] != tur) { damga[a] = tur; dist[a] = d; heapPos[a] = -1; Ekle(a); }
                    else if (d < dist[a] && heapPos[a] >= 0) { dist[a] = d; Yukari(heapPos[a]); }
                }
            }
            SonMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000f / System.Diagnostics.Stopwatch.Frequency;
        }

        /// <summary>
        /// Bu noktadan yolu izleyen yön (XZ, birim) ve kalan yürüme mesafesi. Mob hücre merkezinde durmaz: bulunduğu hücre ve
        /// komşuları "komşunun mesafesi + oraya uzaklık" ile sıralanır, gerçek konumdan ilk adımı yürünebilir olan seçilir
        /// (uçurum yüzünde ya da rampa kenarında duvara yüklenip takılmasın). Hiçbiri yoksa ya da hedefteyse false.
        /// </summary>
        public bool Yon(Vector3 p, out Vector2 yon, out float yol)
        {
            yon = default;
            yol = 0f;
            var k0 = on;
            float[] dist = k0.dist; int[] damga = k0.damga; int tur = k0.tur;
            int c = Hucre(p.x, p.z, out int cx, out int cz);
            if (damga[c] == tur && dist[c] <= 0f) return false;
            float y0 = yukseklik(p.x, p.z);
            // En çok 9 aday (hücrenin kendisi + 8 komşu). Önce kalan yolu bu hücreden kısa komşular (ilerleme),
            // kendi merkezi ve ötekiler yalnız yedek: yoksa mob merkezle komşu arasında gidip gelir.
            float kendi = damga[c] == tur ? dist[c] : float.MaxValue;
            int sayi = 0;
            for (int k = -1; k < 8; k++)
            {
                int ox = cx + (k < 0 ? 0 : DX[k]), oz = cz + (k < 0 ? 0 : DZ[k]);
                if (ox < 0 || oz < 0 || ox >= n || oz >= n) continue;
                int o = ox + oz * n;
                if (damga[o] != tur || kapali[o]) continue;
                float tx = -half + ox * cell - p.x, tz = -half + oz * cell - p.z;
                float m = Mathf.Sqrt(tx * tx + tz * tz);
                if (m < 0.05f) continue;
                float v = dist[o] + m;
                float anahtar = k >= 0 && dist[o] < kendi ? v : v + 1e6f;
                int j = sayi++;
                while (j > 0 && adayK[j - 1] > anahtar)
                {
                    adayK[j] = adayK[j - 1]; adayV[j] = adayV[j - 1]; adayX[j] = adayX[j - 1]; adayZ[j] = adayZ[j - 1]; adayM[j] = adayM[j - 1];
                    j--;
                }
                adayK[j] = anahtar; adayV[j] = v; adayX[j] = tx / m; adayZ[j] = tz / m; adayM[j] = m;
            }
            for (int i = 0; i < sayi; i++)
            {
                if (!Yurunur(p.x, p.z, y0, adayX[i], adayZ[i], adayM[i])) continue;
                yon = new Vector2(adayX[i], adayZ[i]);
                yol = adayV[i];
                return true;
            }
            return false;
        }

        /// <summary>Hücre kenarı bu kadar parçada denetlenir (1 m hücrede 0,25 m).</summary>
        const int Ince = 4;
        /// <summary>Yol alanı hareketteki duvar sınırının bu kadarını yürünür sayar (yön seçimi tamamını).</summary>
        const float GuvenPayi = 0.8f;
        /// <summary>Örnekleme aralığı (m): aday hücre merkezine kadar her parçada eğim denetlenir.</summary>
        const float Ornek = 0.25f;
        readonly float[] adayK = new float[9], adayV = new float[9], adayX = new float[9], adayZ = new float[9], adayM = new float[9];

        /// <summary>(x, z)'den (dx, dz) yönünde m metre: hiçbir parçada yükselme yürüme sınırını aşmıyor mu.</summary>
        bool Yurunur(float x, float z, float y0, float dx, float dz, float m)
        {
            // Hareket kuralıyla aynı pencere: her örnek noktası, ondan Ornek geride kalan noktaya göre denetlenir.
            // Kısa son parçayı tam eğimle ölçmek (0,1 m'de 0,1 m) mobun bulunduğu yere göre sonucu değiştirip
            // uçurum dibinde iki yön arasında gidip gelmesine yol açıyordu.
            float s = 0f;
            while (s < m)
            {
                s = Mathf.Min(m, s + Ornek);
                float g = Mathf.Max(0f, s - Ornek);
                float y = yukseklik(x + dx * s, z + dz * s);
                float yg = g > 0f ? yukseklik(x + dx * g, z + dz * g) : y0;
                if (y - yg > yuruEgim * Ornek) return false;
            }
            return true;
        }

        /// <summary>
        /// Engelleri (x, z, yarıçap) yazar: merkezi engel + <paramref name="pay"/> içinde kalan hücrelere girilmez.
        /// Arka plan hesabı sürerken çağrılmaz (false döner); sonraki hesapta geçerli olur.
        /// </summary>
        public bool EngelleriYaz(System.Collections.Generic.IReadOnlyList<Vector3> engeller, float pay)
        {
            if (calisiyor) return false;
            Array.Clear(kapali, 0, kapali.Length);
            for (int i = 0; i < engeller.Count; i++)
            {
                var g = engeller[i];
                float r = g.z + pay;
                int x0 = Mathf.Max(0, Mathf.FloorToInt((g.x - r + half) / cell)), x1 = Mathf.Min(n - 1, Mathf.CeilToInt((g.x + r + half) / cell));
                int z0 = Mathf.Max(0, Mathf.FloorToInt((g.y - r + half) / cell)), z1 = Mathf.Min(n - 1, Mathf.CeilToInt((g.y + r + half) / cell));
                for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = -half + x * cell - g.x, dz = -half + z * cell - g.y;
                    if (dx * dx + dz * dz <= r * r) kapali[x + z * n] = true;
                }
            }
            return true;
        }

        // ---------- dizinli ikili yığın (dist'e göre en küçük) ----------
        void Ekle(int c) { heap[heapN] = c; heapPos[c] = heapN; Yukari(heapN++); }

        int Cikar()
        {
            int top = heap[0];
            heapPos[top] = -2;   // kapandı
            heapN--;
            if (heapN > 0) { heap[0] = heap[heapN]; heapPos[heap[0]] = 0; Asagi(0); }
            return top;
        }

        void Yukari(int i)
        {
            int c = heap[i]; float d = dist[c];
            while (i > 0)
            {
                int p = (i - 1) >> 1;
                if (dist[heap[p]] <= d) break;
                heap[i] = heap[p]; heapPos[heap[i]] = i; i = p;
            }
            heap[i] = c; heapPos[c] = i;
        }

        void Asagi(int i)
        {
            int c = heap[i]; float d = dist[c];
            while (true)
            {
                int l = 2 * i + 1;
                if (l >= heapN) break;
                int r = l + 1, m = r < heapN && dist[heap[r]] < dist[heap[l]] ? r : l;
                if (dist[heap[m]] >= d) break;
                heap[i] = heap[m]; heapPos[heap[i]] = i; i = m;
            }
            heap[i] = c; heapPos[c] = i;
        }
    }
}
