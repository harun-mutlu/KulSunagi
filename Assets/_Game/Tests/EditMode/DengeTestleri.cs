using NUnit.Framework;

namespace KulSunagi.Tests
{
    /// <summary>Bot testlerinden sonra yapılan denge ayarları.</summary>
    public class DengeTestleri
    {
        [Test]
        public void BolumdeSonsuzDalgalanmasiYok()
        {
            // İlk 15 dakikada (Bölüm modunun tamamı) Sonsuz'a özel dalgalanma yok
            Assert.AreEqual(1f, SpawnSchedule.EndlessSurge(900f));
            Assert.AreEqual(8.65f, SpawnSchedule.HealthMultiplier(900f), 1e-4f);
            Assert.AreEqual(SpawnSchedule.BaseHealthMultiplier(600f), SpawnSchedule.HealthMultiplier(600f));
            Assert.AreEqual(SpawnSchedule.MaxAlive, SpawnSchedule.MaxAliveAt(900f));
        }

        [Test]
        public void SonsuzOnBesDakikadanSonraSertlesir()
        {
            float t = 1800f;
            Assert.AreEqual(2.8f, SpawnSchedule.EndlessSurge(t), 1e-4f);
            Assert.AreEqual(SpawnSchedule.BaseHealthMultiplier(t) * 2.8f, SpawnSchedule.HealthMultiplier(t), 1e-3f);
            Assert.Greater(SpawnSchedule.MaxAliveAt(t), 480);
            Assert.LessOrEqual(SpawnSchedule.MaxAliveAt(99999f), 560);
            Assert.Greater(SpawnSchedule.DamageMultiplier(1800f) / SpawnSchedule.DamageMultiplier(900f), 1.6f);
        }

        [Test]
        public void SonsuzBossDovusuBosKalmaz()
        {
            Assert.Greater(SpawnSchedule.EndlessBossAdds, 0f);
            Assert.Less(SpawnSchedule.EndlessBossAdds, 0.5f, "boss asıl hedef kalsın");
            Assert.Less(ModeRules.BossHealthScale(2), 2f);
        }

        [Test]
        public void SiradanElitlerinYarisiSandikDusurur()
        {
            int drops = 0;
            for (int n = 1; n <= 10; n++) if (EnemyRules.EliteDropsChest(n)) drops++;
            Assert.AreEqual(5, drops);
            Assert.IsTrue(EnemyRules.EliteDropsChest(1), "ilk elit hep sandık verir");
        }

        [Test]
        public void SilahlarArasiFarkAzaldi()
        {
            // En üst seviyede Yıldırım'ın tek vuruşu, dönen bıçağın 2.5 katından az olsun
            Assert.Less(LightningStats.Damage(6) / BladeStats.Damage(6), 2.5f);
            Assert.GreaterOrEqual(LightningStats.Cooldown(9, 1f), 0.95f);
        }
    }
}
