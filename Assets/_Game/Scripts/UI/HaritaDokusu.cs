using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Minimap altlığı: harita verisinden ve arazi yüksekliğinden üretilen doku (taslaktaki gibi): koyu kül zemin,
    /// açık renkli plato düzlükleri ve kenar çizgileri, gri rampalar, kuru dere ve köprüler, ağaç kümeleri, simge yapılar.
    /// Doku [-R, R]² dünya karesini kaplar (R = arena yarıçapı); daire maskesiyle kırpılır.
    /// </summary>
    public static class HaritaDokusu
    {
        static readonly Color Disari = C(0x1c241a), Zemin1 = C(0x2b2826), Zemin2 = C(0x34302c);
        static readonly Color Plato = C(0x5c564e), PlatoKenar = C(0xd8cfbd), Rampa = C(0x8a8478);
        static readonly Color DereKoyu = C(0x1d1b19), DereYatak = C(0x4a4036);
        static readonly Color Agac = C(0x5d6b45), AgacOlu = C(0x3e3a35), Kopru = C(0x9a7448), KopruKenar = C(0x3a2a18);
        static readonly Color Tas = C(0xb9b3a6), Kulube = C(0x7a5a3a), Kor = C(0xff7a3c), Govde = C(0x2a2420);

        static Color C(int hex) => new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, 1f);

        /// <summary>Doku üretir. <paramref name="agaclar"/>: ağaç yerleri (z = 1 yanık ölü ağaç); <paramref name="kulubeler"/>: kulübe yerleri ve Y açısı.</summary>
        public static Texture2D Uret(int res, float R, IList<Vector3> agaclar, IList<Vector3> kulubeler)
        {
            var H = Zemin.Harita;
            var px = new Color[res * res];
            float hucre = 2f * R / res;
            var h = new float[res * res];
            var t = new float[res * res];
            for (int j = 0; j < res; j++)
            for (int i = 0; i < res; i++)
            {
                float x = -R + (i + 0.5f) * hucre, z = -R + (j + 0.5f) * hucre;
                h[j * res + i] = Zemin.Yukseklik(x, z);
                t[j * res + i] = Zemin.Taban(x, z);
            }

            for (int j = 0; j < res; j++)
            for (int i = 0; i < res; i++)
            {
                float x = -R + (i + 0.5f) * hucre, z = -R + (j + 0.5f) * hucre;
                int k = j * res + i;
                Color c;
                if (x * x + z * z > R * R) c = Disari;
                else
                {
                    float n = Mathf.PerlinNoise(x * 0.02f + 31.7f, z * 0.02f + 12.3f);
                    c = Color.Lerp(Zemin1, Zemin2, Mathf.SmoothStep(0.3f, 0.7f, n));
                    float yuk = h[k] - t[k];
                    // komşu piksellerle eğim (m/m)
                    int i1 = Mathf.Min(i + 1, res - 1), i0 = Mathf.Max(i - 1, 0), j1 = Mathf.Min(j + 1, res - 1), j0 = Mathf.Max(j - 1, 0);
                    float gx = (h[j * res + i1] - h[j * res + i0]) / ((i1 - i0) * hucre);
                    float gz = (h[j1 * res + i] - h[j0 * res + i]) / ((j1 - j0) * hucre);
                    float egim = Mathf.Sqrt(gx * gx + gz * gz);
                    float dere = Zemin.DereUzakligi(x, z);
                    if (dere < H.dereGen * 0.5f && yuk < -0.3f)
                    {
                        c = DereKoyu;
                        if (dere < H.dereGen * 0.22f && ((int)((x + z) / 3f) & 1) == 0) c = DereYatak;
                    }
                    else if (yuk > 0.4f)
                    {
                        bool rampa = egim > 0.12f && egim < 0.55f;
                        c = egim >= 0.55f ? PlatoKenar : rampa ? Rampa : Color.Lerp(c, Plato, 0.85f);
                    }
                }
                px[k] = c;
            }

            void Disk(Vector2 w, float r, Color col, float a = 1f)
            {
                int ci = Mathf.FloorToInt((w.x + R) / hucre), cj = Mathf.FloorToInt((w.y + R) / hucre);
                int rp = Mathf.CeilToInt(r / hucre) + 1;
                for (int j = Mathf.Max(0, cj - rp); j <= Mathf.Min(res - 1, cj + rp); j++)
                for (int i = Mathf.Max(0, ci - rp); i <= Mathf.Min(res - 1, ci + rp); i++)
                {
                    float x = -R + (i + 0.5f) * hucre, z = -R + (j + 0.5f) * hucre;
                    float d = Mathf.Sqrt((x - w.x) * (x - w.x) + (z - w.y) * (z - w.y));
                    float cov = Mathf.Clamp01((r - d) / hucre + 0.5f) * a;
                    if (cov > 0f) px[j * res + i] = Color.Lerp(px[j * res + i], col, cov);
                }
            }

            void Halka(Vector2 w, float r, float kal, Color col, float a = 1f)
            {
                int ci = Mathf.FloorToInt((w.x + R) / hucre), cj = Mathf.FloorToInt((w.y + R) / hucre);
                int rp = Mathf.CeilToInt((r + kal) / hucre) + 1;
                for (int j = Mathf.Max(0, cj - rp); j <= Mathf.Min(res - 1, cj + rp); j++)
                for (int i = Mathf.Max(0, ci - rp); i <= Mathf.Min(res - 1, ci + rp); i++)
                {
                    float x = -R + (i + 0.5f) * hucre, z = -R + (j + 0.5f) * hucre;
                    float d = Mathf.Abs(Mathf.Sqrt((x - w.x) * (x - w.x) + (z - w.y) * (z - w.y)) - r);
                    float cov = Mathf.Clamp01((kal * 0.5f - d) / hucre + 0.5f) * a;
                    if (cov > 0f) px[j * res + i] = Color.Lerp(px[j * res + i], col, cov);
                }
            }

            /// <summary>Dönük dikdörtgen: merkez, eksen (birim), yarı boy (eksen yönünde), yarı en.</summary>
            void Kutu(Vector2 w, Vector2 eksen, float yb, float ye, Color col)
            {
                var dik = new Vector2(-eksen.y, eksen.x);
                float r = Mathf.Sqrt(yb * yb + ye * ye);
                int ci = Mathf.FloorToInt((w.x + R) / hucre), cj = Mathf.FloorToInt((w.y + R) / hucre);
                int rp = Mathf.CeilToInt(r / hucre) + 1;
                for (int j = Mathf.Max(0, cj - rp); j <= Mathf.Min(res - 1, cj + rp); j++)
                for (int i = Mathf.Max(0, ci - rp); i <= Mathf.Min(res - 1, ci + rp); i++)
                {
                    var q = new Vector2(-R + (i + 0.5f) * hucre, -R + (j + 0.5f) * hucre) - w;
                    float u = Mathf.Abs(Vector2.Dot(q, eksen)), v = Mathf.Abs(Vector2.Dot(q, dik));
                    float cov = Mathf.Clamp01((yb - u) / hucre + 0.5f) * Mathf.Clamp01((ye - v) / hucre + 0.5f);
                    if (cov > 0f) px[j * res + i] = Color.Lerp(px[j * res + i], col, cov);
                }
            }

            // Köprüler
            for (int b = 0; b < H.kopruler.Length; b++)
            {
                H.Kopru(b, out var o, out var yon);
                var dik = new Vector2(-yon.y, yon.x);
                Kutu(o, dik, 11f, 4.5f, KopruKenar);
                Kutu(o, dik, 10f, 3.5f, Kopru);
            }

            // Ağaçlar
            if (agaclar != null)
                foreach (var a in agaclar) Disk(new Vector2(a.x, a.y), 4.2f, a.z > 0.5f ? AgacOlu : Agac, 0.75f);

            // Simge yapılar
            foreach (var s in H.simgeler)
            {
                switch (s.tur)
                {
                    case HaritaVerisi.SimgeTuru.KulAgaci:
                        Disk(s.Merkez, s.r + 14f, Color.white, 0.05f);
                        for (int r = 0; r < 7; r++)
                        {
                            float a = r * Mathf.PI * 2f / 7f;
                            var e = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                            Kutu(s.Merkez + e * (s.r * 0.5f + 3f), e, s.r * 0.5f + 3f, 0.9f, Kor);
                        }
                        Disk(s.Merkez, s.r * 0.55f, Govde);
                        Halka(s.Merkez, s.r * 0.55f, 2.6f, Kor);
                        break;
                    case HaritaVerisi.SimgeTuru.DikiliTaslar:
                        for (int r = 0; r < 9; r++)
                        {
                            float a = r * Mathf.PI * 2f / 9f + 0.15f;
                            var e = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                            Kutu(s.Merkez + e * s.r * 0.62f, e, 2.6f, 1.6f, Tas);
                        }
                        break;
                    case HaritaVerisi.SimgeTuru.OduncuKoyu:
                        if (kulubeler != null)
                            foreach (var k in kulubeler)
                            {
                                float a = -k.z * Mathf.Deg2Rad;
                                var e = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                                Kutu(new Vector2(k.x, k.y), e, 3.8f, 3.2f, KopruKenar);
                                Kutu(new Vector2(k.x, k.y), e, 3.2f, 2.6f, Kulube);
                            }
                        break;
                }
            }

            // Başlangıç meydanı: soluk halka
            Halka(H.baslangic, H.baslangicYaricapi, 1.6f, Color.white, 0.35f);

            var tex = new Texture2D(res, res, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "HaritaDokusu" };
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        /// <summary>Sahnedeki Küllü Orman nesnelerinden ağaç (z = 1 yanık) ve kulübe (z = Y açısı) yerleri.</summary>
        public static void SahnedenTopla(List<Vector3> agaclar, List<Vector3> kulubeler)
        {
            var dunya = GameObject.Find("Dunya");
            if (dunya == null) return;
            foreach (Transform t in dunya.transform)
            {
                var n = t.name;
                var p = t.position;
                if (p.x * p.x + p.z * p.z > RunConfig.ArenaRadius * RunConfig.ArenaRadius) continue;
                if (n.StartsWith("Q_Pine") || n.StartsWith("Q_CommonTree")) agaclar.Add(new Vector3(p.x, p.z, 0f));
                else if (n.StartsWith("Q_DeadTree")) agaclar.Add(new Vector3(p.x, p.z, 1f));
                else if (n == "Kulube") kulubeler.Add(new Vector3(p.x, p.z, t.eulerAngles.y));
            }
        }
    }
}
