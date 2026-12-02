using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class YuvaTestleri
    {
        static Dictionary<SkillId, int> Weapons(int n, int level = 1) =>
            Enum.GetValues(typeof(SkillId)).Cast<SkillId>().Take(n).ToDictionary(id => id, _ => level);

        [Test]
        public void TabanDortYuva()
        {
            Assert.AreEqual(4, YuvaKurallari.Taban);
            Assert.AreEqual(4, YuvaKurallari.Acik(0, 11));
            Assert.AreEqual(4, YuvaKurallari.Acik(3, 11));
            Assert.AreEqual(5, YuvaKurallari.Acik(4, 11), "4 evrim: 5. yuva");
            Assert.AreEqual(6, YuvaKurallari.Acik(5, 11), "5. de evrimleşince 6. yuva");
            Assert.AreEqual(11, YuvaKurallari.Acik(11, 11), "tür sayısını aşmaz");
        }

        [Test]
        public void DortSilahVarkenYeniSilahGelmez()
        {
            var four = Weapons(4);
            var s = new PlayerStats();
            for (int seed = 0; seed < 80; seed++)
                foreach (var o in UpgradePicker.Pick(four, s, new Random(seed)))
                    if (o.Kind == UpgradeKind.Skill) Assert.IsTrue(four.ContainsKey(o.Skill), $"yeni silah çıktı: {o.Skill}");
        }

        [Test]
        public void DortSilahEvrimleseninceBesinciSilahGelebilir()
        {
            var four = Weapons(4, SkillInfo.MaxLevel);
            var s = new PlayerStats();
            foreach (var id in four.Keys) s.Evolve(id);
            bool newOne = false;
            for (int seed = 0; seed < 200 && !newOne; seed++)
                newOne = UpgradePicker.Pick(four, s, new Random(seed)).Any(o => o.Kind == UpgradeKind.Skill && !four.ContainsKey(o.Skill));
            Assert.IsTrue(newOne);
        }

        [Test]
        public void DortPasifVarkenYeniPasifGelmez()
        {
            var s = new PlayerStats();
            var own = new[] { PassiveId.Guc, PassiveId.Zirh, PassiveId.Talih, PassiveId.Miknatis };
            foreach (var p in own) s.Apply(p);
            for (int seed = 0; seed < 80; seed++)
                foreach (var o in UpgradePicker.Pick(Weapons(1), s, new Random(seed)))
                    if (o.Kind == UpgradeKind.Passive) CollectionAssert.Contains(own, o.Passive);
        }

        [Test]
        public void DortPasifEvrimleseninceBesinciPasifGelebilir()
        {
            var s = new PlayerStats();
            var own = new[] { PassiveId.Guc, PassiveId.Zirh, PassiveId.Talih, PassiveId.Miknatis };
            foreach (var p in own) { for (int i = 0; i < PlayerStats.PassiveMaxLevel; i++) s.Apply(p); s.Evolve(p); }
            Assert.AreEqual(5, YuvaKurallari.Pasif(s));
            bool newOne = false;
            for (int seed = 0; seed < 200 && !newOne; seed++)
                newOne = UpgradePicker.Pick(Weapons(1), s, new Random(seed)).Any(o => o.Kind == UpgradeKind.Passive && !own.Contains(o.Passive));
            Assert.IsTrue(newOne);
        }

        [Test]
        public void AtilganlikHicGelmezVeEtkisiYok()
        {
            var s = new PlayerStats();
            for (int seed = 0; seed < 300; seed++)
                Assert.IsFalse(UpgradePicker.Pick(Weapons(1), s, new Random(seed)).Any(o => o.Kind == UpgradeKind.Passive && o.Passive == PassiveId.Atilganlik));
            Assert.IsFalse(s.Apply(PassiveId.Atilganlik));
            Assert.AreEqual(1f, s.DashCooldownMul);
        }
    }
}
