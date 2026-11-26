using NUnit.Framework;

namespace KulSunagi.Tests
{
    /// <summary>Oyuncu geri bildirimi: zıplamayla ilgili kartlar (yükseklik, uzaklık, havada ek zıplama).</summary>
    public class ZiplamaTestleri
    {
        [Test]
        public void YaylanmaDahaYuksekZiplatir()
        {
            var s = new PlayerStats();
            Assert.AreEqual(1f, s.JumpSpeedMul, 1e-5f);
            s.Apply(PassiveId.Yaylanma);
            Assert.AreEqual(1f + PlayerStats.BaseAmount(PassiveId.Yaylanma), s.JumpHeightMul, 1e-5f);
            // yükseklik v² ile orantılı: hız çarpanının karesi yükseklik çarpanı
            Assert.AreEqual(s.JumpHeightMul, s.JumpSpeedMul * s.JumpSpeedMul, 1e-4f);
        }

        [Test]
        public void UzunAtlayisHavadaHizlandirir()
        {
            var s = new PlayerStats();
            s.Apply(PassiveId.UzunAtlayis, 2f);
            Assert.AreEqual(1f + 2f * PlayerStats.BaseAmount(PassiveId.UzunAtlayis), s.AirSpeedMul, 1e-5f);
            Assert.AreEqual(7f, s.MoveSpeed, 1e-5f, "yerdeki hız değişmez");
        }

        [Test]
        public void KanatliCizmeEkZiplamaVerirSinirli()
        {
            var s = new PlayerStats();
            Assert.AreEqual(0, s.AirJumps);
            for (int i = 0; i < 3; i++) s.ApplyItem(ItemId.KanatliCizme);
            Assert.AreEqual(PlayerStats.MaxAirJumps, s.AirJumps);
        }

        [Test]
        public void SokDalgasininUstundenZiplanir()
        {
            // Yerdeyken halka üstünden geçerse çarpar
            Assert.IsTrue(ShockwaveRules.Hits(8f, 7.8f, 8.1f, 0f));
            // Zıplamışsan altından geçer
            Assert.IsFalse(ShockwaveRules.Hits(8f, 7.8f, 8.1f, ShockwaveRules.JumpClear + 0.1f));
            // Hızlandırılmış zamanda büyük adım atlasa da yakalanır
            Assert.IsTrue(ShockwaveRules.Hits(8f, 6f, 10f, 0f));
            // Henüz ulaşmadı / çoktan geçti
            Assert.IsFalse(ShockwaveRules.Hits(12f, 7f, 8f, 0f));
            Assert.IsFalse(ShockwaveRules.Hits(3f, 7f, 8f, 0f));
            // Temel zıplama, dalganın geçtiği an boyunca yeterince yüksekte kalır
            float v = PlayerController.JumpVelocity, g = PlayerController.Gravity;
            float peak = v * v / (2f * g);
            Assert.Greater(peak, ShockwaveRules.JumpClear * 2f);
        }

        [Test]
        public void ZiplamaKartlariHavuzdaVeYaziliyor()
        {
            StringAssert.Contains("zıplama", UpgradeOption.FormatPassive(PassiveId.Yaylanma, 0.15f));
            StringAssert.Contains("uzağa", UpgradeOption.FormatPassive(PassiveId.UzunAtlayis, 0.15f));
            Assert.AreEqual("Kanatlı Çizme", ItemInfo.Title(ItemId.KanatliCizme));
            CollectionAssert.Contains(ItemInfo.All, ItemId.KanatliCizme);
            Assert.AreNotEqual("Mıknatıs", UpgradeOption.PassiveTitle(PassiveId.Yaylanma));
        }
    }
}
