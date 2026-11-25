using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class EvrimTestleri
    {
        static Dictionary<SkillId, int> One(SkillId id, int level) => new Dictionary<SkillId, int> { [id] = level };

        [Test]
        public void EnUstSeviyeVeEsPasifleEvrimKartiIlkSiradaCikar()
        {
            var s = new PlayerStats();
            s.Apply(EvolutionInfo.Partner(SkillId.Balta));
            for (int seed = 0; seed < 10; seed++)
            {
                var picks = UpgradePicker.Pick(One(SkillId.Balta, SkillInfo.MaxLevel), s, new Random(seed));
                Assert.AreEqual(3, picks.Count);
                Assert.AreEqual(UpgradeKind.Evolution, picks[0].Kind);
                Assert.AreEqual(SkillId.Balta, picks[0].Skill);
                Assert.AreEqual(1, picks.Count(p => p.Kind == UpgradeKind.Evolution));
            }
        }

        [Test]
        public void EsPasifYoksaVeyaSeviyeEksikseEvrimYok()
        {
            var empty = new PlayerStats();
            var partner = new PlayerStats();
            partner.Apply(EvolutionInfo.Partner(SkillId.Balta));
            for (int seed = 0; seed < 10; seed++)
            {
                Assert.IsFalse(UpgradePicker.Pick(One(SkillId.Balta, SkillInfo.MaxLevel), empty, new Random(seed)).Any(p => p.Kind == UpgradeKind.Evolution));
                Assert.IsFalse(UpgradePicker.Pick(One(SkillId.Balta, SkillInfo.MaxLevel - 1), partner, new Random(seed)).Any(p => p.Kind == UpgradeKind.Evolution));
            }
        }

        [Test]
        public void EvrimBirKezOlur()
        {
            var s = new PlayerStats();
            s.Apply(EvolutionInfo.Partner(SkillId.Hancer));
            s.Evolve(SkillId.Hancer);
            var picks = UpgradePicker.Pick(One(SkillId.Hancer, SkillInfo.MaxLevel), s, new Random(1));
            Assert.IsFalse(picks.Any(p => p.Kind == UpgradeKind.Evolution));
        }

        [Test]
        public void HavuzBosEvrimVarsaCanYerineEvrimGelir()
        {
            var s = new PlayerStats();
            foreach (PassiveId id in Enum.GetValues(typeof(PassiveId))) for (int i = 0; i < PlayerStats.PassiveMaxLevel; i++) s.Apply(id);
            var all = Enum.GetValues(typeof(SkillId)).Cast<SkillId>().ToDictionary(id => id, _ => SkillInfo.MaxLevel);
            foreach (var id in all.Keys) if (id != SkillId.Halka) s.Evolve(id);
            var picks = UpgradePicker.Pick(all, s, new Random(2));
            Assert.AreEqual(1, picks.Count);
            Assert.AreEqual(UpgradeKind.Evolution, picks[0].Kind);
            Assert.AreEqual(SkillId.Halka, picks[0].Skill);
        }

        [Test]
        public void EvrimHasarVeBonuslariUygular()
        {
            var s = new PlayerStats();
            s.AddSkillDamage(SkillId.Kivilcim, 0.2f);
            Assert.AreEqual(1.2f, s.SkillDamageMul(SkillId.Kivilcim), 1e-4f);
            Assert.AreEqual(0, s.EvoCount(SkillId.Kivilcim));
            s.Evolve(SkillId.Kivilcim);
            Assert.AreEqual(1.8f, s.SkillDamageMul(SkillId.Kivilcim), 1e-4f);
            Assert.AreEqual(2, s.EvoCount(SkillId.Kivilcim));
            Assert.AreEqual(5, s.EvoPierce(SkillId.Kivilcim));
            Assert.AreEqual(1f, s.EvoCooldown(SkillId.Halka));
            s.Evolve(SkillId.Halka);
            Assert.AreEqual(0.55f, s.EvoCooldown(SkillId.Halka), 1e-4f);
        }

        [Test]
        public void HerSilahinFarkliEsiVeAdiVar()
        {
            var ids = Enum.GetValues(typeof(SkillId)).Cast<SkillId>().ToList();
            Assert.AreEqual(ids.Count, ids.Select(EvolutionInfo.Partner).Distinct().Count());
            Assert.AreEqual(ids.Count, ids.Select(EvolutionInfo.Title).Distinct().Count());
            foreach (var id in ids) Assert.IsFalse(string.IsNullOrEmpty(UpgradeOption.ForEvolution(id).Description));
        }

        [Test]
        public void SonSeviyeKartiEvrimEsiniSoyler()
        {
            var card = UpgradeOption.ForSkill(SkillId.Balta, SkillInfo.MaxLevel - 1);
            StringAssert.Contains("Evrim için: Güç", card.Description);
            StringAssert.DoesNotContain("Evrim", UpgradeOption.ForSkill(SkillId.Balta, 2).Description);
        }

        [Test]
        public void HasarKisaBicim()
        {
            Assert.AreEqual("950", GameUI.Short(950f));
            Assert.AreEqual("1.5K", GameUI.Short(1500f));
            Assert.AreEqual("124K", GameUI.Short(123_600f));
            Assert.AreEqual("2.5M", GameUI.Short(2_500_000f));
        }
    }
}
