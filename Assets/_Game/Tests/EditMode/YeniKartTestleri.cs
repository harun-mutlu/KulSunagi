using NUnit.Framework;

namespace KulSunagi.Tests
{
    /// <summary>Oyuncu geri bildirimi "çok az kart": Göktaşı silahı ve beş yeni eşya.</summary>
    public class YeniKartTestleri
    {
        [Test]
        public void GoktasiTablolardaKendiAdiyla()
        {
            Assert.AreEqual("Göktaşı", SkillInfo.Title(SkillId.Meteor));
            Assert.AreEqual(MeteorStats.Damage(3), SkillInfo.Damage(SkillId.Meteor, 3));
            Assert.AreEqual(PassiveId.Yaylanma, EvolutionInfo.Partner(SkillId.Meteor));
            Assert.AreEqual("Yıldız Yağmuru", EvolutionInfo.Title(SkillId.Meteor));
            StringAssert.Contains("taş", SkillInfo.UpgradeLine(SkillId.Meteor, 2, 3));
        }

        [Test]
        public void GoktasiSeviyeyleGuclenir()
        {
            Assert.AreEqual(1, MeteorStats.Count(1));
            Assert.AreEqual(3, MeteorStats.Count(SkillInfo.MaxLevel));
            Assert.Greater(MeteorStats.Damage(6), MeteorStats.Damage(1));
            Assert.GreaterOrEqual(MeteorStats.Cooldown(SkillInfo.MaxLevel, 1f), 1.8f);
            Assert.Greater(MeteorStats.Radius(1, 1.5f), MeteorStats.Radius(1, 1f));
            // Kalkanlı iskeletin önden kalkanı gökten düşen taşı durdurmaz
            Assert.IsFalse(EnemyRules.ShieldBlocks(SkillId.Meteor, 1f));
        }

        [Test]
        public void YeniEsyalarEtkiVerir()
        {
            var s = new PlayerStats();
            float hp = s.MaxHealth, dmg = s.DamageMul;
            s.ApplyItem(ItemId.TitanKemeri);
            Assert.AreEqual(hp + 10f, s.MaxHealth, 1e-4f);
            Assert.AreEqual(dmg + 0.08f, s.DamageMul, 1e-4f);
            s.ApplyItem(ItemId.KemikZirh);
            Assert.Greater(s.Armor, 0f);
            for (int i = 0; i < 5; i++) s.ApplyItem(ItemId.KorKalbi);
            Assert.AreEqual(0.3f, s.KillBlastChance, 1e-4f, "patlama şansı sınırlı");
            foreach (var id in new[] { ItemId.KemikZirh, ItemId.GezginFeneri, ItemId.TitanKemeri, ItemId.KorKalbi, ItemId.FirtinaMuhru })
                Assert.AreNotEqual("Koruyucu Kalkan", ItemInfo.Title(id), id.ToString());
            Assert.AreEqual(Rarity.Efsanevi, ItemInfo.RarityOf(ItemId.FirtinaMuhru));
        }
    }
}
