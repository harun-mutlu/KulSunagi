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
        public void SuruTamHizlanir()
        {
            Assert.AreEqual(3f, EnemyRules.CatchUpFor(EnemyKind.Minion, false, 200f, 25f), 1e-4f);
            Assert.AreEqual(3f, EnemyRules.CatchUpFor(EnemyKind.Archer, false, 200f, 25f), 1e-4f);
        }

        [Test]
        public void AraBossSurudenAzHizlanir()
        {
            // Harun 2026-12-06: kaçınca ara bosslar çok geride kalıyor, mob kadar olmasa da hızlansınlar
            foreach (var (kind, champ) in new[] { (EnemyKind.Elite, false), (EnemyKind.Hound, false), (EnemyKind.ForestTroll, false), (EnemyKind.Minion, true) })
            {
                Assert.AreEqual(EnemyRules.EliteCatchUpMax, EnemyRules.CatchUpFor(kind, champ, 200f, 25f), 1e-4f, kind + " şampiyon=" + champ);
                Assert.AreEqual(1f, EnemyRules.CatchUpFor(kind, champ, 20f, 25f), 1e-5f, "ekranda kendi temposunda");
            }
            Assert.That(EnemyRules.EliteCatchUpMax, Is.GreaterThan(1.5f).And.LessThan(EnemyRules.CatchUpMax));
            Assert.Less(EnemyRules.CatchUpFor(EnemyKind.Elite, false, 35f, 25f), EnemyRules.CatchUpFor(EnemyKind.Minion, false, 35f, 25f));
        }

        [Test]
        public void BossHizlanmaz()
        {
            Assert.AreEqual(1f, EnemyRules.CatchUpFor(EnemyKind.Boss, false, 200f, 25f), 1e-5f);
            Assert.AreEqual(1f, EnemyRules.CatchUpFor(EnemyKind.MagmaGiant, false, 200f, 25f), 1e-5f);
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
