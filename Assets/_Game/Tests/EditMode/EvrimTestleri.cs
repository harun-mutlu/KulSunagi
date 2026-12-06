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
        public void EnUstSeviyedeBileSeviyeKartindaEvrimCikmaz()
        {
            var s = new PlayerStats();
            for (int seed = 0; seed < 10; seed++)
            {
                var picks = UpgradePicker.Pick(One(SkillId.Balta, SkillInfo.MaxLevel), s, new Random(seed));
                Assert.AreEqual(3, picks.Count);
                Assert.IsFalse(picks.Any(p => p.Kind == UpgradeKind.Evolution));
            }
        }

        [Test]
        public void SeviyeEksikseEvrimYok()
        {
            var s = new PlayerStats();
            for (int seed = 0; seed < 10; seed++)
                Assert.IsFalse(UpgradePicker.Pick(One(SkillId.Balta, SkillInfo.MaxLevel - 1), s, new Random(seed)).Any(p => p.Kind == UpgradeKind.Evolution));
        }

        [Test]
        public void EvrimBirKezOlur()
        {
            var s = new PlayerStats();
            s.Evolve(SkillId.Hancer);
            var picks = UpgradePicker.Pick(One(SkillId.Hancer, SkillInfo.MaxLevel), s, new Random(1));
            Assert.IsFalse(picks.Any(p => p.Kind == UpgradeKind.Evolution));
        }

        [Test]
        public void HavuzBosEvrimHazirOlsaBileUcKutsamaGelir()
        {
            var s = new PlayerStats();
            foreach (PassiveId id in Enum.GetValues(typeof(PassiveId))) for (int i = 0; i < PlayerStats.PassiveMaxLevel; i++) s.Apply(id);
            var all = Enum.GetValues(typeof(SkillId)).Cast<SkillId>().ToDictionary(id => id, _ => SkillInfo.MaxLevel);
            foreach (var id in all.Keys) if (id != SkillId.Halka) s.Evolve(id);
            var picks = UpgradePicker.Pick(all, s, new Random(2));
            Assert.AreEqual(3, picks.Count);
            Assert.IsTrue(picks.All(p => p.Kind == UpgradeKind.Boon));
            Assert.AreEqual(3, picks.Select(p => p.Boon).Distinct().Count());
            Assert.IsFalse(picks.Any(p => p.Boon == BoonId.Atilma));
            var ban = new HashSet<string> { "B:" + BoonId.Hasar, "B:" + BoonId.Can };
            for (int seed = 0; seed < 30; seed++)
                Assert.IsFalse(UpgradePicker.Pick(all, s, new Random(seed), banned: ban).Any(p => ban.Contains(p.Key)), "elenen kutsama gelmez");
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
        public void KartlardaEsPasifYazmaz()
        {
            StringAssert.DoesNotContain("Evrim için", UpgradeOption.ForSkill(SkillId.Balta, SkillInfo.MaxLevel - 1).Description);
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
