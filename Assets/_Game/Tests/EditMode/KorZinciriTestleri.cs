using NUnit.Framework;

namespace KulSunagi.Tests
{
    /// <summary>Kor Zinciri silahı.</summary>
    public class KorZinciriTestleri
    {
        [Test]
        public void KartBilgileri()
        {
            Assert.AreEqual("Kor Zinciri", SkillInfo.Title(SkillId.Zincir));
            Assert.AreEqual(ChainStats.Damage(3), SkillInfo.Damage(SkillId.Zincir, 3));
            Assert.AreEqual(PassiveId.Talih, EvolutionInfo.Partner(SkillId.Zincir));
            Assert.AreEqual("Ejder Zinciri", EvolutionInfo.Title(SkillId.Zincir));
            Assert.AreEqual(3, EvolutionInfo.CountBonus(SkillId.Zincir));
            StringAssert.Contains("sekme", SkillInfo.UpgradeLine(SkillId.Zincir, 1, 2));
            Assert.IsFalse(EnemyRules.ShieldBlocks(SkillId.Zincir, 1f), "zincir kalkanın arkasına seker");
        }

        [Test]
        public void SeviyeIleGuclenir()
        {
            Assert.AreEqual(6, ChainStats.Hops(1));
            Assert.AreEqual(4 + 2 * SkillInfo.MaxLevel, ChainStats.Hops(SkillInfo.MaxLevel));
            Assert.Greater(ChainStats.Damage(6), ChainStats.Damage(1));
            Assert.AreEqual(1, ChainStats.Zincirler(1));
            Assert.AreEqual(3, ChainStats.Zincirler(6));
            Assert.Less(ChainStats.Cooldown(6, 1f), ChainStats.Cooldown(1, 1f));
            Assert.GreaterOrEqual(ChainStats.Cooldown(SkillInfo.MaxLevel, 0.5f), 0.35f);
        }

        [Test]
        public void SekmelerZayiflarAmaSifirlanmaz()
        {
            Assert.AreEqual(1f, ChainStats.Falloff(0), 1e-5f);
            for (int h = 1; h < 12; h++) Assert.LessOrEqual(ChainStats.Falloff(h), ChainStats.Falloff(h - 1));
            Assert.AreEqual(0.6f, ChainStats.Falloff(20), 1e-5f);
        }

        [Test]
        public void SaniyeBasinaHasarGoktasiniEzmez()
        {
            // Bütün sekmeler isabet etse bile saniyedeki toplam hasar, göktaşının tek kümeye düşen hasarının 20 katını geçmesin
            // (2026-12-03 kukla ölçümü: göktaşı alan hasarıyla kalabalıkta birçok hedefe birden vurur, eski 2 kat sınırı zinciri kalabalıkta 10 kat geride bırakıyordu)
            // (2026-12-06 bot sürü ölçümü: 16 sekmeyle bile zincir göktaşının altıda biri kadar keser; kâğıt üstündeki sınır 20 kata çıktı)
            float total = 0f;
            int hops = ChainStats.Hops(6) + EvolutionInfo.CountBonus(SkillId.Zincir);
            for (int h = 0; h < hops; h++) total += ChainStats.Damage(6) * ChainStats.Falloff(h);
            float chain = total / ChainStats.Cooldown(6, 1f);
            float meteor = MeteorStats.Damage(6) * MeteorStats.Count(6) / MeteorStats.Cooldown(6, 1f);
            Assert.Less(chain, meteor * 20f);
        }
    }
}
