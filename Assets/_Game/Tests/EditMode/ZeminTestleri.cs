using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    /// <summary>Her harita: 310 m alan, platolar ve düz rampalar, dere ya da lav nehirleri, sunaklar.</summary>
    [TestFixture(RegionId.KulluOrman)]
    [TestFixture(RegionId.DonmusMezarlik)]
    [TestFixture(RegionId.LavSunagi)]
    public class ZeminTestleri
    {
        readonly RegionId bolge;
        HaritaVerisi eski;
        public ZeminTestleri(RegionId bolge) { this.bolge = bolge; }

        [SetUp] public void Kur() { eski = Zemin.Harita; Zemin.Harita = HaritaVerisi.For(bolge); }
        [TearDown] public void Birak() => Zemin.Harita = eski;

        static HaritaVerisi H => Zemin.Harita;

        [Test]
        public void HaritaBolgesiDogru()
        {
            Assert.AreEqual(bolge, H.bolge);
            Assert.AreEqual(bolge == RegionId.LavSunagi, H.lav);
        }

        [Test]
        public void LavYalnizNehirde()
        {
            if (!H.lav) { Assert.IsFalse(Zemin.LavdaMi(H.dereler.Length > 0 ? H.dereler[0][1].x : 0f, H.dereler.Length > 0 ? H.dereler[0][1].y : 0f)); return; }
            foreach (var d in H.dereler) Assert.IsTrue(Zemin.LavdaMi(d[1].x, d[1].y), "nehir ortası lav " + d[1]);
            for (int i = 0; i < H.kopruler.Length; i++)
            {
                H.Kopru(i, out var o, out _);
                Assert.IsFalse(Zemin.LavdaMi(o.x, o.y), "köprü üstü lav değil");
            }
            Assert.IsFalse(Zemin.LavdaMi(H.baslangic.x, H.baslangic.y));
            foreach (var s in H.sunaklar) Assert.IsFalse(Zemin.LavdaMi(s.x, s.z), "sunak lavda");
            foreach (var s in H.sunaklar) Assert.Greater(Zemin.DereUzakligi(s.x, s.z), H.dereGen * 0.5f + 8f, $"{s.tur} sunağı {s.Konum} lava çok yakın");
        }

        static System.Collections.Generic.IEnumerable<Vector2> Izgara(Vector2 c, float radius, float step)
        {
            for (float x = -radius; x <= radius; x += step)
            for (float z = -radius; z <= radius; z += step)
                if (x * x + z * z <= radius * radius) yield return c + new Vector2(x, z);
        }

        static Vector2 Yon(float derece) => new Vector2(Mathf.Cos(derece * Mathf.Deg2Rad), Mathf.Sin(derece * Mathf.Deg2Rad));

        [Test]
        public void HaritaBuyudu()
        {
            Assert.AreEqual(310f, Zemin.OynanisYaricapi);
            Assert.AreEqual(370f, Zemin.HaritaYarisi);
        }

        [Test]
        public void MeydanDuz()
        {
            float h0 = Zemin.Yukseklik(H.baslangic.x, H.baslangic.y);
            foreach (var p in Izgara(H.baslangic, Zemin.MeydanYaricapi, 2f))
                Assert.Less(Mathf.Abs(Zemin.Yukseklik(p.x, p.y) - h0), 0.05f, p.ToString());
        }

        [Test]
        public void MeydanCevresiYumusak()
        {
            float worst = 0f; Vector2 at = default;
            foreach (var p in Izgara(H.baslangic, 40f, 2f))
            {
                float e = Zemin.Egim(p.x, p.y);
                if (e > worst) { worst = e; at = p; }
            }
            Assert.LessOrEqual(worst, 12f, $"en dik {worst:0.0}° @ {at}");
        }

        [Test]
        public void SimgeAlanlariDuz()
        {
            foreach (var s in H.simgeler)
                foreach (var p in Izgara(s.Merkez, s.r + 6f, 2f))
                    Assert.LessOrEqual(Zemin.Egim(p.x, p.y), 6f, $"{s.ad} @ {p}");
        }

        [Test]
        public void PlatolardaUcurumVar()
        {
            for (int i = 0; i < H.platolar.Length; i++)
            {
                var t = H.platolar[i];
                float enDik = 0f;
                for (int k = 0; k < 72; k++)
                {
                    float a = k * Mathf.PI * 2f / 72f;
                    for (float r = t.r * 0.9f; r < t.r * 1.1f + 4f; r += 0.25f)
                        enDik = Mathf.Max(enDik, Zemin.Egim(t.x + Mathf.Cos(a) * r, t.z + Mathf.Sin(a) * r));
                }
                Assert.Greater(enDik, 60f, t.ad);
                Assert.AreEqual(t.h, Zemin.PlatoUstu(i) - Zemin.Taban(t.x, t.z), 0.01f, t.ad);
                Assert.AreEqual(Zemin.PlatoUstu(i), Zemin.Yukseklik(t.x, t.z), 0.05f, t.ad + " düzlüğü");
            }
        }

        [Test]
        public void HerPlatoyaEnAzUcRampa()
        {
            foreach (var t in H.platolar) Assert.GreaterOrEqual(t.rampalar.Length, 3, t.ad);
        }

        /// <summary>Rampa ekseni boyunca uçtan platonun ortasına: 0,25 m adımlarda en çok 26° (rampa 16,7° + taban dalgası; sarmal ya da U dönüşü yok).</summary>
        [Test]
        public void RampalarDuzVeYumusak()
        {
            foreach (var t in H.platolar)
                foreach (float aci in t.rampalar)
                {
                    var d = Yon(aci);
                    float bas = t.r * (1f + Zemin.KenarGurultu) + t.RampaBoyu + 4f;
                    var onceki = t.Merkez + d * bas;
                    for (float r = bas - 0.25f; r >= 0f; r -= 0.25f)
                    {
                        var q = t.Merkez + d * r;
                        float rise = Zemin.Yukseklik(q.x, q.y) - Zemin.Yukseklik(onceki.x, onceki.y);
                        Assert.LessOrEqual(Mathf.Atan2(rise, 0.25f) * Mathf.Rad2Deg, 26f, $"{t.ad} {aci}° rampası r={r:0.0}");
                        onceki = q;
                    }
                }
        }

        /// <summary>Rampanın ortasında 10 m genişlik boyunca yükseklik aynı (en az 10 m geniş yol).</summary>
        [Test]
        public void RampalarEnAzOnMetreGenis()
        {
            foreach (var t in H.platolar)
                foreach (float aci in t.rampalar)
                {
                    var d = Yon(aci);
                    var n = new Vector2(-d.y, d.x);
                    var orta = t.Merkez + d * (t.r + t.RampaBoyu * 0.5f);
                    float h = Zemin.Yukseklik(orta.x, orta.y);
                    Assert.Greater(h - Zemin.Taban(orta.x, orta.y), t.h * 0.3f, $"{t.ad} {aci}° rampası yok");
                    for (float s = -5f; s <= 5f; s += 0.5f)
                    {
                        var q = orta + n * s;
                        Assert.Less(Mathf.Abs(Zemin.Yukseklik(q.x, q.y) - h), 0.6f, $"{t.ad} {aci}° rampası yan {s}");
                    }
                }
        }

        [Test]
        public void PlatoVeRampalarDereyeDegmez()
        {
            float yari = H.dereGen * 0.5f + 2f;
            foreach (var t in H.platolar)
            {
                for (int k = 0; k < 72; k++)
                {
                    float a = k * Mathf.PI * 2f / 72f;
                    var q = t.Merkez + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (t.r * (1f + Zemin.KenarGurultu) + Zemin.UcurumGen);
                    Assert.Greater(Zemin.DereUzakligi(q.x, q.y), yari, $"{t.ad} kenarı derede");
                }
                foreach (float aci in t.rampalar)
                {
                    var d = Yon(aci);
                    var n = new Vector2(-d.y, d.x);
                    for (float u = 0f; u <= t.RampaBoyu; u += 1f)
                        for (float s = -9f; s <= 9f; s += 3f)
                        {
                            var q = t.Merkez + d * (t.r + u) + n * s;
                            Assert.Greater(Zemin.DereUzakligi(q.x, q.y), yari, $"{t.ad} {aci}° rampası derede");
                        }
                }
            }
        }

        [Test]
        public void DereYumusakVeKopruAltiDolu()
        {
            if (H.dereler.Length == 0) Assert.Pass("dere yok");
            float enDik = 0f; Vector2 at = default;
            foreach (var dere in H.dereler)
            for (int i = 1; i < dere.Length; i++)
                for (float t = 0f; t <= 1f; t += 0.05f)
                {
                    var c = Vector2.Lerp(dere[i - 1], dere[i], t);
                    if (c.magnitude > Zemin.OynanisYaricapi - 35f) continue;
                    var yon = (dere[i] - dere[i - 1]).normalized;
                    var n = new Vector2(-yon.y, yon.x);
                    for (float s = -10f; s <= 10f; s += 0.5f)
                    {
                        var q = c + n * s;
                        float e = Zemin.Egim(q.x, q.y);
                        if (e > enDik) { enDik = e; at = q; }
                    }
                }
            Assert.LessOrEqual(enDik, Mathf.Atan(Tirmanma.YolEgimi) * Mathf.Rad2Deg, $"dere kenarından yürüyerek çıkılır ({at})");
            for (int i = 0; i < H.kopruler.Length; i++)
            {
                H.Kopru(i, out var o, out var yon);
                Assert.AreEqual(Zemin.Taban(o.x, o.y), Zemin.Yukseklik(o.x, o.y), 0.05f, "köprü altı dolu");
                var yan = o + yon * (H.kopruGen * 0.5f + 6f);
                Assert.Greater(Zemin.Taban(yan.x, yan.y) - Zemin.Yukseklik(yan.x, yan.y), 1.5f, "köprünün yanında dere derin");
            }
        }

        /// <summary>Başlangıçtan yürüyerek (zıplamadan) varılan yerler: 0,5 m ızgara, adım başına en çok 40°.</summary>
        [Test]
        public void HerPlatoyaVeSunagaYuruyerekVarilir()
        {
            const float adim = 0.5f;
            float half = Zemin.OynanisYaricapi - 4f;
            int n = Mathf.CeilToInt(half * 2f / adim) + 1;
            var h = new float[n, n];
            for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                h[i, j] = Zemin.Yukseklik(-half + i * adim, -half + j * adim);
            var seen = new bool[n, n];
            var q = new System.Collections.Generic.Queue<Vector2Int>();
            var b = new Vector2Int(Mathf.RoundToInt((H.baslangic.x + half) / adim), Mathf.RoundToInt((H.baslangic.y + half) / adim));
            seen[b.x, b.y] = true; q.Enqueue(b);
            float max = Mathf.Tan(40f * Mathf.Deg2Rad) * adim;
            var dirs = new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
            while (q.Count > 0)
            {
                var p = q.Dequeue();
                foreach (var d in dirs)
                {
                    var o = p + d;
                    if (o.x < 0 || o.y < 0 || o.x >= n || o.y >= n || seen[o.x, o.y]) continue;
                    float wx = -half + o.x * adim, wz = -half + o.y * adim;
                    if (wx * wx + wz * wz > half * half) continue;
                    if (h[o.x, o.y] - h[p.x, p.y] > max) continue;
                    seen[o.x, o.y] = true; q.Enqueue(o);
                }
            }
            bool Varilir(Vector2 w) => seen[Mathf.RoundToInt((w.x + half) / adim), Mathf.RoundToInt((w.y + half) / adim)];
            foreach (var t in H.platolar) Assert.IsTrue(Varilir(t.Merkez), t.ad + " platosuna yol yok");
            foreach (var s in H.sunaklar) Assert.IsTrue(Varilir(s.Konum), $"{s.tur} sunağı {s.Konum} yol yok");
        }

        [Test]
        public void DagHalkasiAsilmaz()
        {
            float r = Zemin.OynanisYaricapi + 20f;
            for (int i = 0; i < 64; i++)
            {
                float a = i * Mathf.PI * 2f / 64f;
                Assert.GreaterOrEqual(Zemin.Yukseklik(Mathf.Cos(a) * r, Mathf.Sin(a) * r), 15f, "açı " + i);
            }
        }

        [Test]
        public void SinirlarIcinde()
        {
            for (float x = -Zemin.HaritaYarisi; x <= Zemin.HaritaYarisi; x += 4f)
            for (float z = -Zemin.HaritaYarisi; z <= Zemin.HaritaYarisi; z += 4f)
                Assert.That(Zemin.Yukseklik(x, z), Is.InRange(0f, Zemin.AzamiYukseklik), $"({x},{z})");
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
            }
            Zemin.Agirliklar(H.baslangic.x, H.baslangic.y, w);
            Assert.Less(w[Zemin.KayaKatmani], 0.1f, "meydan kaya değil");
            // Plato uçurumu kaya
            var t = H.platolar[0];
            // rampalardan en uzak yön (rampada uçurum yok)
            float uzakAci = 0f, enUzak = -1f;
            for (float aci = 0f; aci < 360f; aci += 2.5f)
            {
                float m = 360f;
                foreach (float ra in t.rampalar) m = Mathf.Min(m, Mathf.Abs(Mathf.DeltaAngle(aci, ra)));
                if (m > enUzak) { enUzak = m; uzakAci = aci; }
            }
            float enDik = 0f; Vector2 dik = default;
            for (float r = t.r - 2f; r < t.r + 6f; r += 0.25f)
            {
                var q = t.Merkez + Yon(uzakAci) * r;
                float e = Zemin.Egim(q.x, q.y);
                if (e > enDik) { enDik = e; dik = q; }
            }
            Zemin.Agirliklar(dik.x, dik.y, w);
            Assert.Greater(w[Zemin.KayaKatmani], 0.5f, $"uçurum {dik} {enDik:0}°");
        }

        [Test]
        public void SunaklarTaslaktakiGibi()
        {
            var s = Zemin.Sunaklar();
            Assert.AreEqual(Zemin.SunakSayisi, s.Length);
            int Say(Altar.AltarType tur) { int k = 0; foreach (var x in s) if (x.tur == tur) k++; return k; }
            Assert.AreEqual(3, Say(Altar.AltarType.Sinav));
            Assert.AreEqual(3, Say(Altar.AltarType.Hazine));
            Assert.AreEqual(2, Say(Altar.AltarType.Silah));
            Assert.AreEqual(4, Say(Altar.AltarType.Guc));
            var hepsi = H.sunaklar;
            for (int i = 0; i < hepsi.Length; i++)
            {
                var p = hepsi[i].Konum;
                Assert.Less(p.magnitude, Zemin.OynanisYaricapi - 20f, "sunak " + i);
                for (int k = 0; k < 16; k++)
                {
                    float a = k * Mathf.PI / 8f;
                    Assert.LessOrEqual(Zemin.Egim(p.x + Mathf.Cos(a) * 5f, p.y + Mathf.Sin(a) * 5f), 12f, $"sunak {i} {p} düzlüğü dik");
                }
                for (int j = i + 1; j < hepsi.Length; j++)
                    Assert.GreaterOrEqual((p - hepsi[j].Konum).magnitude, 40f, $"{i}-{j}");
            }
        }

        [Test]
        public void UstundeYereEsit()
        {
            var p = new Vector3(-44f, 0f, 71f);
            Assert.AreEqual(Zemin.Yere(p, 1.2f), Zemin.Ustunde(p, 1.2f));
        }

        [Test]
        public void EfektNoktasiDuzKaydiYukseltir()
        {
            var t = H.platolar[0].Merkez;
            float g = Zemin.Yukseklik(t.x, t.y);
            Assert.Greater(g, 3f);
            Assert.AreEqual(g + 0.12f, Zemin.EfektNoktasi(new Vector3(t.x, 0.12f, t.y)).y, 1e-4f);
            Assert.AreEqual(g + 1.5f, Zemin.EfektNoktasi(new Vector3(t.x, g + 1.5f, t.y)).y, 1e-4f);
        }
    }
}
