using System;
using System.Linq;
using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class AraBossTestleri
    {
        [Test]
        public void HerBolgeninAraBossuFarkliTur()
        {
            var kinds = Enum.GetValues(typeof(RegionId)).Cast<RegionId>().Select(RegionInfo.MiniBossKind).ToList();
            Assert.AreEqual(kinds.Count, kinds.Distinct().Count());
            Assert.AreEqual(EnemyKind.Elite, RegionInfo.MiniBossKind(RegionId.KulluOrman));
            Assert.AreEqual(EnemyKind.IceElemental, RegionInfo.MiniBossKind(RegionId.DonmusMezarlik));
            Assert.AreEqual(EnemyKind.MagmaGiant, RegionInfo.MiniBossKind(RegionId.LavSunagi));
        }

        [Test]
        public void AraBosslarBuyuk()
        {
            foreach (RegionId r in Enum.GetValues(typeof(RegionId)))
                Assert.Greater(ModeRules.MiniBossScaleFor(RegionInfo.MiniBossKind(r)), 1.4f);
        }

        [Test]
        public void SampiyonlarAgirVurur()
        {
            Assert.GreaterOrEqual(EnemyRules.ContactCooldown(EnemyKind.Spider, true), 1f, "dev örümcek her karede vurmasın");
            Assert.AreEqual(0f, EnemyRules.ContactCooldown(EnemyKind.Spider, false));
        }

        [Test]
        public void OrumcekAnasiYavruDoker()
        {
            Assert.Greater(ModeRules.BroodCount, 1);
            Assert.GreaterOrEqual(ModeRules.BroodInterval, 4f);
        }

        [Test]
        public void KorAkrebiDahaGenisVurur()
        {
            Assert.Greater(EnemyRules.ScorpionReach(true), EnemyRules.ScorpionReach(false));
            Assert.LessOrEqual(EnemyRules.ScorpionSlamMul(true), 1f, "şampiyon zaten elit hasarıyla vuruyor");
        }
    }
}
