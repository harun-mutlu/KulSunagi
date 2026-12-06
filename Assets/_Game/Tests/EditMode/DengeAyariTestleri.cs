using NUnit.Framework;

namespace KulSunagi.Tests
{
    /// <summary>Yol haritası 9. adım: silah ve kart dengesi (2026-12-03 ölçümü, 2026-12-06 bot dengesi).</summary>
    public class DengeAyariTestleri
    {
        [Test]
        public void ZayiflayanVeGuclenenSilahlar()
        {
            for (int l = 1; l <= 6; l++)
            {
                Assert.AreEqual((10f + 6f * l) * 0.8f, ShockStats.Damage(l), 1e-3f, "Şok Halkası %20 zayıf");
                Assert.AreEqual((20f + 7.5f * l) * 0.72f, LightningStats.Damage(l), 1e-3f, "Yıldırım sürüde çok kesiyordu");
                Assert.AreEqual((4f + 2.5f * l) * 2f, FlameStats.Damage(l), 1e-3f, "Alev Çemberi 2 kat");
                Assert.AreEqual((14f + 5f * l) * 2.6f, ChainStats.Damage(l), 1e-3f, "Kor Zinciri 2,6 kat");
                Assert.AreEqual(4 + 2 * l, ChainStats.Hops(l), "Kor Zinciri kalabalıkta daha çok seker");
                Assert.AreEqual(System.Math.Max(0.7f, 1.6f - 0.15f * l), ChainStats.Cooldown(l, 1f), 1e-4f);
                Assert.AreEqual((9f + 4f * l) * 1.6f, SparkBoltStats.Damage(l), 1e-3f, "Kıvılcım Oku 10. dakika düşmanını düşürsün");
                Assert.AreEqual((16f + 7.5f * l) * 0.68f, AxeStats.Damage(l), 1e-3f, "Balta sürüde en çok kesiyordu");
                Assert.AreEqual((7f + 4.5f * l) * 0.8f, BladeStats.Damage(l), 1e-3f, "Dönen Bıçaklar %20 zayıf");
                Assert.AreEqual((6f + 3f * l) * 1.6f, DaggerStats.Damage(l), 1e-3f, "Hançer Yağmuru: az ama güçlü hançer");
            }
        }

        [Test]
        public void EtkisizKartlarIkiKati()
        {
            Assert.AreEqual(0.10f, PlayerStats.BaseAmount(PassiveId.Keskinlik), 1e-5f);
            Assert.AreEqual(0.24f, PlayerStats.BaseAmount(PassiveId.Bilgelik), 1e-5f);
            Assert.AreEqual(0.30f, PlayerStats.BaseAmount(PassiveId.Yaylanma), 1e-5f);
            Assert.AreEqual(0.30f, PlayerStats.BaseAmount(PassiveId.UzunAtlayis), 1e-5f);
        }
    }
}
