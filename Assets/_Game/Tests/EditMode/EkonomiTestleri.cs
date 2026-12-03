using System.Linq;
using NUnit.Framework;

namespace KulSunagi.Tests
{
    /// <summary>Harun: bütün kalıcı geliştirmeler Normal'de 30-40 koşu sürmeli.</summary>
    public class EkonomiTestleri
    {
        static int TotalCost() => KulInfo.All.Sum(u => Enumerable.Range(0, KulInfo.MaxRank(u)).Sum(r => KulInfo.Cost(u, r)));

        [Test]
        public void TumGelistirmeler10ila12Bin() => Assert.That(TotalCost(), Is.InRange(10000, 12000));

        [Test]
        public void ZaferliNormalKosu300Civari() => Assert.That(KulInfo.Earn(146871, 1850f, 2, 2, true), Is.InRange(290, 330)); // 2026-12-03 bot zaferi 30:50, 3 harita

        [Test]
        public void OtuzKirkKosu() => Assert.That(TotalCost() / 300f, Is.InRange(30f, 40f));

        [Test]
        public void YeniSeviyeler()
        {
            Assert.AreEqual(8, KulInfo.MaxRank(KulUpgrade.Guc));
            Assert.AreEqual(8, KulInfo.MaxRank(KulUpgrade.Bilgelik));
            Assert.AreEqual(5, KulInfo.MaxRank(KulUpgrade.Zirh));
            Assert.AreEqual(2, KulInfo.MaxRank(KulUpgrade.YenidenDogus));
            Assert.AreEqual(3, KulInfo.MaxRank(KulUpgrade.YenidenSec));
            Assert.AreEqual(3, KulInfo.MaxRank(KulUpgrade.Ele));
            Assert.AreEqual(600, KulInfo.Cost(KulUpgrade.YenidenDogus, 0));
            Assert.AreEqual(1500, KulInfo.Cost(KulUpgrade.YenidenDogus, 1));
            Assert.AreEqual(150, KulInfo.Cost(KulUpgrade.YenidenSec, 0));
            Assert.AreEqual(11, KulInfo.All.Length);
            Assert.IsNotEmpty(KulInfo.Effect(KulUpgrade.Ele, 2));
            Assert.AreNotEqual(KulInfo.Title(KulUpgrade.Ele), KulInfo.Title(KulUpgrade.YenidenSec));
        }

        [Test]
        public void EkonomiSifirlamasiBirKez()
        {
            var s = new MemoryKulStore();
            s.SetInt("Kul.Bakiye", 900); s.SetInt("Kul.Guc", 5); s.SetInt("Basarim.X", 1);
            var b = new KulBank(s);
            b.MigrateEconomy();
            Assert.AreEqual(0, b.Balance);
            Assert.AreEqual(0, b.Rank(KulUpgrade.Guc));
            Assert.AreEqual(1, s.GetInt("Basarim.X", 0), "başarımlar kalır");
            b.Add(50);
            b.MigrateEconomy();
            Assert.AreEqual(50, b.Balance, "ikinci kez sıfırlamaz");
        }
    }
}
