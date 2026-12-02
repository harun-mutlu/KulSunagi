using NUnit.Framework;

namespace KulSunagi.Tests
{
    /// <summary>Donmuş Mezarlık: Ayaz Rüzgârı.</summary>
    public class AyazTestleri
    {
        [Test]
        public void UyaridaEsmez()
        {
            Assert.AreEqual(0f, AyazRules.Strength(0f));
            Assert.AreEqual(0f, AyazRules.Strength(AyazRules.Warn - 0.01f));
        }

        [Test]
        public void YumusakBaslarVeBiter()
        {
            Assert.Less(AyazRules.Strength(AyazRules.Warn + 0.1f), 0.5f);
            Assert.AreEqual(1f, AyazRules.Strength(AyazRules.Warn + AyazRules.Duration * 0.5f), 1e-4f);
            Assert.Less(AyazRules.Strength(AyazRules.Warn + AyazRules.Duration - 0.1f), 0.5f);
            Assert.AreEqual(0f, AyazRules.Strength(AyazRules.Warn + AyazRules.Duration + 0.1f));
        }

        [Test]
        public void RuzgaraKarsiYurunebilir()
        {
            // Oyuncu rüzgâra karşı hâlâ ilerleyebilmeli (temel hız ~6 m/sn)
            Assert.Less(AyazRules.PlayerPush, 5f);
            Assert.Less(AyazRules.Duration, AyazRules.IntervalMin, "fırtına aralığı esintiden uzun");
        }

        [Test]
        public void RuzgarCizgileriTepedeDeGorunur()
        {
            // Oyuncu 40 m yükseklikte: çizgi toprağın altında kalmamalı
            Assert.Greater(AyazRules.StreakHeight(ground: 40f, playerY: 40f, lift: 1f), 40f);
            Assert.Greater(AyazRules.StreakHeight(ground: 0f, playerY: 30f, lift: 1f), 29f, "uçurum kenarında oyuncunun hizasında");
            Assert.AreEqual(1.5f, AyazRules.StreakHeight(ground: 0.5f, playerY: 0f, lift: 1f), 1e-4f);
        }
    }
}
