using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    /// <summary>Ateş ve Buz Elementali (Harun 2026-12-06): buz olanı Donmuş Mezarlık ara bossu, ateş olanı Lav Sunağı eliti.</summary>
    public class ElementalTestleri
    {
        [Test]
        public void MezarlikAraBossuBuzElementali()
        {
            Assert.AreEqual(EnemyKind.IceElemental, RegionInfo.MiniBossKind(RegionId.DonmusMezarlik));
            Assert.AreEqual("Buz Elementali", RegionInfo.MiniBossName(RegionId.DonmusMezarlik));
            Assert.AreEqual(Color.white, RegionInfo.MiniBossTint(RegionId.DonmusMezarlik), "model zaten buz mavisi, boyanmaz");
        }

        [Test]
        public void BuzElementaliAgAtarYavruDokmez()
        {
            Assert.IsTrue(EnemyRules.AgAtar(EnemyKind.IceElemental));
            Assert.IsTrue(EnemyRules.AgAtar(EnemyKind.Spider));
            Assert.IsFalse(EnemyRules.AgAtar(EnemyKind.FireElemental));
            Assert.AreEqual(0, EnemyRules.SplitInto(EnemyKind.IceElemental, out _, true), "ölünce örümcek yavrusu dökülmez");
            Assert.IsFalse(EnemyRules.IsElite(EnemyKind.IceElemental), "ara boss, sıradan elit değil");
        }

        [Test]
        public void AtesElementaliLavEliti()
        {
            CollectionAssert.Contains(EnemyRules.ElitesOf(RegionId.LavSunagi), EnemyKind.FireElemental);
            CollectionAssert.DoesNotContain(EnemyRules.ElitesOf(RegionId.KulluOrman), EnemyKind.FireElemental);
            CollectionAssert.DoesNotContain(EnemyRules.ElitesOf(RegionId.DonmusMezarlik), EnemyKind.FireElemental);
            Assert.IsTrue(EnemyRules.IsElite(EnemyKind.FireElemental));
        }

        [Test]
        public void AtesElementaliYereVurur()
        {
            Assert.IsTrue(EnemyRules.YereVurur(EnemyKind.FireElemental, false));
            Assert.IsTrue(EnemyRules.YereVurur(EnemyKind.Elite, true), "Ruh Ayısı Devi vurmaya devam eder");
            Assert.IsFalse(EnemyRules.YereVurur(EnemyKind.Elite, false));
            Assert.AreEqual(EnemyRules.BearSlam.FirstDelay, EnemyRules.FirstAttackDelay(EnemyKind.FireElemental));
        }
    }
}
