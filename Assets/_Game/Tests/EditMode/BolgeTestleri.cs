using System;
using System.Linq;
using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class BolgeTestleri
    {
        [Test]
        public void BolumdeUcBolgeSirayla()
        {
            Assert.AreEqual(RegionId.KulluOrman, RegionInfo.At(RunMode.Bolum, 0));
            Assert.AreEqual(RegionId.DonmusMezarlik, RegionInfo.At(RunMode.Bolum, 1));
            Assert.AreEqual(RegionId.LavSunagi, RegionInfo.At(RunMode.Bolum, 2));
            Assert.AreEqual(RegionId.LavSunagi, RegionInfo.At(RunMode.Bolum, 5));
        }

        [Test]
        public void SonsuzdaBolgelerDonguyleTekrarlar()
        {
            Assert.AreEqual(RegionId.KulluOrman, RegionInfo.At(RunMode.Sonsuz, 3));
            Assert.AreEqual(RegionId.LavSunagi, RegionInfo.At(RunMode.Sonsuz, 5));
            Assert.AreEqual(1, RegionInfo.Loop(2));
            Assert.AreEqual(2, RegionInfo.Loop(3));
        }

        [Test]
        public void PortalKurallari()
        {
            // Bölüm: iki ara boss portal açar, Kemik Lordu açmaz (zafer), son bölgede ara boss da açmaz
            Assert.IsTrue(RegionInfo.OpensPortal(RunMode.Bolum, 0, false));
            Assert.IsTrue(RegionInfo.OpensPortal(RunMode.Bolum, 1, false));
            Assert.IsFalse(RegionInfo.OpensPortal(RunMode.Bolum, 2, false));
            Assert.IsFalse(RegionInfo.OpensPortal(RunMode.Bolum, 0, true));
            // Sonsuz: her boss ve ara boss
            Assert.IsTrue(RegionInfo.OpensPortal(RunMode.Sonsuz, 7, true));
            Assert.IsTrue(RegionInfo.OpensPortal(RunMode.Sonsuz, 7, false));
        }

        [Test]
        public void BolumAraBosslariBolgeleriKapatir()
        {
            // Bölüm: her bölge yaklaşık 5 dakika, Kemik Lordu son bölgede
            Assert.AreEqual(ModeRules.StageLength, ModeRules.MiniBossTime(RunMode.Bolum, 1) + ModeRules.StageMiniBoss);
            Assert.AreEqual(RegionInfo.Count - 1, ModeRules.StageMiniBossCount);
        }

        [Test]
        public void SonrakiBolgelerDahaZor()
        {
            Assert.AreEqual(1f, RegionInfo.HealthMul(RegionId.KulluOrman));
            Assert.Greater(RegionInfo.HealthMul(RegionId.DonmusMezarlik), 1f);
            Assert.Greater(RegionInfo.HealthMul(RegionId.LavSunagi), RegionInfo.HealthMul(RegionId.DonmusMezarlik));
            Assert.Less(RegionInfo.SpeedMul(RegionId.DonmusMezarlik), 1f);
        }

        [Test]
        public void HerBolgeninAdiVePaletiFarkli()
        {
            var all = Enum.GetValues(typeof(RegionId)).Cast<RegionId>().ToList();
            Assert.AreEqual(RegionInfo.Count, all.Count);
            Assert.AreEqual(all.Count, all.Select(RegionInfo.Name).Distinct().Count());
            Assert.AreEqual(all.Count, all.Select(RegionInfo.MiniBossName).Distinct().Count());
            Assert.AreEqual(all.Count, all.Select(r => RegionInfo.Palette(r).fog).Distinct().Count());
        }
    }
}
