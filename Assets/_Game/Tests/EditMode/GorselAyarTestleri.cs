using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    /// <summary>Görsel kalite ayarları (Aşama 1).</summary>
    public class GorselAyarTestleri
    {
        [Test]
        public void UltraEnYuksekDegerleriVerir()
        {
            Assert.AreEqual(4, GorselAyarlar.MsaaFor(KaliteSeviyesi.Ultra));
            Assert.AreEqual(4096, GorselAyarlar.ShadowResFor(KaliteSeviyesi.Ultra));
            Assert.IsTrue(GorselAyarlar.SsaoFor(KaliteSeviyesi.Ultra));
        }

        [Test]
        public void DusukKaliteHafifKalir()
        {
            Assert.AreEqual(1, GorselAyarlar.MsaaFor(KaliteSeviyesi.Dusuk));
            Assert.AreEqual(1024, GorselAyarlar.ShadowResFor(KaliteSeviyesi.Dusuk));
            Assert.IsFalse(GorselAyarlar.SsaoFor(KaliteSeviyesi.Dusuk));
        }

        [Test]
        public void SeviyelerMonotonArtar()
        {
            for (var k = KaliteSeviyesi.Orta; k <= KaliteSeviyesi.Ultra; k++)
            {
                Assert.GreaterOrEqual(GorselAyarlar.MsaaFor(k), GorselAyarlar.MsaaFor(k - 1));
                Assert.GreaterOrEqual(GorselAyarlar.ShadowResFor(k), GorselAyarlar.ShadowResFor(k - 1));
            }
        }

        [Test]
        public void KaliteKaydiVarsayilanUltra()
        {
            Assert.AreEqual((int)KaliteSeviyesi.Ultra, GameSettings.MigrateGraphics(null, null), "ilk açılış");
            Assert.AreEqual((int)KaliteSeviyesi.Ultra, GameSettings.MigrateGraphics(null, 1), "eski 'Yüksek'");
            Assert.AreEqual((int)KaliteSeviyesi.Dusuk, GameSettings.MigrateGraphics(null, 0), "eski 'Düşük' korunur");
            Assert.AreEqual((int)KaliteSeviyesi.Orta, GameSettings.MigrateGraphics(1, 0), "yeni kayıt varsa o geçerli");
            Assert.AreEqual((int)KaliteSeviyesi.Ultra, GameSettings.MigrateGraphics(9, null), "bozuk değer sınırlanır");
            Assert.AreEqual(4, GameSettings.GraphicsNames.Length);
        }

        [Test]
        public void DusukKaliteHafifProfileGecer()
        {
            Assert.AreEqual(0, GameSettings.QualityLevelFor(KaliteSeviyesi.Dusuk));
            Assert.AreEqual(1, GameSettings.QualityLevelFor(KaliteSeviyesi.Ultra));
        }

        [Test]
        public void LavSunagiBloomEnYuksekEsik()
        {
            float lav = RegionInfo.Palette(RegionId.LavSunagi).bloomThreshold;
            Assert.Greater(lav, RegionInfo.Palette(RegionId.KulluOrman).bloomThreshold);
            Assert.Greater(lav, RegionInfo.Palette(RegionId.DonmusMezarlik).bloomThreshold);
        }

        [Test]
        public void PaletAlanlariMantikliAralikta()
        {
            foreach (var r in new[] { RegionId.KulluOrman, RegionId.DonmusMezarlik, RegionId.LavSunagi })
            {
                var p = RegionInfo.Palette(r);
                Assert.That(p.bloomIntensity, Is.InRange(0f, 1f), r + " bloom");
                Assert.That(p.contrast, Is.InRange(-20f, 40f), r + " kontrast");
                Assert.That(p.dofFocus, Is.InRange(14f, 24f), r + " odak");
                Assert.Greater(p.bloomThreshold, 0.8f, r + " eşik");
                // URP ton süzgecini doğrusal uzaya çevirir (1.12 → ~1.29): sapma küçük kalmalı yoksa renk patlar
                foreach (var c in new[] { p.shadowsTint, p.highlightsTint })
                    for (int i = 0; i < 3; i++) Assert.That(c[i], Is.InRange(0.95f, 1.05f), r + " ton süzgeci");
            }
        }

        [Test]
        public void SisKameraHedefiniBogmaz()
        {
            foreach (var r in new[] { RegionId.KulluOrman, RegionId.DonmusMezarlik, RegionId.LavSunagi })
            {
                var p = RegionInfo.Palette(r);
                Assert.That(p.fogDensity, Is.InRange(0.004f, 0.02f), r + " yoğunluk");
                float d = p.fogDensity * 20f;
                Assert.Greater(Mathf.Exp(-d * d), 0.85f, r + ": 20 m'deki oyuncu seçilmeli");
                Assert.That(p.fogHeight, Is.InRange(0.2f, 3f), r + " yer sisi yüksekliği");
            }
        }

        [Test]
        public void YerSisiDokusuDikissizDoser()
        {
            const int n = 128;
            var px = YerSisi.Doku(n);
            Assert.AreEqual(n * n, px.Length);
            // Kenardan sarılan komşu farkı, dokunun içindeki en büyük komşu farkından büyük olmamalı (dikiş yok)
            float inner = 0f, edge = 0f;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n - 1; x++)
            {
                inner = Mathf.Max(inner, Mathf.Abs(px[y * n + x] - px[y * n + x + 1]), Mathf.Abs(px[x * n + y] - px[(x + 1) * n + y]));
            }
            for (int i = 0; i < n; i++)
                edge = Mathf.Max(edge, Mathf.Abs(px[i * n] - px[i * n + n - 1]), Mathf.Abs(px[i] - px[(n - 1) * n + i]));
            Assert.LessOrEqual(edge, inner * 1.2f + 0.01f, $"kenar {edge:0.000} / iç {inner:0.000}");
        }

        [Test]
        public void GunesGolgeAyarlari()
        {
            Assert.That(GorselAyarlar.SunShadowStrength, Is.InRange(0.6f, 1f));
            Assert.That(GorselAyarlar.SunNormalBias, Is.InRange(0.1f, 1f));
            Assert.That(GorselAyarlar.ReflectionProbeSize, Is.GreaterThanOrEqualTo(2f * 150f), "büyütülecek haritayı (yarıçap ~150) kapsamalı");
        }

        [Test]
        public void AcesPozlamaTelafisiVar()
        {
            // ACES koyuları ezer; sahne profili Neutral + 0.6 pozlamaydı, telafi daha yüksek olmalı
            Assert.That(GorselAyarlar.PostExposure, Is.InRange(0.8f, 1.6f));
        }

        [Test]
        public void GolgeMesafesiKameraAlaniniKapsar()
        {
            Assert.GreaterOrEqual(GorselAyarlar.ShadowDistance, 60f);
            Assert.Less(GorselAyarlar.ShadowDistance, GorselAyarlar.FarClip);
        }

        [Test]
        public void DusukKaliteYukuAzaltir()
        {
            var d = KaliteSeviyesi.Dusuk;
            Assert.Less(GorselAyarlar.RenderScaleFor(d), 1f);
            Assert.Less(GorselAyarlar.ShadowDistanceFor(d), GorselAyarlar.ShadowDistance);
            Assert.AreEqual(1, GorselAyarlar.CascadesFor(d));
            Assert.IsFalse(GorselAyarlar.EnemyShadowsFor(d));
            Assert.IsFalse(GorselAyarlar.SmallLightsFor(d));
            Assert.IsFalse(GorselAyarlar.SoftShadowsFor(d));
            Assert.IsTrue(GorselAyarlar.EnemyShadowsFor(KaliteSeviyesi.Ultra));
            for (var k = KaliteSeviyesi.Orta; k <= KaliteSeviyesi.Ultra; k++)
            {
                Assert.GreaterOrEqual(GorselAyarlar.RenderScaleFor(k), GorselAyarlar.RenderScaleFor(k - 1));
                Assert.GreaterOrEqual(GorselAyarlar.ShadowDistanceFor(k), GorselAyarlar.ShadowDistanceFor(k - 1));
                Assert.LessOrEqual(GorselAyarlar.MeshLodThresholdFor(k), GorselAyarlar.MeshLodThresholdFor(k - 1));
            }
        }

        [Test]
        public void IlkAcilistaDonanimaGoreKaliteOnerir()
        {
            Assert.AreEqual(KaliteSeviyesi.Dusuk, GorselAyarlar.Recommended(1024, 4, "Intel(R) UHD Graphics 620"));
            Assert.AreEqual(KaliteSeviyesi.Dusuk, GorselAyarlar.Recommended(8192, 2, "NVIDIA GeForce RTX 3060"));
            Assert.AreEqual(KaliteSeviyesi.Orta, GorselAyarlar.Recommended(3072, 6, "NVIDIA GeForce GTX 1050"));
            Assert.AreEqual(KaliteSeviyesi.Yuksek, GorselAyarlar.Recommended(6144, 8, "NVIDIA GeForce RTX 2060"));
            Assert.AreEqual(KaliteSeviyesi.Ultra, GorselAyarlar.Recommended(12288, 12, "NVIDIA GeForce RTX 4070"));
            Assert.AreEqual(KaliteSeviyesi.Ultra, GorselAyarlar.Recommended(16384, 8, "Intel(R) Arc(TM) A770"));
            Assert.AreEqual((int)KaliteSeviyesi.Dusuk, GameSettings.MigrateGraphics(null, null, KaliteSeviyesi.Dusuk), "kayıt yoksa öneri geçerli");
        }
    }
}
