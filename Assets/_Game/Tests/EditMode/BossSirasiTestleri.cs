using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    public class BossSirasiTestleri
    {
        [Test]
        public void BolumSirasiAraAraLordEjderha()
        {
            Assert.AreEqual(Karsilasma.AraBoss, BossSirasi.At(RunMode.Bolum, 0));
            Assert.AreEqual(Karsilasma.AraBoss, BossSirasi.At(RunMode.Bolum, 1));
            Assert.AreEqual(Karsilasma.KemikLordu, BossSirasi.At(RunMode.Bolum, 2));
            Assert.AreEqual(Karsilasma.KulEjderhasi, BossSirasi.At(RunMode.Bolum, 3));
            Assert.AreEqual(Karsilasma.Yok, BossSirasi.At(RunMode.Bolum, 4));
        }

        [Test]
        public void SonsuzdaAraBossVeBuyukBossSirayla()
        {
            Assert.AreEqual(Karsilasma.AraBoss, BossSirasi.At(RunMode.Sonsuz, 0));
            Assert.AreEqual(Karsilasma.KemikLordu, BossSirasi.At(RunMode.Sonsuz, 1));
            Assert.AreEqual(Karsilasma.AraBoss, BossSirasi.At(RunMode.Sonsuz, 2));
            Assert.AreEqual(Karsilasma.KulEjderhasi, BossSirasi.At(RunMode.Sonsuz, 3));
            Assert.AreEqual(Karsilasma.KemikLordu, BossSirasi.At(RunMode.Sonsuz, 5));
        }

        [Test]
        public void IlkiBesteSonrakiOlumdenBesDakikaSonra()
        {
            Assert.AreEqual(300f, BossSirasi.IlkGelis);
            Assert.AreEqual(412f + 300f, BossSirasi.Sonraki(412f), "hızlı kesen erken, yavaş kesen geç");
        }

        [Test]
        public void BossCanVeBoyutu()
        {
            Assert.AreEqual(22f, ModeRules.MiniBossHealth);
            Assert.AreEqual(2f, ModeRules.BossHealthBuff(BossKind.KemikLordu));
            Assert.AreEqual(3f, ModeRules.BossHealthBuff(BossKind.KulEjderhasi));
            Assert.AreEqual(1.8f, ModeRules.BossSize(BossKind.KulEjderhasi), 1e-4f);
            Assert.AreEqual(1.35f, ModeRules.BossSize(BossKind.KemikLordu), 1e-4f);
            Assert.AreEqual(1.55f * 1.35f, ModeRules.MiniBossScaleFor(EnemyKind.Elite), 1e-4f);
            Assert.Greater(ModeRules.BossSize(BossKind.KulEjderhasi), ModeRules.BossSize(BossKind.KemikLordu));
        }

        [Test]
        public void HucumYolundakiniVururYanindakiniVurmaz()
        {
            var dir = Vector3.forward;
            Assert.IsTrue(MiniAttackRules.ChargeHits(new Vector3(0.5f, 0f, 10f), dir, 9f, 11f, 1f));
            Assert.IsFalse(MiniAttackRules.ChargeHits(new Vector3(4f, 0f, 10f), dir, 9f, 11f, 1f), "yana kaçan kurtulur");
            Assert.IsFalse(MiniAttackRules.ChargeHits(new Vector3(0f, 0f, 20f), dir, 9f, 11f, 1f), "henüz ulaşmadı");
        }
    }
}
