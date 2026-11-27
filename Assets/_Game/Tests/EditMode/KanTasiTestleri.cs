using NUnit.Framework;

namespace KulSunagi.Tests
{
    /// <summary>Kan Taşı eşyası.</summary>
    public class KanTasiTestleri
    {
        [TearDown] public void Temizle() => KanAyi.Reset();

        [Test]
        public void EsyaBilgileri()
        {
            Assert.AreEqual("Kan Taşı", ItemInfo.Title(ItemId.KanTasi));
            Assert.AreEqual(Rarity.Nadir, ItemInfo.RarityOf(ItemId.KanTasi));
            StringAssert.Contains("Kan Ayı", ItemInfo.Description(ItemId.KanTasi));
        }

        [Test]
        public void IkinciTasDahaAzEkler()
        {
            var s = new PlayerStats();
            Assert.AreEqual(0f, s.BloodMoonDamage);
            s.ApplyItem(ItemId.KanTasi);
            Assert.AreEqual(0.3f, s.BloodMoonDamage, 1e-5f);
            s.ApplyItem(ItemId.KanTasi);
            Assert.AreEqual(0.45f, s.BloodMoonDamage, 1e-5f);
        }

        [Test]
        public void KanAyiniOneCekerAmaUyariyiAtlamaz()
        {
            KanAyi.Reset();
            KanAyi.Hasten(10f, 30f);
            Assert.AreEqual(KanAyiRules.FirstAt - 30f, KanAyi.NextAt, 1e-4f);
            KanAyi.Hasten(KanAyiRules.FirstAt - 32f, 30f);
            Assert.GreaterOrEqual(KanAyi.NextAt, KanAyiRules.FirstAt - 32f + KanAyiRules.Warning);
        }
    }
}
