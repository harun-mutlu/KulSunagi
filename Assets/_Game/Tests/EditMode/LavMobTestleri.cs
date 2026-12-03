using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class LavMobTestleri
    {
        [Test]
        public void BalcikIkiyeBolunurKucukBolunmez()
        {
            Assert.AreEqual(2, EnemyRules.SplitInto(EnemyKind.MagmaSlime, out var c));
            Assert.AreEqual(EnemyKind.MagmaSlimeSmall, c);
            Assert.AreEqual(0, EnemyRules.SplitInto(EnemyKind.MagmaSlimeSmall, out _));
            Assert.AreEqual(0, EnemyRules.SplitInto(EnemyKind.Minion, out _));
            Assert.Greater(EnemyRules.SplitInto(EnemyKind.Spider, out var s), 0);
            Assert.AreEqual(EnemyKind.SpiderSmall, s);
            Assert.AreEqual(8, EnemyRules.SplitInto(EnemyKind.Spider, out _, champion: true), "Örümcek Anası 8 yavru");
        }

        [Test]
        public void KorRuhuBuyuAtar()
        {
            Assert.IsTrue(EnemyRules.IsCaster(EnemyKind.EmberSpirit));
            Assert.IsTrue(EnemyRules.IsCaster(EnemyKind.Mage));
            Assert.IsFalse(EnemyRules.IsCaster(EnemyKind.Minion));
            Assert.AreNotEqual(EnemyRules.CasterBoltColor(EnemyKind.Mage), EnemyRules.CasterBoltColor(EnemyKind.EmberSpirit), "Kor Ruhu ateş rengi atar");
        }

        [Test]
        public void GolemZirhli()
        {
            Assert.AreEqual(0.5f, EnemyRules.ArmorMul(EnemyKind.ObsidianGolem));
            Assert.AreEqual(1f, EnemyRules.ArmorMul(EnemyKind.Minion));
            Assert.AreEqual(0f, EnemyManager.Types[(int)EnemyKind.ObsidianGolem].knockbackMul, "golem itilmez");
        }

        [Test]
        public void KorAkrebiUcPatlamaYagdirir()
        {
            Assert.AreEqual(3, EnemyRules.KorYagmuru.CountFor(EnemyKind.KorAkrebi, false));
            Assert.AreEqual(5, EnemyRules.KorYagmuru.CountFor(EnemyKind.Scorpion, true));
            Assert.AreEqual(0, EnemyRules.KorYagmuru.CountFor(EnemyKind.Scorpion, false), "sıradan akrep yağdırmaz");
            Assert.IsTrue(EnemyRules.IsScorpion(EnemyKind.KorAkrebi));
            Assert.IsTrue(EnemyRules.IsScorpion(EnemyKind.Scorpion));
            Assert.IsTrue(EnemyRules.ScorpionBig(EnemyKind.KorAkrebi, false), "Kor Akrebi geniş vurur");
            Assert.IsFalse(EnemyRules.ScorpionBig(EnemyKind.Scorpion, false));
            // Üç patlamada komşular birleşmez
            float gap = (EnemyRules.KorYagmuru.Offset(1, 0f, 3) - EnemyRules.KorYagmuru.Offset(2, 0f, 3)).magnitude;
            Assert.Greater(gap, EnemyRules.KorYagmuru.Radius * 2f);
        }

        [Test]
        public void KraliceBalcikDoker()
        {
            Assert.AreEqual(EnemyKind.MagmaSlimeSmall, EnemyRules.QueenBrood.Child);
            Assert.AreEqual(4, EnemyRules.QueenBrood.Count);
            Assert.Less(EnemyRules.QueenBrood.Windup, EnemyRules.QueenBrood.Interval);
            Assert.AreEqual(EnemyRules.QueenBrood.FirstDelay, EnemyRules.FirstAttackDelay(EnemyKind.BlightQueen));
            Assert.Less(EnemyRules.FirstAttackDelay(EnemyKind.Minion), 0f, "diğerleri kendi rastgele gecikmesini korur");
        }

        [Test]
        public void BolunmeSinirdaDurur()
        {
            int full = SpawnSchedule.MaxAliveAt(600f) + SwarmSchedule.Headroom;
            Assert.AreEqual(0, EnemyRules.SplitRoom(full, 600f, 2));
            Assert.AreEqual(1, EnemyRules.SplitRoom(full - 1, 600f, 2));
            Assert.AreEqual(2, EnemyRules.SplitRoom(10, 600f, 2));
            Assert.AreEqual(0, EnemyRules.SplitRoom(full + 40, 600f, 2), "sınır aşılmışsa eksiye düşmez");
        }
    }
}
