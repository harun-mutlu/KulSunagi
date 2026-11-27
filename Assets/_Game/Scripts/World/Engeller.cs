using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Aşılmaz engeller (kaya, mezar, ağaç gövdesi...) XZ düzleminde daireler olarak tutulur.
    /// Düşmanlar <see cref="Kacin"/> ile önlerindeki engelin teğetinden dolanır, <see cref="DisariIt"/> ile içine giremez.
    /// Hücre ızgarası sayesinde sorgu yalnız yakın daireleri gezer.
    /// </summary>
    public static class Engeller
    {
        struct Daire { public Vector2 c; public float r; public object sahip; }

        const float Hucre = 8f;
        /// <summary>Önden bakış mesafesi (m), engel yarıçapına eklenir.</summary>
        public const float Bakis = 3f;

        static readonly List<Daire> daireler = new List<Daire>();
        static readonly Dictionary<long, List<int>> izgara = new Dictionary<long, List<int>>();
        static readonly List<int> yakin = new List<int>();
        static readonly List<Vector2> adaylar = new List<Vector2>();
        static float enBuyuk;
        static bool kirli;

        public static int Sayi => daireler.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Temizle()
        {
            daireler.Clear();
            izgara.Clear();
            enBuyuk = 0f;
            kirli = false;
        }

        public static void Ekle(Vector2 c, float r, object sahip)
        {
            daireler.Add(new Daire { c = c, r = r, sahip = sahip });
            kirli = true;
        }

        public static void Cikar(object sahip)
        {
            if (daireler.RemoveAll(d => ReferenceEquals(d.sahip, sahip)) > 0) kirli = true;
        }

        static long Anahtar(int x, int z) => ((long)x << 32) ^ (uint)z;

        static void Yenile()
        {
            kirli = false;
            izgara.Clear();
            enBuyuk = 0f;
            for (int i = 0; i < daireler.Count; i++)
            {
                var d = daireler[i];
                enBuyuk = Mathf.Max(enBuyuk, d.r);
                int x0 = Mathf.FloorToInt((d.c.x - d.r) / Hucre), x1 = Mathf.FloorToInt((d.c.x + d.r) / Hucre);
                int z0 = Mathf.FloorToInt((d.c.y - d.r) / Hucre), z1 = Mathf.FloorToInt((d.c.y + d.r) / Hucre);
                for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                {
                    long k = Anahtar(x, z);
                    if (!izgara.TryGetValue(k, out var l)) izgara[k] = l = new List<int>();
                    l.Add(i);
                }
            }
        }

        /// <summary>pos çevresinde <paramref name="menzil"/> içindeki dairelerin sırası (tekrarsız).</summary>
        static void Topla(Vector2 pos, float menzil)
        {
            if (kirli) Yenile();
            yakin.Clear();
            int x0 = Mathf.FloorToInt((pos.x - menzil) / Hucre), x1 = Mathf.FloorToInt((pos.x + menzil) / Hucre);
            int z0 = Mathf.FloorToInt((pos.y - menzil) / Hucre), z1 = Mathf.FloorToInt((pos.y + menzil) / Hucre);
            for (int x = x0; x <= x1; x++)
            for (int z = z0; z <= z1; z++)
                if (izgara.TryGetValue(Anahtar(x, z), out var l))
                    foreach (int i in l)
                        if (!yakin.Contains(i)) yakin.Add(i);
        }

        /// <summary>
        /// Yön düzeltme: <paramref name="dir"/> (birim) yolu önündeki ≤ <see cref="Bakis"/> m'lik engele çarpıyorsa
        /// açık teğet yönlerinden istenen yöne en yakın olanı döner. Yol açıksa yön aynen döner. Sonuç birimdir.
        /// </summary>
        public static Vector2 Kacin(Vector2 pos, Vector2 dir, float radius)
        {
            if (daireler.Count == 0) return dir;
            Topla(pos, Bakis + radius + Mathf.Max(enBuyuk, 0.01f) * 2f);
            if (yakin.Count == 0 || Acik(pos, dir, radius)) return dir;

            adaylar.Clear();
            foreach (int i in yakin)
            {
                var d = daireler[i];
                var to = d.c - pos;
                float dist = to.magnitude, R = d.r + radius;
                if (dist <= R + 1e-3f) continue;     // içindeyse DisariIt çözer
                if (dist > Bakis + R + d.r) continue;
                float alfa = Mathf.Asin(Mathf.Clamp01(R / dist)) + 0.02f;
                var u = to / dist;
                adaylar.Add(Dondur(u, alfa));
                adaylar.Add(Dondur(u, -alfa));
            }
            Vector2 best = default; float bestDot = -2f;
            foreach (var c in adaylar)
            {
                float dot = Vector2.Dot(c, dir);
                if (dot > bestDot && Acik(pos, c, radius)) { bestDot = dot; best = c; }
            }
            if (bestDot > -2f) return best.normalized;
            // Hiçbir teğet açık değil (çevrili): istenen yönün sola dik hali
            return new Vector2(-dir.y, dir.x);
        }

        /// <summary>pos'tan dir yönünde Bakis m'lik koridor (yarıçap radius) engelsiz mi?</summary>
        static bool Acik(Vector2 pos, Vector2 dir, float radius)
        {
            foreach (int i in yakin)
            {
                var d = daireler[i];
                var to = d.c - pos;
                float R = d.r + radius;
                float t = Vector2.Dot(to, dir);
                if (t < 0f || t > Bakis + R) continue;
                float perp = Mathf.Abs(to.x * dir.y - to.y * dir.x);
                if (perp < R) return false;
            }
            return true;
        }

        static Vector2 Dondur(Vector2 v, float a)
        {
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        /// <summary>Nokta bir engelin içindeyse (yarıçap payı dahil) en yakın kenara çıkarır.</summary>
        public static Vector2 DisariIt(Vector2 pos, float radius)
        {
            if (daireler.Count == 0) return pos;
            Topla(pos, radius + Mathf.Max(enBuyuk, 0.01f));
            for (int pass = 0; pass < 2; pass++)
                foreach (int i in yakin)
                {
                    var d = daireler[i];
                    var to = pos - d.c;
                    float R = d.r + radius, m = to.magnitude;
                    if (m >= R) continue;
                    var n = m > 1e-4f ? to / m : Vector2.up;
                    pos = d.c + n * (R + 1e-3f);
                }
            return pos;
        }
    }
}
