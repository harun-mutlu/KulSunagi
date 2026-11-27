using NUnit.Framework;

namespace KulSunagi.Tests
{
    /// <summary>Küllü Orman: Kayıp Ruh.</summary>
    public class KayipRuhTestleri
    {
        [Test]
        public void OyuncudanYavasKacar()
        {
            Assert.Less(KayipRuhRules.FleeSpeed, new PlayerStats().MoveSpeed * 0.7f, "koşarak yakalanabilir");
            Assert.AreEqual(KayipRuhRules.FleeSpeed, KayipRuhRules.Speed(KayipRuhRules.FleeRange - 0.5f));
            Assert.AreEqual(-KayipRuhRules.WanderSpeed, KayipRuhRules.Speed(KayipRuhRules.FleeRange + 0.5f), "uzaktayken yaklaşır");
            Assert.Less(KayipRuhRules.SpawnDistance, KayipRuhRules.FleeRange, "doğunca kaçmaya başlar");
        }

        [Test]
        public void YakalamaSuresiYeter()
        {
            // Doğduğu mesafeyi kapatmaya yetecek süre: (12 m) / (7 - 3.6 m/sn) ≈ 3.5 sn << 15 sn
            float close = new PlayerStats().MoveSpeed - KayipRuhRules.FleeSpeed;
            Assert.Less(KayipRuhRules.SpawnDistance / close, KayipRuhRules.Lifetime * 0.5f);
            Assert.Less(KayipRuhRules.Lifetime, KayipRuhRules.IntervalMin);
        }

        [Test]
        public void UcLutufDaCikar()
        {
            Assert.AreEqual(RuhLutfu.Miknatis, KayipRuhRules.Pick(0f));
            Assert.AreEqual(RuhLutfu.Hiz, KayipRuhRules.Pick(0.5f));
            Assert.AreEqual(RuhLutfu.Sifa, KayipRuhRules.Pick(0.999f));
            Assert.AreEqual(RuhLutfu.Sifa, KayipRuhRules.Pick(1f));
            Assert.AreNotEqual(KayipRuhRules.Name(RuhLutfu.Hiz), KayipRuhRules.Name(RuhLutfu.Sifa));
        }
    }
}
