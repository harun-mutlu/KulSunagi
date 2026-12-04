using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Minimap ikon atlası (kodla çizilir, beyaz + alfa; renk köşe renginden gelir). Hücre 0 yumuşak daire (düşman noktası),
    /// sonrakiler: kılıç (silah sunağı), şimşek (güç), mücevher (hazine), kafatası (meydan okuma), mıknatıs, terazi (tüccar), sandık, rozet, girdap (portal).
    /// </summary>
    public static class MinimapIkonlari
    {
        public const int Yok = 0, Kilic = 1, Simsek = 2, Mucevher = 3, Kafatasi = 4, Miknatis = 5, Terazi = 6, Sandik = 7, Rozet = 8, Girdap = 9;
        public const int Sayi = 10;
        const int Hucre = 64, Ornek = 4;

        static Texture2D atlas;
        public static Texture2D Atlas => atlas != null ? atlas : (atlas = Uret());

        /// <summary>Hücrenin uv dikdörtgeni (xMin, yMin, xMax, yMax).</summary>
        public static Vector4 Uv(int i) => new Vector4((i + 0.03f) / Sayi, 0.03f, (i + 0.97f) / Sayi, 0.97f);

        /// <summary>Hücre 0'ın ortasındaki dolu piksel (düz kare/elmas şekiller için).</summary>
        public static Vector2 DoluUv => new Vector2(0.5f / Sayi, 0.5f);

        public static Sprite Simge(int ikon)
        {
            var t = Atlas;
            return Sprite.Create(t, new Rect(ikon * Hucre, 0, Hucre, Hucre), new Vector2(0.5f, 0.5f), 100f);
        }

        delegate bool Icinde(float u, float v);

        static Texture2D Uret()
        {
            var t = new Texture2D(Hucre * Sayi, Hucre, TextureFormat.RGBA32, true) { name = "MinimapIkonlari", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[t.width * t.height];
            Icinde[] sekiller = { null, KilicSekli, SimsekSekli, MucevherSekli, KafatasiSekli, MiknatisSekli, TeraziSekli, SandikSekli, (u, v) => u * u + v * v < 0.93f * 0.93f, GirdapSekli };
            for (int c = 0; c < Sayi; c++)
            for (int y = 0; y < Hucre; y++)
            for (int x = 0; x < Hucre; x++)
            {
                float a;
                if (c == 0)
                {
                    float r = new Vector2((x + 0.5f) / Hucre * 2f - 1f, (y + 0.5f) / Hucre * 2f - 1f).magnitude;
                    a = 1f - Mathf.SmoothStep(0.55f, 1f, r);
                }
                else
                {
                    int n = 0;
                    for (int sy = 0; sy < Ornek; sy++)
                    for (int sx = 0; sx < Ornek; sx++)
                    {
                        float u = (x + (sx + 0.5f) / Ornek) / Hucre * 2f - 1f, v = (y + (sy + 0.5f) / Ornek) / Hucre * 2f - 1f;
                        if (sekiller[c](u, v)) n++;
                    }
                    a = n / (float)(Ornek * Ornek);
                }
                px[y * t.width + c * Hucre + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            t.SetPixels32(px);
            t.Apply(true, false);
            return t;
        }

        // ---------- şekil yardımcıları (u, v ∈ [-1, 1], v yukarı) ----------

        static bool Kutu(float u, float v, float x0, float y0, float x1, float y1) => u >= x0 && u <= x1 && v >= y0 && v <= y1;
        static bool Daire(float u, float v, float cx, float cy, float r) => (u - cx) * (u - cx) + (v - cy) * (v - cy) <= r * r;

        static bool Cizgi(float u, float v, float ax, float ay, float bx, float by, float kal)
        {
            float dx = bx - ax, dy = by - ay;
            float t = Mathf.Clamp01(((u - ax) * dx + (v - ay) * dy) / (dx * dx + dy * dy));
            float ex = u - ax - t * dx, ey = v - ay - t * dy;
            return ex * ex + ey * ey <= kal * kal;
        }

        static bool Cokgen(float u, float v, float[] p)
        {
            bool ic = false;
            for (int i = 0, j = p.Length / 2 - 1; i < p.Length / 2; j = i++)
            {
                float xi = p[2 * i], yi = p[2 * i + 1], xj = p[2 * j], yj = p[2 * j + 1];
                if ((yi > v) != (yj > v) && u < (xj - xi) * (v - yi) / (yj - yi) + xi) ic = !ic;
            }
            return ic;
        }

        // ---------- ikonlar ----------

        static bool KilicSekli(float u, float v)
        {
            // 45° çapraz kılıç: a enine, b boyuna eksen
            const float k = 0.7071f;
            float a = (u - v) * k, b = (u + v) * k;
            b *= 0.82f; a *= 0.82f;
            if (b >= -0.2f && b <= 0.62f && Mathf.Abs(a) <= 0.13f) return true;                 // namlu
            if (b > 0.62f && b <= 0.76f && Mathf.Abs(a) <= 0.13f * (1f - (b - 0.62f) / 0.14f)) return true;   // uç
            if (b >= -0.3f && b < -0.2f && Mathf.Abs(a) <= 0.3f) return true;                  // siper
            if (b >= -0.56f && b < -0.3f && Mathf.Abs(a) <= 0.075f) return true;               // kabza
            return Daire(a, b, 0f, -0.6f, 0.09f);                                              // topuz
        }

        static readonly float[] SimsekNk = { 0.3f, 0.95f, -0.5f, -0.08f, -0.04f, -0.08f, -0.3f, -0.95f, 0.5f, 0.12f, 0.04f, 0.12f };
        static bool SimsekSekli(float u, float v) => Cokgen(u, v, SimsekNk);

        static readonly float[] MucevherNk = { -0.5f, 0.55f, 0.5f, 0.55f, 0.88f, 0.15f, 0f, -0.85f, -0.88f, 0.15f };
        static bool MucevherSekli(float u, float v)
        {
            if (!Cokgen(u, v, MucevherNk)) return false;
            if (Mathf.Abs(v - 0.15f) < 0.05f) return false;                                     // kuşak
            if (v < 0.15f && (Cizgi(u, v, -0.3f, 0.15f, 0f, -0.85f, 0.035f) || Cizgi(u, v, 0.3f, 0.15f, 0f, -0.85f, 0.035f))) return false;
            return true;
        }

        static bool KafatasiSekli(float u, float v)
        {
            bool govde = Daire(u, v, 0f, 0.16f, 0.66f) || Kutu(u, v, -0.38f, -0.72f, 0.38f, -0.1f);
            if (!govde) return false;
            if (Daire(u, v, -0.26f, 0.1f, 0.18f) || Daire(u, v, 0.26f, 0.1f, 0.18f)) return false;   // gözler
            if (Cokgen(u, v, new[] { 0f, -0.08f, -0.08f, -0.26f, 0.08f, -0.26f })) return false;    // burun
            if (v < -0.44f && (Mathf.Abs(u) < 0.03f || Mathf.Abs(u - 0.19f) < 0.03f || Mathf.Abs(u + 0.19f) < 0.03f)) return false;   // dişler
            return true;
        }

        static bool MiknatisSekli(float u, float v)
        {
            float r = Mathf.Sqrt(u * u + (v - 0.05f) * (v - 0.05f));
            bool alt = v <= 0.05f && r >= 0.34f && r <= 0.8f;
            bool kol = v > 0.05f && v <= 0.85f && Mathf.Abs(u) >= 0.34f && Mathf.Abs(u) <= 0.8f;
            if (!(alt || kol)) return false;
            return Mathf.Abs(v - 0.52f) > 0.06f;                                                // kutup uçları ayrı
        }

        static bool TeraziSekli(float u, float v)
        {
            if (Kutu(u, v, -0.07f, -0.72f, 0.07f, 0.72f)) return true;                          // direk
            if (Daire(u, v, 0f, 0.8f, 0.11f)) return true;                                     // tepe
            if (Kutu(u, v, -0.85f, 0.55f, 0.85f, 0.67f)) return true;                          // kol
            if (Kutu(u, v, -0.45f, -0.88f, 0.45f, -0.72f)) return true;                         // kaide
            for (int s = -1; s <= 1; s += 2)
            {
                float cx = s * 0.6f;
                if (Cizgi(u, v, cx, 0.6f, cx - 0.3f, -0.02f, 0.035f) || Cizgi(u, v, cx, 0.6f, cx + 0.3f, -0.02f, 0.035f)) return true;   // ipler
                if (v <= 0f && Daire(u, v, cx, 0f, 0.36f) && v >= -0.24f) return true;            // kefe
            }
            return false;
        }

        /// <summary>İki kollu sarmal ve ortada göz: portal.</summary>
        static bool GirdapSekli(float u, float v)
        {
            float r = Mathf.Sqrt(u * u + v * v);
            if (r > 0.92f) return false;
            if (r < 0.16f) return true;
            float a = Mathf.Atan2(v, u) / (2f * Mathf.PI);
            float f = a * 2f + r * 1.7f;
            f -= Mathf.Floor(f);
            return f < 0.42f;
        }

        static bool SandikSekli(float u, float v)
        {
            bool govde = Kutu(u, v, -0.85f, -0.7f, 0.85f, 0.08f);
            bool kapak = Kutu(u, v, -0.85f, 0.16f, 0.85f, 0.38f) || (v > 0.38f && (u * u) / (0.85f * 0.85f) + ((v - 0.38f) * (v - 0.38f)) / (0.32f * 0.32f) <= 1f);
            if (!(govde || kapak)) return false;
            if (Kutu(u, v, -0.09f, -0.24f, 0.09f, 0.0f)) return false;                          // kilit deliği
            if (Mathf.Abs(Mathf.Abs(u) - 0.52f) < 0.04f) return false;                         // demir kuşaklar
            return true;
        }
    }
}
