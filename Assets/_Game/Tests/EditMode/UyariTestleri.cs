using NUnit.Framework;

namespace KulSunagi.Tests
{
    /// <summary>Yerde beliren hasar işaretleri kaçmaya fırsat vermeli.</summary>
    public class UyariTestleri
    {
        [Test]
        public void YerIsaretleriEnAzUyariSuresiniVerir()
        {
            Assert.GreaterOrEqual(UyariKurallari.EnAz, 1.5f);
            Assert.GreaterOrEqual(EnemyRules.KorYagmuru.Delay, UyariKurallari.EnAz, "Kor Yağmuru");
            Assert.GreaterOrEqual(EliteAffixRules.KorDoluDelay, UyariKurallari.EnAz, "Kor Dolu");
            Assert.GreaterOrEqual(RegionDirector.LavaWarn, UyariKurallari.EnAz, "lav patlaması");
        }

        [Test]
        public void LavPatlamasiOyuncununDibineDusmez()
        {
            Assert.GreaterOrEqual(RegionDirector.LavaLeadMin, 6f, "koşan oyuncu içinden geçip çıkabilmeli");
        }
    }
}
