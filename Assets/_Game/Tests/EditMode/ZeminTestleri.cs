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
        public void OynanisAlaniYumusak()
        {
            float worst = 0f; Vector2 at = default;
            foreach (var p in Izgara(Zemin.OynanisYaricapi - 8f, 2f))
            {
                float e = Zemin.Egim(p.x, p.y);
                if (e > worst) { worst = e; at = p; }
            }
            Assert.LessOrEqual(worst, 16f, $"en dik {worst:0.0}° @ {at}");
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
        public void SunaklarHaritayaYayilir()
        {
            var s = Zemin.SunakYerleri(20251126);
            Assert.AreEqual(12, Zemin.SunakSayisi);
            Assert.AreEqual(Zemin.SunakSayisi, s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                Assert.That(s[i].magnitude, Is.InRange(28f, 130f), "sunak " + i);
                for (int j = i + 1; j < s.Length; j++)
                    Assert.GreaterOrEqual((s[i] - s[j]).magnitude, 20f, $"{i}-{j}");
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
