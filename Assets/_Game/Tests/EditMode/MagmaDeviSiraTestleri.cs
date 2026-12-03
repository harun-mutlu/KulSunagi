using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    public class MagmaDeviSiraTestleri
    {
        [Test]
        public void BolumSonuMagmaDeviSonraEjderha([Values] RegionId r)
        {
            Assert.AreEqual(BossKind.MagmaDevi, ModeRules.BossKindAt(RunMode.Bolum, 0, r));
            Assert.AreEqual(BossKind.KulEjderhasi, ModeRules.BossKindAt(RunMode.Bolum, 1, r));
        }

        [Test]
        public void SonsuzdaLordSirasiLavdaMagmaDevi()
        {
            Assert.AreEqual(BossKind.MagmaDevi, ModeRules.BossKindAt(RunMode.Sonsuz, 0, RegionId.LavSunagi));
            Assert.AreEqual(BossKind.KemikLordu, ModeRules.BossKindAt(RunMode.Sonsuz, 0, RegionId.DonmusMezarlik));
            Assert.AreEqual(BossKind.KulEjderhasi, ModeRules.BossKindAt(RunMode.Sonsuz, 1, RegionId.LavSunagi));
            Assert.AreEqual(BossKind.MagmaDevi, ModeRules.BossKindAt(RunMode.Sonsuz, 2, RegionId.LavSunagi), "sıra numarası korunur");
            Assert.AreEqual(BossKind.KulEjderhasi, ModeRules.BossKindAt(RunMode.Sonsuz, 3, RegionId.LavSunagi));
        }

        [Test]
        public void MagmaDeviLordOlceginiAlir()
        {
            Assert.AreEqual(ModeRules.BossHealthBuff(BossKind.KemikLordu), ModeRules.BossHealthBuff(BossKind.MagmaDevi));
            Assert.AreEqual(ModeRules.StageBossHealthMul(RunMode.Bolum, BossKind.KemikLordu), ModeRules.StageBossHealthMul(RunMode.Bolum, BossKind.MagmaDevi));
            Assert.AreEqual(ModeRules.BossSize(BossKind.KemikLordu), ModeRules.BossSize(BossKind.MagmaDevi));
            Assert.AreEqual("Magma Devi", ModeRules.BossTitle(BossKind.MagmaDevi));
        }

        [Test]
        public void BossTuruDusmanTuru()
        {
            Assert.AreEqual(EnemyKind.MagmaGiant, ModeRules.EnemyKindOf(BossKind.MagmaDevi));
            Assert.AreEqual(EnemyKind.Dragon, ModeRules.EnemyKindOf(BossKind.KulEjderhasi));
            Assert.AreEqual(EnemyKind.Boss, ModeRules.EnemyKindOf(BossKind.KemikLordu));
        }

        [Test]
        public void LavAraBossuMagmaDevi()
        {
            Assert.AreEqual(EnemyKind.MagmaGiant, RegionInfo.MiniBossKind(RegionId.LavSunagi));
            Assert.AreEqual("Magma Devi", RegionInfo.MiniBossName(RegionId.LavSunagi));
            Assert.AreEqual(Color.white, RegionInfo.MiniBossTint(RegionId.LavSunagi));
            Assert.AreEqual(ModeRules.MiniBossScale, ModeRules.MiniBossScaleFor(EnemyKind.MagmaGiant));
        }
    }
}
