using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    /// <summary>Arazi yükseklik kaynağı (Görsel Aşama 2).</summary>
    public class ZeminTestleri
    {
        static System.Collections.Generic.IEnumerable<Vector2> Izgara(float radius, float step)
        {
            for (float x = -radius; x <= radius; x += step)
            for (float z = -radius; z <= radius; z += step)
                if (x * x + z * z <= radius * radius) yield return new Vector2(x, z);
        }

        [Test]
        public void MeydanDuz()
        {
            foreach (var p in Izgara(Zemin.MeydanYaricapi, 2f))
                Assert.Less(Mathf.Abs(Zemin.Yukseklik(p.x, p.y)), 0.05f, p.ToString());
        }

        [Test]
        public void MeydanCevresiYumusak()
        {
            float worst = 0f; Vector2 at = default;
            foreach (var p in Izgara(30f, 2f))
            {
                float e = Zemin.Egim(p.x, p.y);
                if (e > worst) { worst = e; at = p; }
            }
            Assert.LessOrEqual(worst, 16f, $"en dik {worst:0.0}° @ {at}");
        }

        [Test]
        public void HaritaBuyudu()
        {
            Assert.AreEqual(220f, Zemin.OynanisYaricapi);
            Assert.AreEqual(280f, Zemin.HaritaYarisi);
        }

        [Test]
        public void TepelerdeUcurumVar()
        {
            int ucurumlu = 0;
            foreach (var t in Zemin.Tepeler)
            {
                if (t.taban > 0f) continue;
                float enDik = 0f;
                for (int i = 0; i < 72; i++)
                {
                    float a = i * Mathf.PI * 2f / 72f;
                    for (float r = t.r * 0.7f; r < t.r * 1.3f + 4f; r += 0.5f)
                        enDik = Mathf.Max(enDik, Zemin.Egim(t.x + Mathf.Cos(a) * r, t.z + Mathf.Sin(a) * r));
                }
                if (enDik > 60f) ucurumlu++;
            }
            Assert.AreEqual(8, ucurumlu, "her tepede uçurum");
        }

        /// <summary>1 m ızgarada meydandan taşma: komşuya geçiş eğimi 38°'yi aşmaz (oyuncu eğim sınırı 45°).</summary>
        /// <summary>
        /// Merkezden yürüyerek (zıplamadan) varılabilen yerler: 0,25 m ızgara (arazi örnek aralığı), adım başına en çok 40° (oyuncunun eğim sınırı 45°,
        /// basamağı 0,4 m). İnce ızgara, rampa ucundaki küçük basamakları da yakalar.
        /// </summary>
        const float Adim = 0.25f;

        static bool[,] Ulasilabilir(out int n, out float half)
        {
            half = Zemin.OynanisYaricapi - 4f;
            n = Mathf.CeilToInt(half * 2f / Adim) + 1;
            var h = new float[n, n];
            for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                h[i, j] = Zemin.Yukseklik(-half + i * Adim, -half + j * Adim);
            var seen = new bool[n, n];
            var q = new System.Collections.Generic.Queue<Vector2Int>();
            int c = n / 2;
            seen[c, c] = true; q.Enqueue(new Vector2Int(c, c));
            float max = Mathf.Tan(40f * Mathf.Deg2Rad) * Adim;
            var dirs = new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
            float hh = half;
            while (q.Count > 0)
            {
                var p = q.Dequeue();
                foreach (var d in dirs)
                {
                    var o = p + d;
                    if (o.x < 0 || o.y < 0 || o.x >= n || o.y >= n || seen[o.x, o.y]) continue;
                    float wx = -hh + o.x * Adim, wz = -hh + o.y * Adim;
                    if (wx * wx + wz * wz > hh * hh) continue;
                    if (h[o.x, o.y] - h[p.x, p.y] > max) continue;   // inmek serbest (uçurumdan atlanır)
                    seen[o.x, o.y] = true; q.Enqueue(o);
                }
            }
            return seen;
        }

        /// <summary>Tepenin düzlüğünde (sunak çevresinde) varılabilen hücre var mı.</summary>
        static bool TepeyeVarilir(bool[,] seen, int n, float half, Vector2 p)
        {
            int cx = Mathf.RoundToInt((p.x + half) / Adim), cz = Mathf.RoundToInt((p.y + half) / Adim);
            for (int i = -4; i <= 4; i++)
            for (int j = -4; j <= 4; j++)
            {
                int x = cx + i, z = cz + j;
                if (x >= 0 && z >= 0 && x < n && z < n && seen[x, z]) return true;
            }
            return false;
        }

        /// <summary>Her rampa yolunun ortası boyunca 0,25 m adımlarda yükselme 38°'yi geçmez (zıplamadan çıkılır, moblar da çıkar).</summary>
        [Test]
        public void RampalarZiplamadanCikilir()
        {
            for (int i = 0; i < Zemin.Tepeler.Length; i++)
            {
                var tp = Zemin.Tepeler[i];
                if (tp.rampalar == null) continue;
                foreach (var rp in tp.rampalar)
                {
                    float orta = Zemin.UcurumGen + (rp.gen - 1.2f) * 0.5f;
                    int n = Mathf.CeilToInt(rp.uz * (tp.r + orta) / 0.25f);
                    Vector2 P(float s)
                    {
                        float a = rp.yon > 0f ? rp.bit - rp.uz + s * rp.uz : rp.bit + rp.uz - s * rp.uz;
                        float R = Zemin.KenarYaricapi(i, a) + orta;
                        return new Vector2(tp.x + Mathf.Cos(a) * R, tp.z + Mathf.Sin(a) * R);
                    }
                    // yolun girişinden 3 m önce başla (zeminden rampaya geçiş de sayılır)
                    var onceki = P(-3f / (rp.uz * (tp.r + orta)));
                    for (int k = 0; k <= n; k++)
                    {
                        var q = P(k / (float)n);
                        float rise = Zemin.Yukseklik(q.x, q.y) - Zemin.Yukseklik(onceki.x, onceki.y);
                        float aci = Mathf.Atan2(rise, (q - onceki).magnitude) * Mathf.Rad2Deg;
                        Assert.LessOrEqual(aci, 38f, $"tepe {i} rampası s={k / (float)n:0.00} @ {q}");
                        onceki = q;
                    }
                }
            }
        }

        /// <summary>Yamaçlı tepelerde yamaç ortasından düzlüğe yürüyüş, 0,25 m adımlarda 38°'yi geçmez.</summary>
        [Test]
        public void YamaclarZiplamadanCikilir()
        {
            for (int i = 0; i < Zemin.Tepeler.Length; i++)
            {
                var tp = Zemin.Tepeler[i];
                if (!tp.YamacVar) continue;
                var yon = new Vector2(Mathf.Cos(tp.yamac), Mathf.Sin(tp.yamac));
                var merkez = new Vector2(tp.x, tp.z);
                float bas = Zemin.KenarYaricapi(i, tp.yamac) + Zemin.YamacGen - 1f;
                var onceki = merkez + yon * bas;
                for (float r = bas - 0.25f; r >= tp.r * 0.5f; r -= 0.25f)
                {
                    var q = merkez + yon * r;
                    float aci = Mathf.Atan2(Zemin.Yukseklik(q.x, q.y) - Zemin.Yukseklik(onceki.x, onceki.y), 0.25f) * Mathf.Rad2Deg;
                    Assert.LessOrEqual(aci, 38f, $"tepe {i} yamacı r={r:0.0} @ {q}");
                    onceki = q;
                }
            }
        }

        [Test]
        public void HerTepeyeYuruyerekCikilir()
        {
            var seen = Ulasilabilir(out int n, out float half);
            var s = Zemin.SunakYerleri(1);
            for (int i = 0; i < s.Length; i++)
            {
                Assert.IsTrue(TepeyeVarilir(seen, n, half, s[i]), $"sunak {i} {s[i]} tepesine zıplamadan yol yok");
            }
        }

        [Test]
        public void TepelerVar()
        {
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var p in Izgara(Zemin.OynanisYaricapi - 8f, 2f))
            {
                float h = Zemin.Yukseklik(p.x, p.y);
                lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h);
            }
            Assert.GreaterOrEqual(hi - lo, 8f, $"tepe farkı {hi - lo:0.0} m");
        }

        [Test]
        public void DagHalkasiAsilmaz()
        {
            float r = Zemin.OynanisYaricapi + 20f;
            for (int i = 0; i < 64; i++)
            {
                float a = i * Mathf.PI * 2f / 64f;
                Assert.GreaterOrEqual(Zemin.Yukseklik(Mathf.Cos(a) * r, Mathf.Sin(a) * r), 18f, "açı " + i);
            }
        }

        [Test]
        public void SinirlarIcinde()
        {
            for (float x = -Zemin.HaritaYarisi; x <= Zemin.HaritaYarisi; x += 4f)
            for (float z = -Zemin.HaritaYarisi; z <= Zemin.HaritaYarisi; z += 4f)
            {
                float h = Zemin.Yukseklik(x, z);
                Assert.That(h, Is.InRange(0f, Zemin.AzamiYukseklik), $"({x},{z})");
            }
        }

        [Test]
        public void Belirlenimci()
        {
            Assert.AreEqual(Zemin.Yukseklik(37.5f, -61f), Zemin.Yukseklik(37.5f, -61f));
            var p = Zemin.Yere(new Vector3(10f, 99f, 5f), 0.5f);
            Assert.AreEqual(Zemin.Yukseklik(10f, 5f) + 0.5f, p.y, 1e-5f);
            Assert.AreEqual(10f, p.x); Assert.AreEqual(5f, p.z);
        }

        [Test]
        public void KarisimAgirliklariToplamBir()
        {
            var w = new float[Zemin.KatmanSayisi];
            float enDik = -1f; Vector2 dik = default;
            const int res = 64;
            for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++)
            {
                float wx = -Zemin.HaritaYarisi + x * Zemin.HaritaYarisi * 2f / (res - 1);
                float wz = -Zemin.HaritaYarisi + z * Zemin.HaritaYarisi * 2f / (res - 1);
                Zemin.Agirliklar(wx, wz, w);
                float sum = 0f;
                foreach (var v in w) { Assert.GreaterOrEqual(v, 0f); sum += v; }
                Assert.AreEqual(1f, sum, 0.01f, $"({wx:0},{wz:0})");
                float e = Zemin.Egim(wx, wz);
                if (e > enDik) { enDik = e; dik = new Vector2(wx, wz); }
            }
            Assert.Greater(enDik, 28f);
            Zemin.Agirliklar(dik.x, dik.y, w);
            Assert.Greater(w[Zemin.KayaKatmani], 0.5f, $"dik ({dik.x:0},{dik.y:0}) {enDik:0}°");
            // Meydan kaya değil
            Zemin.Agirliklar(0f, 0f, w);
            Assert.Less(w[Zemin.KayaKatmani], 0.1f);
        }

        [Test]
        public void SunaklarTepelerde()
        {
            var s = Zemin.SunakYerleri(20251126);
            Assert.AreEqual(8, Zemin.SunakSayisi);
            Assert.AreEqual(Zemin.SunakSayisi, s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                Assert.Less(s[i].magnitude, Zemin.OynanisYaricapi - 20f, "sunak " + i);
                Assert.GreaterOrEqual(Zemin.Yukseklik(s[i].x, s[i].y), 9f, "sunak tepede değil " + i);
                // Sunak düzlüğü: 5 m çevresi yürünebilir düzlük
                for (int k = 0; k < 16; k++)
                {
                    float a = k * Mathf.PI / 8f;
                    Assert.LessOrEqual(Zemin.Egim(s[i].x + Mathf.Cos(a) * 5f, s[i].y + Mathf.Sin(a) * 5f), 14f, $"sunak {i} düzlüğü dik");
                }
                for (int j = i + 1; j < s.Length; j++)
                    Assert.GreaterOrEqual((s[i] - s[j]).magnitude, 40f, $"{i}-{j}");
            }
            CollectionAssert.AreEqual(s, Zemin.SunakYerleri(20251126));
        }

        [Test]
        public void UstundeYereEsit()
        {
            var p = new Vector3(-44f, 0f, 71f);
            Assert.AreEqual(Zemin.Yere(p, 1.2f), Zemin.Ustunde(p, 1.2f));
        }

        static Vector2 Tepe()
        {
            Vector2 best = default; float bh = -1f;
            foreach (var p in Izgara(120f, 4f)) { float h = Zemin.Yukseklik(p.x, p.y); if (h > bh) { bh = h; best = p; } }
            return best;
        }

        [Test]
        public void EfektNoktasiDuzKaydiYukseltir()
        {
            var t = Tepe();
            float g = Zemin.Yukseklik(t.x, t.y);
            Assert.Greater(g, 3f);
            // Düz (y=0) kayıttan gelen nokta + 0.12 → yerden 0.12
            Assert.AreEqual(g + 0.12f, Zemin.EfektNoktasi(new Vector3(t.x, 0.12f, t.y)).y, 1e-4f);
        }

        [Test]
        public void EfektNoktasiYerdekiniBozmaz()
        {
            var t = Tepe();
            float g = Zemin.Yukseklik(t.x, t.y);
            Assert.AreEqual(g + 1.5f, Zemin.EfektNoktasi(new Vector3(t.x, g + 1.5f, t.y)).y, 1e-4f);
            Assert.AreEqual(0.3f, Zemin.EfektNoktasi(new Vector3(0f, 0.3f, 0f)).y, 1e-4f);
        }
    }
}
