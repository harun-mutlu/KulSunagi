using System.Collections.Generic;
using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class KurtVeEsyaTestleri
    {
        static HashSet<EnemyKind> KindsAt(float t)
        {
            var set = new HashSet<EnemyKind>();
            for (int i = 0; i < 1000; i++) set.Add(SpawnSchedule.PickKind(RegionId.KulluOrman, t, i / 1000f));
            return set;
        }

        [Test]
        public void KurtSovalyeAltinciDakikadanSonraGelir()
        {
            Assert.IsFalse(KindsAt(EnemyRules.KnightFrom - 10f).Contains(EnemyKind.Knight));
            Assert.IsTrue(KindsAt(EnemyRules.KnightFrom + 10f).Contains(EnemyKind.Knight));
            Assert.IsTrue(KindsAt(EnemyRules.KnightFrom + 10f).Contains(EnemyKind.Minion), "iskeletler yine gelir");
        }

        [Test]
        public void KurtSovalyeYalnizOrtaMesafedeHucumEder()
        {
            Assert.IsTrue(EnemyRules.KnightCanCharge(6f, 0f));
            Assert.IsFalse(EnemyRules.KnightCanCharge(6f, 1f), "bekleme sürüyor");
            Assert.IsFalse(EnemyRules.KnightCanCharge(EnemyRules.KnightChargeRange + 1f, 0f), "çok uzak");
            Assert.IsFalse(EnemyRules.KnightCanCharge(1f, 0f), "zaten dibinde");
            // Atılma mesafesi menzili aşmasın, ama oyuncuya ulaşsın
            float dash = EnemyRules.KnightDashSpeed * EnemyRules.KnightDashTime;
            Assert.Greater(dash, 6f);
            Assert.Less(dash, EnemyRules.KnightChargeRange + 2f);
            Assert.Greater(EnemyRules.KnightWindup, 0.5f, "kaçmaya vakit kalsın");
        }

        [Test]
        public void KurtSovalyeTemasHasariBeklemeli()
        {
            Assert.Greater(EnemyRules.ContactCooldown(EnemyKind.Knight, false), 0f);
            Assert.Greater(EnemyManager.Types[(int)EnemyKind.Knight].hp, EnemyManager.Types[(int)EnemyKind.ShieldBearer].hp);
        }

        [Test]
        public void KorTasiSureyiUzatir()
        {
            var s = new PlayerStats();
            Assert.AreEqual(1f, s.DurationMul);
            s.ApplyItem(ItemId.KorTasi);
            s.ApplyItem(ItemId.KorTasi);
            Assert.AreEqual(1.6f, s.DurationMul, 1e-4f);
            Assert.AreEqual(Rarity.Nadir, ItemInfo.RarityOf(ItemId.KorTasi));
        }

        [Test]
        public void KizilDisCanEmerVePasifleBirikir()
        {
            var s = new PlayerStats();
            s.ApplyItem(ItemId.KizilDis);
            s.Apply(PassiveId.KanEmici);
            Assert.AreEqual(0.03f + PlayerStats.BaseAmount(PassiveId.KanEmici), s.LifeSteal, 1e-5f);
            Assert.AreEqual(Rarity.Destansi, ItemInfo.RarityOf(ItemId.KizilDis));
        }

        [Test]
        public void YeniEsyalarinMetniVar()
        {
            foreach (var id in new[] { ItemId.KorTasi, ItemId.KizilDis })
            {
                Assert.IsFalse(string.IsNullOrEmpty(ItemInfo.Title(id)));
                Assert.AreNotEqual("Koruyucu Kalkan", ItemInfo.Title(id));
                StringAssert.Contains("%", ItemInfo.Description(id));
            }
        }

        [Test]
        public void SilahBasarimlari()
        {
            var s = new RunSummary { weapons = 3, maxedWeapons = 3 };
            Assert.IsFalse(AchievementInfo.Met(AchievementId.TamCephane, s));
            Assert.IsFalse(AchievementInfo.Met(AchievementId.UstaSilahsor, s));
            s.weapons = 4;
            s.maxedWeapons = 4;
            Assert.IsTrue(AchievementInfo.Met(AchievementId.TamCephane, s));
            Assert.IsTrue(AchievementInfo.Met(AchievementId.UstaSilahsor, s));
            Assert.Greater(AchievementInfo.Reward(AchievementId.UstaSilahsor), AchievementInfo.Reward(AchievementId.TamCephane));
        }

        [Test]
        public void PasifAdiBasarimlaCakismaz()
        {
            Assert.AreNotEqual(AchievementInfo.Title(AchievementId.AraBossAvcisi), UpgradeOption.PassiveTitle(PassiveId.DevAvcisi));
        }
    }
}
