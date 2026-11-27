using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    /// <summary>Elit özellikleri: ne zaman gelir, ne yapar.</summary>
    public class ElitOzellikTestleri
    {
        [Test]
        public void IlkDakikalardaSadeGelir()
        {
            Assert.AreEqual(0f, EliteAffixRules.Chance(60f));
            Assert.AreEqual(EliteAffix.None, EliteAffixRules.Pick(120f, 0f, 0.5f));
        }

        [Test]
        public void SansZamanlaArtar()
        {
            Assert.AreEqual(0.35f, EliteAffixRules.Chance(EliteAffixRules.StartTime), 1e-4f);
            Assert.Greater(EliteAffixRules.Chance(480f), EliteAffixRules.Chance(240f));
            Assert.AreEqual(0.75f, EliteAffixRules.Chance(1200f), 1e-4f, "sonra tavan");
        }

        [Test]
        public void DortOzelligiDeSecebilir()
        {
            Assert.AreEqual(EliteAffix.Cevik, EliteAffixRules.Pick(600f, 0f, 0f));
            Assert.AreEqual(EliteAffix.TasDeri, EliteAffixRules.Pick(600f, 0f, 0.3f));
            Assert.AreEqual(EliteAffix.KorDolu, EliteAffixRules.Pick(600f, 0f, 0.6f));
            Assert.AreEqual(EliteAffix.Cagirici, EliteAffixRules.Pick(600f, 0f, 0.99f));
            Assert.AreEqual(EliteAffix.Cagirici, EliteAffixRules.Pick(600f, 0f, 1f), "sınırda taşmaz");
            Assert.AreEqual(EliteAffix.None, EliteAffixRules.Pick(600f, 0.9f, 0f), "zar tutmazsa sade");
        }

        [Test]
        public void EtkilerYalnizIlgiliOzellikte()
        {
            Assert.Less(EliteAffixRules.DamageTakenMul(EliteAffix.TasDeri), 1f);
            Assert.AreEqual(1f, EliteAffixRules.DamageTakenMul(EliteAffix.Cevik));
            Assert.Greater(EliteAffixRules.SpeedMul(EliteAffix.Cevik), 1f);
            Assert.AreEqual(1f, EliteAffixRules.SpeedMul(EliteAffix.None));
        }

        [Test]
        public void RenklerAyirtEdilir()
        {
            var a = new[] { EliteAffix.Cevik, EliteAffix.TasDeri, EliteAffix.KorDolu, EliteAffix.Cagirici };
            for (int i = 0; i < a.Length; i++)
            {
                Assert.AreNotEqual(Color.white, EliteAffixRules.Tint(a[i]));
                Assert.IsNotEmpty(EliteAffixRules.Name(a[i]));
                for (int j = i + 1; j < a.Length; j++) Assert.AreNotEqual(EliteAffixRules.Tint(a[i]), EliteAffixRules.Tint(a[j]));
            }
        }

        static int Bayrak(EliteAffix a) { int n = 0; for (int v = (int)a; v != 0; v &= v - 1) n++; return n; }

        [Test]
        public void ZorlukEkOzellikVerir()
        {
            var rng = new System.Random(7);
            for (int i = 0; i < 50; i++)
            {
                Assert.AreEqual(3, Bayrak(EliteAffixRules.PickMany(600f, 0f, 2, rng)), "şans tuttu + 2 ek = 3 özellik");
                Assert.AreEqual(1, Bayrak(EliteAffixRules.PickMany(600f, 0.99f, 1, rng)), "şans tutmasa da ek özellik gelir");
                Assert.AreEqual(1, Bayrak(EliteAffixRules.PickMany(600f, 0f, 0, rng)));
                Assert.AreEqual(4, Bayrak(EliteAffixRules.PickMany(600f, 0f, 9, rng)), "4'ten fazla özellik yok");
            }
            Assert.AreEqual(EliteAffix.None, EliteAffixRules.PickMany(100f, 0f, 2, rng), "ilk dakikalarda hep sade");
        }

        [Test]
        public void CokluOzellikEtkileriBirlesir()
        {
            var a = EliteAffix.Cevik | EliteAffix.TasDeri;
            Assert.AreEqual("Çevik · Taş Deri", EliteAffixRules.Name(a));
            Assert.Greater(EliteAffixRules.SpeedMul(a), 1f);
            Assert.Less(EliteAffixRules.DamageTakenMul(a), 1f);
            Assert.AreEqual(EliteAffixRules.Tint(EliteAffix.Cevik), EliteAffixRules.Tint(a), "renk ilk özellikten");
            Assert.IsTrue(EliteAffixRules.Has(EliteAffix.KorDolu | EliteAffix.Cagirici, EliteAffix.Cagirici));
        }

        [Test]
        public void KorDoluKacilabilir()

        {
            // İşaret, oyuncunun yürüyerek çıkabileceği kadar sürer (hız ~5 m/sn)
            Assert.Greater(EliteAffixRules.KorDoluDelay * 5f, EliteAffixRules.KorDoluRadius);
        }
    }
}
