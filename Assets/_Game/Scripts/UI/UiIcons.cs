using UnityEngine;

namespace KulSunagi
{
    /// <summary>Yazı tipinde olmayan küçük simgeler (çarpı, yenile) kodla çizilir; bir kez üretilip saklanır.</summary>
    public static class UiIcons
    {
        const int N = 96;
        static Sprite cross, refresh, dash, ofke, halka, disk, kilit;

        /// <summary>Asma kilit: yuvarlak köşeli gövde ve üstte kulp.</summary>
        public static Sprite Kilit => kilit ??= Make((x, y) =>
        {
            var q = new Vector2(Mathf.Abs(x - 48f) - 24f, Mathf.Abs(y - 32f) - 20f);
            float govde = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - 5f;
            float kulp = Mathf.Max(Mathf.Abs(Vector2.Distance(new Vector2(x, y), new Vector2(48f, 60f)) - 16f) - 5f, 52f - y);
            return Mathf.Min(govde, kulp);
        });

        /// <summary>İnce halka (radyal dolgu için).</summary>
        public static Sprite Halka => halka ??= Make((x, y) => Mathf.Abs(Vector2.Distance(new Vector2(x, y), new Vector2(48f, 48f)) - 40f) - 5f);
        /// <summary>Dolu daire.</summary>
        public static Sprite Disk => disk ??= Make((x, y) => Vector2.Distance(new Vector2(x, y), new Vector2(48f, 48f)) - 40f);

        /// <summary>Kül Öfkesi: düzensiz dikenli patlama kenarı, ortasında dolu, biraz döndürülmüş ikinci patlama.</summary>
        public static Sprite Ofke => ofke ??= MakeOfke();

        static Sprite MakeOfke()
        {
            var outer = Burst(48, 46, 46, 30, 12, 90,
                new[] { 1f, 0.8f, 0.93f, 0.74f, 0.98f, 0.85f, 0.78f, 0.96f, 0.82f, 0.9f, 0.76f, 0.94f },
                new[] { 0f, 4, -3, 2, 5, -4, 1, -2, 3, -5, 2, 0 });
            var inner = Burst(48, 46, 27, 16, 9, 75,
                new[] { 1f, 0.78f, 0.92f, 0.83f, 0.97f, 0.75f, 0.9f, 0.86f, 0.8f },
                new[] { 0f, -4, 3, 0, -2, 5, -3, 2, 0 });
            return Make((x, y) =>
            {
                var p = new Vector2(x, y);
                return Mathf.Min(Mathf.Abs(PolyDist(p, outer)) - 3.2f, PolyDist(p, inner));
            });
        }

        /// <summary>Patlama çokgeni: uç ve iç köşeler sırayla; uç boyları ve açılar elle düzensizleştirilir.</summary>
        static Vector2[] Burst(float cx, float cy, float ro, float ri, int n, float rot, float[] jag, float[] ajit)
        {
            var pts = new Vector2[n * 2];
            for (int i = 0; i < n * 2; i++)
            {
                float a = (rot + i * 180f / n + ajit[i % ajit.Length]) * Mathf.Deg2Rad;
                float r = i % 2 == 0 ? ro * jag[(i / 2) % jag.Length] : ri * (0.92f + 0.08f * ((i * 7) % 3) / 2f);
                pts[i] = new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r);
            }
            return pts;
        }

        /// <summary>Çokgene işaretli uzaklık (içeride negatif).</summary>
        static float PolyDist(Vector2 p, Vector2[] pts)
        {
            float d = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
            {
                var a = pts[i]; var b = pts[j];
                d = Mathf.Min(d, SegDist(p.x, p.y, a.x, a.y, b.x, b.y));
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside ? -d : d;
        }



        /// <summary>Atılma: sağa bakan kalın ok ucu ve arkasında üç hız çizgisi.</summary>
        public static Sprite Dash => dash ??= Make((x, y) =>
        {
            float chev = Mathf.Min(SegDist(x, y, 50, 22, 76, 48), SegDist(x, y, 76, 48, 50, 74)) - 7f;
            float l1 = SegDist(x, y, 26, 64, 48, 64) - 4.5f;
            float l2 = SegDist(x, y, 12, 48, 56, 48) - 5f;
            float l3 = SegDist(x, y, 26, 32, 48, 32) - 4.5f;
            return Mathf.Min(chev, Mathf.Min(l2, Mathf.Min(l1, l3)));
        });


        public static Sprite Cross => cross ??= Make((x, y) =>
        {
            float d1 = SegDist(x, y, 26, 26, 70, 70), d2 = SegDist(x, y, 26, 70, 70, 26);
            return Mathf.Min(d1, d2) - 7f;
        });

        public static Sprite Refresh => refresh ??= Make((x, y) =>
        {
            float cx = 48f, cy = 48f, dx = x - cx, dy = y - cy;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg; // -180..180
            // Halka: üst-sağda boşluk (20°..75°), ok başı boşluğun başında
            float ring = Mathf.Abs(r - 28f) - 6f;
            if (ang > 20f && ang < 75f) ring = 99f;
            // Ok başı: 20° ucundaki halka noktasında, saat yönüne bakan üçgen
            float a0 = 20f * Mathf.Deg2Rad;
            Vector2 tip = new Vector2(cx + Mathf.Cos(a0) * 28f, cy + Mathf.Sin(a0) * 28f);
            Vector2 tan = new Vector2(Mathf.Sin(a0), -Mathf.Cos(a0)); // saat yönü
            Vector2 nrm = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0));
            Vector2 apex = tip + tan * 18f, b1 = tip - tan * 4f + nrm * 16f, b2 = tip - tan * 4f - nrm * 16f;
            float tri = TriDist(new Vector2(x, y), b1, apex, b2);
            return Mathf.Min(ring, tri);
        });

        delegate float Sdf(float x, float y);

        static Sprite Make(Sdf f)
        {
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = f(x + 0.5f, y + 0.5f);
                    byte a = (byte)(Mathf.Clamp01(0.5f - d) * 255f);
                    px[y * N + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        }

        static float SegDist(float px, float py, float ax, float ay, float bx, float by)
        {
            var p = new Vector2(px, py); var a = new Vector2(ax, ay); var b = new Vector2(bx, by);
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        /// <summary>Üçgene işaretli uzaklık (içeride negatif).</summary>
        static float TriDist(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d = Mathf.Min(SegDist(p.x, p.y, a.x, a.y, b.x, b.y), Mathf.Min(SegDist(p.x, p.y, b.x, b.y, c.x, c.y), SegDist(p.x, p.y, c.x, c.y, a.x, a.y)));
            float s1 = Cross2(b - a, p - a), s2 = Cross2(c - b, p - b), s3 = Cross2(a - c, p - c);
            bool inside = (s1 >= 0 && s2 >= 0 && s3 >= 0) || (s1 <= 0 && s2 <= 0 && s3 <= 0);
            return inside ? -d : d;
        }

        static float Cross2(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;
    }
}
