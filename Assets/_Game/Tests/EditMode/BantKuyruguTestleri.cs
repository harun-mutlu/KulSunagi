using NUnit.Framework;

namespace KulSunagi.Tests
{
    /// <summary>Ekran yazıları sırayla gelir, her biri en az 3 sn okunur.</summary>
    public class BantKuyruguTestleri
    {
        static BantKuyrugu<string> Yeni() => new BantKuyrugu<string>();

        [Test]
        public void YaziEnAzUcSaniyeKalir()
        {
            var k = Yeni();
            k.Ekle("ruh", 1f);
            Assert.AreEqual("ruh", k.Ilerlet(0f));
            Assert.AreEqual("ruh", k.Ilerlet(2.9f));
            Assert.IsNull(k.Ilerlet(0.2f), "3 sn sonra biter");
            Assert.AreEqual(BantKuyrugu<string>.EnAz, 3f);
        }

        [Test]
        public void UzunYaziKendiSuresiKadarKalir()
        {
            var k = Yeni();
            k.Ekle("boss", 5f);
            k.Ilerlet(0f);
            Assert.AreEqual("boss", k.Ilerlet(4.5f));
            Assert.IsNull(k.Ilerlet(0.6f));
        }

        [Test]
        public void SonrakiOncekininBitmesiniBekler()
        {
            var k = Yeni();
            k.Ekle("ruh: hız", 1.6f);
            k.Ilerlet(0.5f);
            k.Ekle("sürü geliyor", 2.2f);
            Assert.AreEqual("ruh: hız", k.Ilerlet(1f), "sürü ruhu kesmez");
            Assert.AreEqual("sürü geliyor", k.Ilerlet(1.6f));
            Assert.AreEqual("sürü geliyor", k.Ilerlet(2.8f));
            Assert.IsNull(k.Ilerlet(0.2f));
        }

        [Test]
        public void YeniGelenBasladigindaYeniMi()
        {
            var k = Yeni();
            k.Ekle("a", 1f); k.Ekle("b", 1f);
            k.Ilerlet(0f);
            Assert.IsTrue(k.YeniBasladi);
            k.Ilerlet(1f);
            Assert.IsFalse(k.YeniBasladi);
            k.Ilerlet(2.5f);
            Assert.IsTrue(k.YeniBasladi, "b başladı");
        }

        [Test]
        public void AciliOneGecerAmaGosterileniKesmez()
        {
            var k = Yeni();
            k.Ekle("a", 1f); k.Ekle("b", 1f);
            k.Ilerlet(0f);
            k.Ekle("boss uyanıyor", 3f, acil: true);
            Assert.AreEqual("a", k.Ilerlet(1f));
            Assert.AreEqual("boss uyanıyor", k.Ilerlet(2.5f));
        }

        [Test]
        public void AyniYaziSiradaIkiKezBeklemez()
        {
            var k = Yeni();
            k.Ekle("a", 1f);
            k.Ilerlet(0f);
            k.Ekle("b", 1f); k.Ekle("b", 1f);
            Assert.AreEqual(1, k.Bekleyen);
        }

        [Test]
        public void SiraTasarsaEnEskiBekleyenDuser()
        {
            var k = Yeni();
            k.Ekle("gosterilen", 1f);
            k.Ilerlet(0f);
            for (int i = 0; i < BantKuyrugu<string>.AzamiBekleyen + 2; i++) k.Ekle("y" + i, 1f);
            Assert.AreEqual(BantKuyrugu<string>.AzamiBekleyen, k.Bekleyen);
            Assert.AreEqual("y2", k.Ilerlet(3f), "ilk ikisi düştü");
        }

        [Test]
        public void SuruYonsuzYazilir()
        {
            Assert.AreEqual("SÜRÜ GELİYOR", SwarmSchedule.Uyari);
        }
    }
}
