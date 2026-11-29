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

        const float Hucre = 4f;
        /// <summary>Sorgulayan düşmanın en büyük yarıçapı (bosslar dahil, pay ile).</summary>
        const float AzamiYaricap = 3f;
        /// <summary>Önden bakış mesafesi (m), engel yarıçapına eklenir.</summary>
        public const float Bakis = 3f;

        static readonly List<Daire> daireler = new List<Daire>();
        // Düz dizi ızgara: tam liste Kacin için (bakış mesafesi), ic liste DisariIt için (yalnız r + yarıçap)
        static List<int>[] tam = new List<int>[0], ic = new List<int>[0];
        static int gx0, gz0, gw, gh;
        static readonly List<int> bos = new List<int>();
        static List<int> yakin = bos;
        static readonly List<Vector2> adaylar = new List<Vector2>();
        static float enBuyuk;
        static bool kirli;


        public static int Sayi => daireler.Count;

        /// <summary>Engel eklenip çıkarıldıkça artar (yol alanı yeniden yazsın diye).</summary>
        public static int Surum { get; private set; }

        /// <summary>Engelleri (x, z, yarıçap) listeye yazar.</summary>
        public static void Daireler(List<Vector3> into)
        {
            into.Clear();
            foreach (var d in daireler) into.Add(new Vector3(d.c.x, d.c.y, d.r));
        }

        /// <summary>Teşhis: noktadan en yakın engel kenarına uzaklık (m) ve o engelin yarıçapı.</summary>
        public static float EnYakin(Vector2 p, out float r)
        {
            float best = float.MaxValue; r = 0f;
            foreach (var d in daireler)
            {
                float m = (d.c - p).magnitude - d.r;
                if (m < best) { best = m; r = d.r; }
            }
            return best;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Temizle()
        {
            daireler.Clear();
            Surum++;
            tam = new List<int>[0]; ic = new List<int>[0]; gw = gh = 0;
            enBuyuk = 0f;
            kirli = false;
        }

        public static void Ekle(Vector2 c, float r, object sahip)
        {
            daireler.Add(new Daire { c = c, r = r, sahip = sahip });
            kirli = true;
            Surum++;
        }

        public static void Cikar(object sahip)
        {
            if (daireler.RemoveAll(d => ReferenceEquals(d.sahip, sahip)) > 0) { kirli = true; Surum++; }
        }

        static void Yenile()
        {
            kirli = false;
            enBuyuk = 0f;
            if (daireler.Count == 0) { tam = ic = new List<int>[0]; gw = gh = 0; return; }
            // Daire, kendisini görebilecek her konumun hücresine yazılır: Kacin'in baktığı en uzak mesafe
            // Bakis + 2(r + yarıçap)'tır, bu yüzden tek hücre okumak yeterli olur.
            int ax0 = int.MaxValue, az0 = int.MaxValue, ax1 = int.MinValue, az1 = int.MinValue;
            for (int i = 0; i < daireler.Count; i++)
            {
                var d = daireler[i];
                enBuyuk = Mathf.Max(enBuyuk, d.r);
                float e = Bakis + 2f * (d.r + AzamiYaricap);
                ax0 = Mathf.Min(ax0, Mathf.FloorToInt((d.c.x - e) / Hucre)); ax1 = Mathf.Max(ax1, Mathf.FloorToInt((d.c.x + e) / Hucre));
                az0 = Mathf.Min(az0, Mathf.FloorToInt((d.c.y - e) / Hucre)); az1 = Mathf.Max(az1, Mathf.FloorToInt((d.c.y + e) / Hucre));
            }
            gx0 = ax0; gz0 = az0; gw = ax1 - ax0 + 1; gh = az1 - az0 + 1;
            tam = new List<int>[gw * gh];
            ic = new List<int>[gw * gh];
            for (int i = 0; i < daireler.Count; i++)
            {
                var d = daireler[i];
                Yaz(tam, d.c, Bakis + 2f * (d.r + AzamiYaricap), i);
                Yaz(ic, d.c, d.r + AzamiYaricap, i);
            }
        }

        static void Yaz(List<int>[] g, Vector2 c, float e, int i)
        {
            int x0 = Mathf.FloorToInt((c.x - e) / Hucre) - gx0, x1 = Mathf.FloorToInt((c.x + e) / Hucre) - gx0;
            int z0 = Mathf.FloorToInt((c.y - e) / Hucre) - gz0, z1 = Mathf.FloorToInt((c.y + e) / Hucre) - gz0;
            for (int x = x0; x <= x1; x++)
            for (int z = z0; z <= z1; z++)
            {
                int k = z * gw + x;
                (g[k] ??= new List<int>()).Add(i);
            }
        }

        /// <summary>pos'un hücresine etki edebilecek dairelerin listesi (hazır, tekrarsız).</summary>
        static void Topla(Vector2 pos, bool icMi)
        {
            if (kirli) Yenile();
            var g = icMi ? ic : tam; // Yenile dizileri değiştirdiği için ondan sonra seçilir
            int x = Mathf.FloorToInt(pos.x / Hucre) - gx0, z = Mathf.FloorToInt(pos.y / Hucre) - gz0;
            yakin = (uint)x < (uint)gw && (uint)z < (uint)gh ? g[z * gw + x] ?? bos : bos;
        }

        /// <summary>
        /// Yön düzeltme: <paramref name="dir"/> (birim) yolu önündeki ≤ <see cref="Bakis"/> m'lik engele çarpıyorsa
        /// açık teğet yönlerinden istenen yöne en yakın olanı döner. Yol açıksa yön aynen döner. Sonuç birimdir.
        /// </summary>
        public static Vector2 Kacin(Vector2 pos, Vector2 dir, float radius)
        {
            if (daireler.Count == 0) return dir;
            Topla(pos, false);
            if (yakin.Count == 0 || Acik(pos, dir, radius)) return dir;

            adaylar.Clear();
            for (int yi = 0; yi < yakin.Count; yi++)
            {
                var d = daireler[yakin[yi]];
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
            for (int yi = 0; yi < yakin.Count; yi++)
            {
                var d = daireler[yakin[yi]];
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
            Topla(pos, true);
            for (int pass = 0; pass < 2; pass++)
                for (int yi = 0; yi < yakin.Count; yi++)
                {
                    var d = daireler[yakin[yi]];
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
