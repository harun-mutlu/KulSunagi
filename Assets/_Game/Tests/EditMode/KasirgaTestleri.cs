using NUnit.Framework;

namespace KulSunagi.Tests
{
    /// <summary>Kül Kasırgası silahı.</summary>
    public class KasirgaTestleri
    {
        [Test]
        public void KartBilgileri()
        {
            Assert.AreEqual("Kül Kasırgası", SkillInfo.Title(SkillId.Kasirga));
            Assert.AreEqual(TornadoStats.Damage(3), SkillInfo.Damage(SkillId.Kasirga, 3));
            Assert.AreEqual(PassiveId.Miknatis, EvolutionInfo.Partner(SkillId.Kasirga));
            Assert.AreEqual("Kül Hortumu", EvolutionInfo.Title(SkillId.Kasirga));
            Assert.AreEqual(2, EvolutionInfo.CountBonus(SkillId.Kasirga));
            StringAssert.Contains("hortum", SkillInfo.UpgradeLine(SkillId.Kasirga, 2, 3));
            Assert.IsFalse(EnemyRules.ShieldBlocks(SkillId.Kasirga, 1f), "hortum kalkanın etrafından sarar");
        }

        [Test]
        public void SeviyeIleGuclenir()
        {
            Assert.AreEqual(1, TornadoStats.Count(1));
            Assert.AreEqual(3, TornadoStats.Count(SkillInfo.MaxLevel));
            Assert.Greater(TornadoStats.Damage(6), TornadoStats.Damage(1));
            Assert.GreaterOrEqual(TornadoStats.Cooldown(SkillInfo.MaxLevel, 1f), 2.5f);
            Assert.Greater(TornadoStats.Radius(1, 1.5f), TornadoStats.Radius(1, 1f));
        }

        [Test]
        public void SaniyeBasinaHasarGoktasiniEzmez()
        {
            // En üst seviyede tek hedefe saniyedeki hasar, göktaşının saniyedeki alan hasarının iki katını geçmesin
            float tornado = TornadoStats.Damage(6) / TornadoStats.Tick * TornadoStats.Count(6) * TornadoStats.Duration / TornadoStats.Cooldown(6, 1f);
            float meteor = MeteorStats.Damage(6) * MeteorStats.Count(6) / MeteorStats.Cooldown(6, 1f);
            Assert.Less(tornado, meteor * 2f);
        }
    }
}
