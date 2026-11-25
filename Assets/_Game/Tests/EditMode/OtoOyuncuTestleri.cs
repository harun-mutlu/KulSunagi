using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    public class OtoOyuncuTestleri
    {
        [Test]
        public void EvrimHerZamanSecilir()
        {
            var opts = new[]
            {
                UpgradeOption.ForPassive(PassiveId.Guc, 0, Rarity.Efsanevi),
                UpgradeOption.ForEvolution(SkillId.Kivilcim),
                UpgradeOption.ForSkill(SkillId.Bicak, 3, Rarity.Destansi),
            };
            Assert.AreEqual(1, OtoOyuncu.Best(opts, null));
        }

        [Test]
        public void SahipOlunanSilahYenisindenOnce()
        {
            var opts = new[]
            {
                UpgradeOption.ForSkill(SkillId.Halka, 0),
                UpgradeOption.ForSkill(SkillId.Kivilcim, 2),
                UpgradeOption.ForPassive(PassiveId.Dayaniklilik, 0),
            };
            Assert.AreEqual(1, OtoOyuncu.Best(opts, null));
        }

        [Test]
        public void CanDoluykenIyilesmeSecilmez()
        {
            var opts = new[] { UpgradeOption.Heal(), UpgradeOption.ForPassive(PassiveId.Talih, 0) };
            Assert.AreEqual(1, OtoOyuncu.Best(opts, null));
        }

        [Test]
        public void EsyaVeKutsamadaNadirOlanSecilir()
        {
            var opts = new[] { UpgradeOption.ForBoon(BoonId.Hiz, Rarity.Siradan), UpgradeOption.ForBoon(BoonId.Alan, Rarity.Efsanevi) };
            Assert.AreEqual(1, OtoOyuncu.Best(opts, null));
        }

        [Test]
        public void TehlikeBolgesiIsaretlenirVeSuresiDolar()
        {
            DangerZones.Clear();
            DangerZones.Mark(new Vector3(3f, 5f, 4f), 2f, 10f);
            var list = DangerZones.Active();
            Assert.AreEqual(1, list.Count);
            Assert.AreEqual(0f, list[0].pos.y, "yükseklik düzlenir");
            DangerZones.Mark(Vector3.zero, 1f, -10f);
            Assert.AreEqual(1, DangerZones.Active().Count, "süresi geçmiş bölge atılır");
            DangerZones.Clear();
        }
    }
}
