using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class DengeTestleri
    {
        [Test]
        public void GecCanOnDakikayaKadarSabitSonraHizlanir()
        {
            Assert.AreEqual(1f, DengeKurallari.GecCan(300f));
            Assert.AreEqual(1f, DengeKurallari.GecCan(600f));
            float c15 = DengeKurallari.GecCan(900f), c20 = DengeKurallari.GecCan(1200f);
            Assert.AreEqual(1.32f, c15, 0.02f);
            Assert.AreEqual(1.9f, c20, 0.02f);
            Assert.Greater(c20 - c15, c15 - 1f, "artış hızlanmalı");
        }

        [Test]
        public void OnBesSeviyedenSonraDahaCokTecrube()
        {
            Assert.AreEqual(XpProgression.NextRequirement(100, 14), DengeKurallari.SonrakiIstek(100, 14));
            Assert.AreEqual(125, DengeKurallari.SonrakiIstek(100, 14));
            Assert.AreEqual(136, DengeKurallari.SonrakiIstek(100, 15));
        }

        [Test]
        public void SadeceGecOyundaSiradanMobAtilir()
        {
            Assert.IsFalse(DengeKurallari.Atilabilir(300f, false, 0));
            Assert.IsTrue(DengeKurallari.Atilabilir(700f, false, 4));
            Assert.IsFalse(DengeKurallari.Atilabilir(700f, false, 5));
            Assert.IsFalse(DengeKurallari.Atilabilir(700f, true, 0));
            Assert.IsTrue(DengeKurallari.AtilmaBaslar(6f, 10f, 9f));
            Assert.IsFalse(DengeKurallari.AtilmaBaslar(12f, 10f, 9f));
            Assert.IsFalse(DengeKurallari.AtilmaBaslar(6f, 10f, 11f));
        }

        [Test]
        public void ElitVeBossIkiKat()
        {
            Assert.AreEqual(2f, DengeKurallari.SertCan);
        }
        [Test]
        public void BossCanEgrisiGecCaniIcermez()
        {
            Assert.AreEqual(SpawnSchedule.BaseHealthMultiplier(300f), SpawnSchedule.BossHealthCurve(300f), 1e-5f);
            Assert.AreEqual(SpawnSchedule.BaseHealthMultiplier(1200f) / DengeKurallari.GecCan(1200f), SpawnSchedule.BossHealthCurve(1200f), 1e-4f);
        }
        [Test]
        public void EjderhaSertCanAlmaz()
        {
            Assert.AreEqual(1f, DengeKurallari.BossSertCan(BossKind.KulEjderhasi));
            Assert.AreEqual(DengeKurallari.SertCan, DengeKurallari.BossSertCan(BossKind.MagmaDevi));
            Assert.AreEqual(DengeKurallari.SertCan, DengeKurallari.BossSertCan(BossKind.KemikLordu));
        }
        [Test]
        public void BossCaniZorlugaGoreKademeli()
        {
            Assert.AreEqual(0.40f, ZorlukKurallari.BossCanMul(Zorluk.Kolay), 1e-5f);
            Assert.AreEqual(0.55f, ZorlukKurallari.BossCanMul(Zorluk.Normal), 1e-5f);
            Assert.AreEqual(0.75f, ZorlukKurallari.BossCanMul(Zorluk.Zor), 1e-5f);
            Assert.AreEqual(1.00f, ZorlukKurallari.BossCanMul(Zorluk.Kabus), 1e-5f);
        }

        [Test]
        public void BosslarGenelZorlukCaniniAlmaz()
        {
            Assert.AreEqual(1f, ZorlukKurallari.DusmanCanMul(EnemyKind.Dragon, Zorluk.Kabus, 1200f));
            Assert.AreEqual(1f, ZorlukKurallari.DusmanCanMul(EnemyKind.MagmaGiant, Zorluk.Zor, 1200f));
            Assert.AreEqual(ZorlukKurallari.HpMul(Zorluk.Kabus, 1200f), ZorlukKurallari.DusmanCanMul(EnemyKind.Elite, Zorluk.Kabus, 1200f));
        }
    }
}
