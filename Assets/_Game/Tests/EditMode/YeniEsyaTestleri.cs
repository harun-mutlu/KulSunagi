using NUnit.Framework;

namespace KulSunagi.Tests
{
    /// <summary>Kül Muskası, Gölge Pelerini, Buz Kalbi.</summary>
    public class YeniEsyaTestleri
    {
        [Test]
        public void KulMuskasiOfkeyiGucelendirir()
        {
            var s = new PlayerStats();
            s.ApplyItem(ItemId.KulMuskasi);
            Assert.AreEqual(1.15f, s.RageGainMul, 1e-4f);
            Assert.AreEqual(1.25f, s.RageRadiusMul, 1e-4f);
            for (int i = 0; i < 6; i++) s.ApplyItem(ItemId.KulMuskasi);
            Assert.AreEqual(1.75f, s.RageRadiusMul, 1e-4f, "yarıçap sınırlı");
        }

        [Test]
        public void GolgePeleriniVeBuzKalbi()
        {
            var s = new PlayerStats();
            Assert.AreEqual(0f, s.PostDashDamage);
            Assert.AreEqual(0f, s.FrostHeartSlow);
            s.ApplyItem(ItemId.GolgePelerini);
            Assert.AreEqual(0.25f, s.PostDashDamage, 1e-4f);
            s.ApplyItem(ItemId.BuzKalbi);
            Assert.AreEqual(2.5f, s.FrostHeartSlow, 1e-4f);
            s.ApplyItem(ItemId.BuzKalbi);
            Assert.Greater(s.FrostHeartSlow, 2.5f);
            Assert.Less(s.FrostHeartSlow, PlayerStats.FrostHeartCooldown, "yavaşlama bekleme süresinden kısa kalır");
        }

        [Test]
        public void YeniEsyalarinAdiVeNadirligiVar()
        {
            foreach (var id in new[] { ItemId.KulMuskasi, ItemId.GolgePelerini, ItemId.BuzKalbi })
            {
                Assert.AreNotEqual("Koruyucu Kalkan", ItemInfo.Title(id), id.ToString());
                Assert.IsFalse(ItemInfo.Description(id).StartsWith("Her 12"), id.ToString());
            }
            Assert.AreEqual(Rarity.Destansi, ItemInfo.RarityOf(ItemId.KulMuskasi));
            Assert.AreEqual(Rarity.Nadir, ItemInfo.RarityOf(ItemId.BuzKalbi));
        }
    }
}
