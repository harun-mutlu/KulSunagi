using System;
using System.Linq;
using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class AtilmaHakkiTestleri
    {
        [Test]
        public void BirHaklaBaslar()
        {
            var h = new AtilmaHaklari();
            Assert.AreEqual(1, h.EnCok);
            Assert.AreEqual(1, h.Hak);
            Assert.IsTrue(h.Kullan());
            Assert.IsFalse(h.Kullan(), "hak bitti");
        }

        [Test]
        public void HakUcSaniyedeDolar()
        {
            Assert.AreEqual(3f, AtilmaHaklari.DolumSuresi);
            var h = new AtilmaHaklari();
            h.Kullan();
            h.Tik(2.9f);
            Assert.AreEqual(0, h.Hak);
            Assert.AreEqual(0.1f, h.SonrakiHazir, 1e-3f);
            h.Tik(0.2f);
            Assert.AreEqual(1, h.Hak);
            Assert.AreEqual(0f, h.SonrakiHazir);
        }

        [Test]
        public void DolumSiraylaVeArkaPlandaIsler()
        {
            var h = new AtilmaHaklari();
            h.HakEkle(); h.HakEkle();
            Assert.AreEqual(3, h.EnCok);
            Assert.AreEqual(3, h.Hak);
            Assert.IsTrue(h.Kullan());
            h.Tik(1.5f);
            Assert.IsTrue(h.Kullan(), "kalan haklar dolumu beklemez");
            Assert.AreEqual(1, h.Hak);
            h.Tik(1.5f);
            Assert.AreEqual(2, h.Hak, "ilk harcanan hak 3 sn sonunda döner");
            h.Tik(3f);
            Assert.AreEqual(3, h.Hak);
            h.Tik(10f);
            Assert.AreEqual(3, h.Hak, "en çok hakkı aşmaz");
        }

        [Test]
        public void EnFazlaUcHak()
        {
            var h = new AtilmaHaklari();
            for (int i = 0; i < 5; i++) h.HakEkle();
            Assert.AreEqual(3, AtilmaHaklari.EnFazla);
            Assert.AreEqual(3, h.EnCok);
            Assert.IsFalse(h.HakEklenebilir);
        }

        [Test]
        public void DolumCarpaniSureyiKisaltir()
        {
            var h = new AtilmaHaklari();
            h.Kullan();
            h.Tik(2.45f, 0.8f);
            Assert.AreEqual(1, h.Hak);
        }

        [Test]
        public void SifirlaBasaDoner()
        {
            var h = new AtilmaHaklari();
            h.HakEkle(); h.Kullan();
            h.Sifirla();
            Assert.AreEqual(1, h.EnCok);
            Assert.AreEqual(1, h.Hak);
        }

        [Test]
        public void AtilmaKutsamasiUcHaktaCikmaz()
        {
            bool seen = false;
            for (int seed = 0; seed < 100; seed++)
            {
                Assert.IsFalse(BoonInfo.Pick(new Random(seed), 0f, atilma: false).Any(o => o.Boon == BoonId.Atilma));
                seen |= BoonInfo.Pick(new Random(seed), 0f, atilma: true).Any(o => o.Boon == BoonId.Atilma);
            }
            Assert.IsTrue(seen);
            Assert.AreEqual("+1 atılma hakkı", UpgradeOption.ForBoon(BoonId.Atilma, Rarity.Efsanevi).Description);
        }
    }
}
