using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class YetismeTestleri
    {
        [Test]
        public void GorunurAlanIcindeHizlanmaz()
        {
            Assert.AreEqual(1f, EnemyRules.CatchUp(20f, 25f), 1e-5f);
            Assert.AreEqual(1f, EnemyRules.CatchUp(25f, 25f), 1e-5f, "ekran kenarında hâlâ normal hız");
        }

        [Test]
        public void UzaklastikcaUcKataKadar()
        {
            Assert.AreEqual(3f, EnemyRules.CatchUp(45f, 25f), 1e-4f);
            Assert.AreEqual(3f, EnemyRules.CatchUp(200f, 25f), 1e-4f, "3 kattan fazla değil");
            Assert.That(EnemyRules.CatchUp(35f, 25f), Is.InRange(1.5f, 2.5f));
            Assert.Less(EnemyRules.CatchUp(30f, 25f), EnemyRules.CatchUp(40f, 25f), "yumuşak artış");
        }

        [Test]
        public void BossVeElitHizlanmaz()
        {
            Assert.IsFalse(EnemyRules.CatchUpApplies(EnemyKind.Elite, false));
            Assert.IsFalse(EnemyRules.CatchUpApplies(EnemyKind.Hound, false));
            Assert.IsFalse(EnemyRules.CatchUpApplies(EnemyKind.Minion, true), "şampiyon (ara boss) hızlanmaz");
            Assert.IsTrue(EnemyRules.CatchUpApplies(EnemyKind.Minion, false));
            Assert.IsTrue(EnemyRules.CatchUpApplies(EnemyKind.Archer, false));
        }

        [Test]
        public void BossDonemindeNormalDogumSurer()
        {
            Assert.IsTrue(SpawnSchedule.NormalSpawnsIn(SpawnPhase.Normal));
            Assert.IsTrue(SpawnSchedule.NormalSpawnsIn(SpawnPhase.ElitesOnly));
            Assert.IsTrue(SpawnSchedule.NormalSpawnsIn(SpawnPhase.Boss));
            Assert.IsFalse(SpawnSchedule.NormalSpawnsIn(SpawnPhase.Done));
        }
    }
}
