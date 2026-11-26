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
        public void DoluEsyaTekrarCikmaz()
        {
            var rng = new System.Random(7);
            var inv = new Inventory();
            foreach (var id in ItemInfo.All) for (int k = 0; k < ItemInfo.MaxStack; k++) if (id != ItemId.Arbalet) inv.Add(id);
            for (int i = 0; i < 200; i++)
                Assert.AreEqual(ItemId.Arbalet, ItemInfo.Roll(rng, 0f, inv.Count), "yalnız boş yeri olan eşya çıkar");
            for (int k = 0; k < ItemInfo.MaxStack; k++) inv.Add(ItemId.Arbalet);
            Assert.IsNull(ItemInfo.Roll(rng, 0f, inv.Count), "hepsi doluysa eşya yok");
        }

        [Test]
        public void SunaklarBolgeyeYayilir()
        {
            var slots = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < 8; i++) slots.Add(Altar.SlotOf(i, 8));
            Assert.AreEqual(8, slots.Count, "her sunağın ayrı sırası var");
            Assert.Less(Altar.WakeDelay(0), 15f, "ilk sunak hemen uyanır");
            Assert.Less(Altar.WakeDelay(7), 150f, "sonuncusu bölgenin ilk yarısında uyanır");
            Assert.Greater(Altar.WakeDelay(7), 100f, "hepsi aynı anda değil");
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
