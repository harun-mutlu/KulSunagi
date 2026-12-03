using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    public class BossTestleri
    {
        [Test]
        public void BolumFinalBosslariDahaDayanikli()
        {
            Assert.AreEqual(1f, ModeRules.StageBossHealthMul(RunMode.Sonsuz, BossKind.KemikLordu));
            Assert.AreEqual(1f, ModeRules.StageBossHealthMul(RunMode.Sonsuz, BossKind.KulEjderhasi));
            Assert.Greater(ModeRules.StageBossHealthMul(RunMode.Bolum, BossKind.KemikLordu), 1.5f);
            Assert.Greater(ModeRules.StageBossHealthMul(RunMode.Bolum, BossKind.KulEjderhasi), 1.5f);
        }

        [Test]
        public void BolumdeMagmaDeviSonraEjderha()
        {
            Assert.AreEqual(BossKind.MagmaDevi, ModeRules.BossKindAt(RunMode.Bolum, 0, RegionId.LavSunagi));
            Assert.AreEqual(BossKind.KulEjderhasi, ModeRules.BossKindAt(RunMode.Bolum, 1, RegionId.LavSunagi));
            Assert.IsFalse(ModeRules.BossEndsRun(RunMode.Bolum, 1), "Magma Devi düşünce ejderha gelir");
            Assert.IsTrue(ModeRules.BossEndsRun(RunMode.Bolum, 2), "ejderha düşünce zafer");
            Assert.IsFalse(ModeRules.IsFinalBoss(RunMode.Bolum, 0));
            Assert.IsTrue(ModeRules.IsFinalBoss(RunMode.Bolum, 1));
        }

        [Test]
        public void SonsuzdaBosslarSirayla()
        {
            Assert.AreEqual(BossKind.KemikLordu, ModeRules.BossKindAt(RunMode.Sonsuz, 0, RegionId.KulluOrman));
            Assert.AreEqual(BossKind.KulEjderhasi, ModeRules.BossKindAt(RunMode.Sonsuz, 1, RegionId.KulluOrman));
            Assert.AreEqual(BossKind.KemikLordu, ModeRules.BossKindAt(RunMode.Sonsuz, 2, RegionId.KulluOrman));
            Assert.IsFalse(ModeRules.BossEndsRun(RunMode.Sonsuz, 5));
            Assert.IsFalse(ModeRules.IsFinalBoss(RunMode.Sonsuz, 1));
        }

        [Test]
        public void BossAdlariFarkli()
        {
            Assert.AreNotEqual(ModeRules.BossTitle(BossKind.KemikLordu), ModeRules.BossTitle(BossKind.KulEjderhasi));
            Assert.AreEqual("Kül Ejderhası", ModeRules.BossTitle(BossKind.KulEjderhasi));
        }

        [Test]
        public void EjderhaBossSayilir()
        {
            Assert.IsTrue(EnemyRules.IsBoss(EnemyKind.Boss));
            Assert.IsTrue(EnemyRules.IsBoss(EnemyKind.Dragon));
            Assert.IsFalse(EnemyRules.IsBoss(EnemyKind.Elite));
            Assert.Greater(EnemyRules.ContactCooldown(EnemyKind.Dragon, false), 0.9f);
        }

        [Test]
        public void NefesKonisi()
        {
            var o = Vector3.zero;
            var f = Vector3.forward;
            Assert.IsTrue(DragonRules.InBreath(o, f, new Vector3(0, 0, 6)));
            Assert.IsTrue(DragonRules.InBreath(o, f, new Vector3(2, 0, 8)), "koninin içinde, hafif yanda");
            Assert.IsFalse(DragonRules.InBreath(o, f, new Vector3(6, 0, 3)), "yanında: dışarıda");
            Assert.IsFalse(DragonRules.InBreath(o, f, new Vector3(0, 0, -3)), "arkasında");
            Assert.IsFalse(DragonRules.InBreath(o, f, new Vector3(0, 0, DragonRules.BreathRange + 1f)), "menzil dışı");
        }

        [Test]
        public void SaldiriSecimi()
        {
            Assert.AreEqual(DragonAttack.Tail, DragonRules.Pick(3f, 0));
            Assert.AreEqual(DragonAttack.Rain, DragonRules.Pick(16f, 0), "uzaktaysan gökten yağar");
            Assert.IsTrue(DragonRules.CanAttack(DragonRules.BreathRange + 3f), "yağmur menzili nefesten uzun");
            Assert.IsFalse(DragonRules.CanAttack(DragonRules.AttackReach + 1f), "çok uzaktaysan koşarak kaçabilirsin");
            Assert.AreNotEqual(DragonRules.Pick(9f, 0), DragonRules.Pick(9f, 1), "orta mesafede sırayla");
        }

        [Test]
        public void EjderhaOnBesteTekHamledeOldurmez()
        {
            // 15:00'te 150 canlı bir kahraman hiçbir tek saldırıda ölmemeli (nefes: dokunulmazlıkla en fazla birkaç tik)
            float k = SpawnSchedule.DamageMultiplier(900f) / SpawnSchedule.DamageMultiplier(240f);
            int ticks = Mathf.CeilToInt(DragonRules.BreathDuration / Mathf.Max(DragonRules.BreathTick, RunManager.PlayerInvulnerability));
            Assert.Less(DragonRules.BreathDamage * k * ticks, 150f * 0.6f);
            Assert.Less(DragonRules.RainDamage * k, 150f * 0.4f);
            Assert.Less(DragonRules.TailDamage * k, 150f * 0.45f);
            Assert.GreaterOrEqual(DragonRules.RainWindup, 1.1f, "işaretten kaçacak zaman");
            Assert.GreaterOrEqual(DragonRules.BreathWindup, 0.9f);
        }
    }
}
