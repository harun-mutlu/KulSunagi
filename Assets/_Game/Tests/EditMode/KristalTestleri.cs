using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class KristalTestleri
    {
        [Test]
        public void DegereGoreTur()
        {
            Assert.AreEqual(KristalTuru.Kucuk, KristalKurallari.Tur(1));
            Assert.AreEqual(KristalTuru.Kucuk, KristalKurallari.Tur(3));
            Assert.AreEqual(KristalTuru.Buyuk, KristalKurallari.Tur(4));
        }

        [Test]
        public void AzKristaldeBirlesmeYok()
        {
            Assert.IsFalse(KristalKurallari.Birlesebilir(10, KristalTuru.Kucuk, KristalTuru.Kucuk, false, 1f));
            Assert.IsTrue(KristalKurallari.Birlesebilir(KristalKurallari.BirlesmeEsigi, KristalTuru.Kucuk, KristalTuru.Kucuk, false, 1f));
        }

        [Test]
        public void BuyukKristalBirlesmez()
        {
            int n = KristalKurallari.BirlesmeEsigi + 50;
            Assert.IsFalse(KristalKurallari.Birlesebilir(n, KristalTuru.Buyuk, KristalTuru.Kucuk, false, 1f));
            Assert.IsFalse(KristalKurallari.Birlesebilir(n, KristalTuru.Kucuk, KristalTuru.Buyuk, false, 1f));
            Assert.IsTrue(KristalKurallari.Birlesebilir(n, KristalTuru.Kucuk, KristalTuru.Kume, false, 1f));
        }

        [Test]
        public void UcanaVeUzagaBirlesmez()
        {
            int n = KristalKurallari.BirlesmeEsigi + 50;
            Assert.IsFalse(KristalKurallari.Birlesebilir(n, KristalTuru.Kucuk, KristalTuru.Kucuk, true, 1f));
            Assert.IsFalse(KristalKurallari.Birlesebilir(n, KristalTuru.Kucuk, KristalTuru.Kucuk, false, KristalKurallari.BirlesmeYaricapi + 0.1f));
        }
    }
}
