using System.Collections.Generic;
using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class DusmanTestleri
    {
        static HashSet<EnemyKind> KindsAt(float t)
        {
            var set = new HashSet<EnemyKind>();
            for (int i = 0; i < 1000; i++) set.Add(SpawnSchedule.PickKind(t, i / 1000f));
            return set;
        }

        [Test]
        public void YeniTurlerZamanlaGelir()
        {
            var early = KindsAt(60f);
            Assert.IsFalse(early.Contains(EnemyKind.Exploder));
            Assert.IsFalse(early.Contains(EnemyKind.ShieldBearer));
            Assert.IsFalse(early.Contains(EnemyKind.Archer));
            var late = KindsAt(400f);
            Assert.IsTrue(late.Contains(EnemyKind.Exploder));
            Assert.IsTrue(late.Contains(EnemyKind.ShieldBearer));
            Assert.IsTrue(late.Contains(EnemyKind.Archer));
            Assert.IsTrue(late.Contains(EnemyKind.Minion), "iskeletler hep gelir");
        }

        [Test]
        public void IlkSaniyelerdeYalnizIskelet()
        {
            CollectionAssert.AreEquivalent(new[] { EnemyKind.Minion }, KindsAt(10f));
        }

        [Test]
        public void ElitVeBossRastgeleCikmaz()
        {
            var all = KindsAt(3000f);
            Assert.IsFalse(all.Contains(EnemyKind.Elite));
            Assert.IsFalse(all.Contains(EnemyKind.Boss));
            Assert.IsFalse(all.Contains(EnemyKind.SpiderSmall));
        }

        [Test]
        public void KalkanOndenGelenMermiyiKeser()
        {
            Assert.IsTrue(EnemyRules.ShieldBlocks(SkillId.Kivilcim, 0.9f));
            Assert.IsTrue(EnemyRules.ShieldBlocks(SkillId.Hancer, 0.5f));
            Assert.IsFalse(EnemyRules.ShieldBlocks(SkillId.Kivilcim, -0.5f), "arkadan vuruş");
            Assert.IsFalse(EnemyRules.ShieldBlocks(SkillId.Halka, 1f), "alan silahı");
            Assert.IsFalse(EnemyRules.ShieldBlocks(SkillId.Yildirim, 1f), "gökten düşen");
            Assert.IsFalse(EnemyRules.ShieldBlocks(null, 1f));
            Assert.Less(EnemyRules.ShieldBlock, 0.5f);
        }

        [Test]
        public void PatlayanKurallari()
        {
            Assert.Greater(EnemyRules.BlastRadius, EnemyRules.FuseRange, "fitil başlayınca kaçmak için zaman ve mesafe olmalı");
            Assert.GreaterOrEqual(EnemyRules.FuseTime, 0.7f);
        }
    }
}
