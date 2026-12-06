using System.Collections.Generic;
using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class YenidenSecEleTestleri
    {
        static Dictionary<SkillId, int> Skills() => new Dictionary<SkillId, int> { { SkillId.Kivilcim, 1 } };

        [Test]
        public void ElenenKartBirDahaGelmez()
        {
            var stats = new PlayerStats();
            var banned = new HashSet<string> { UpgradeOption.ForSkill(SkillId.Kivilcim, 1).Key, UpgradeOption.ForPassive(PassiveId.Guc, 0).Key };
            var rng = new System.Random(3);
            for (int n = 0; n < 1000; n++)
                foreach (var o in UpgradePicker.Pick(Skills(), stats, rng, banned: banned))
                    Assert.IsFalse(banned.Contains(o.Key), o.Title);
        }

        [Test]
        public void EleHavuzuBosaltmaz()
        {
            var stats = new PlayerStats();
            var all = new HashSet<string>();
            foreach (SkillId id in System.Enum.GetValues(typeof(SkillId))) all.Add(UpgradeOption.ForSkill(id, 0).Key);
            foreach (PassiveId id in System.Enum.GetValues(typeof(PassiveId))) all.Add(UpgradeOption.ForPassive(id, 0).Key);
            var list = UpgradePicker.Pick(Skills(), stats, new System.Random(1), banned: all);
            Assert.AreEqual(3, list.Count);
            Assert.IsTrue(list.TrueForAll(o => o.Kind == UpgradeKind.Boon), "hepsi elendiyse kutsama gelir");
            foreach (BoonId id in System.Enum.GetValues(typeof(BoonId))) all.Add("B:" + id);
            var son = UpgradePicker.Pick(Skills(), stats, new System.Random(1), banned: all);
            Assert.AreEqual(1, son.Count);
            Assert.AreEqual(UpgradeKind.Heal, son[0].Kind, "kutsamalar da elendiyse iksir gelir");
        }

        [Test]
        public void AnahtarNadirliktenBagimsiz()
        {
            Assert.AreEqual(UpgradeOption.ForSkill(SkillId.Kivilcim, 2, Rarity.Siradan).Key, UpgradeOption.ForSkill(SkillId.Kivilcim, 2, Rarity.Efsanevi).Key);
            Assert.AreEqual(UpgradeOption.ForSkill(SkillId.Kivilcim, 1).Key, UpgradeOption.ForSkill(SkillId.Kivilcim, 3).Key, "seviye de anahtarı değiştirmez");
            Assert.AreNotEqual(UpgradeOption.ForSkill(SkillId.Kivilcim, 1).Key, UpgradeOption.ForPassive(PassiveId.Guc, 1).Key);
        }

        [Test]
        public void TekKartEkrandakilerleCakismaz()
        {
            var stats = new PlayerStats();
            var rng = new System.Random(5);
            for (int n = 0; n < 300; n++)
            {
                var shown = UpgradePicker.Pick(Skills(), stats, rng);
                var exclude = new HashSet<string>();
                foreach (var o in shown) exclude.Add(o.Key);
                var one = UpgradePicker.PickOne(Skills(), stats, rng, exclude);
                Assert.IsFalse(exclude.Contains(one.Key));
            }
        }

        [Test]
        public void HakNotu()
        {
            Assert.AreEqual("Eleme hakkı: 2     Yeniden seçme: 1", ChoiceRules.RightsNote(2, 1));
            Assert.IsTrue(ChoiceRules.ShowButtons(owned: 1));
            Assert.IsFalse(ChoiceRules.ShowButtons(owned: 0), "geliştirme alınmamışsa düğme yok");
            Assert.IsTrue(ChoiceRules.Usable(ChoiceSource.LevelUp, left: 1));
            Assert.IsFalse(ChoiceRules.Usable(ChoiceSource.LevelUp, left: 0), "hak bitince sönük");
            Assert.IsFalse(ChoiceRules.Usable(ChoiceSource.Treasure, left: 3), "yalnız seviye atlama kartlarında");
        }
    }
}
