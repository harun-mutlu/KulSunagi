using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    public class MagmaDeviTestleri
    {
        [Test]
        public void SaldiriSirasi()
        {
            Assert.AreEqual(MagmaAttack.Vurus, MagmaDeviKurallari.Next(0, false));
            Assert.AreEqual(MagmaAttack.Halka, MagmaDeviKurallari.Next(1, false));
            Assert.AreEqual(MagmaAttack.Yagmur, MagmaDeviKurallari.Next(2, false));
            Assert.AreEqual(MagmaAttack.Vurus, MagmaDeviKurallari.Next(3, false));
            for (int i = 0; i < 6; i++) Assert.AreNotEqual(MagmaAttack.Halka, MagmaDeviKurallari.Next(i, true), "zayıf halde ateş halkası yok");
            Assert.AreEqual(MagmaAttack.Vurus, MagmaDeviKurallari.Next(0, true));
            Assert.AreEqual(MagmaAttack.Yagmur, MagmaDeviKurallari.Next(1, true));
        }

        [Test]
        public void Ofke()
        {
            Assert.IsTrue(MagmaDeviKurallari.Enraged(49f, 100f));
            Assert.IsFalse(MagmaDeviKurallari.Enraged(50f, 100f));
            Assert.Less(MagmaDeviKurallari.Cooldown(true), MagmaDeviKurallari.Cooldown(false));
            Assert.AreEqual(4.5f * 0.7f, MagmaDeviKurallari.Cooldown(true), 1e-4f);
            Assert.AreEqual(1, MagmaDeviKurallari.RainWaves(false));
            Assert.AreEqual(2, MagmaDeviKurallari.RainWaves(true));
        }

        [Test]
        public void BirikintiSiniriVeTemizlik()
        {
            var b = new LavBirikintileri();
            for (int i = 0; i < 5; i++) b.Add(new Vector3(i * 10, 0, 0));
            Assert.AreEqual(MagmaDeviKurallari.MaxPools, b.Count);
            Assert.IsFalse(b.Inside(Vector3.zero), "en eskisi silindi");
            Assert.IsTrue(b.Inside(new Vector3(40, 0, 1)), "en yenisi duruyor");
            b.Tick(MagmaDeviKurallari.PoolLife + 0.1f);
            Assert.AreEqual(0, b.Count);
            b.Add(Vector3.zero);
            b.Clear();
            Assert.AreEqual(0, b.Count);
        }

        [Test]
        public void BirikintiHasarTiki()
        {
            var b = new LavBirikintileri();
            b.Add(Vector3.zero);
            int tik = 0;
            for (int i = 0; i < 20; i++) if (b.Tick(0.1f, Vector3.zero)) tik++;
            Assert.AreEqual(4, tik, "2 sn içinde 0,5 sn arayla 4 tik");
            Assert.IsFalse(b.Tick(0.6f, new Vector3(10, 0, 0)), "dışarıda yanmaz");
        }

        [Test]
        public void UyariSuresi()
        {
            Assert.GreaterOrEqual(MagmaDeviKurallari.SlamWarn, UyariKurallari.EnAz);
            Assert.GreaterOrEqual(KulSunagi.EnemyRules.KorYagmuru.DelayOf(0), UyariKurallari.EnAz);
        }

        [Test]
        public void YagmurNoktalari()
        {
            var p = new Vector3(3, 0, 4);
            Assert.AreEqual(p, MagmaDeviKurallari.RainPoint(p, 0, 0f), "ilki oyuncunun üstünde");
            for (int k = 1; k < MagmaDeviKurallari.RainCount; k++)
                Assert.AreEqual(KulSunagi.EnemyRules.KorYagmuru.Spread * MagmaDeviKurallari.RainSpreadMul, Vector3.Distance(p, MagmaDeviKurallari.RainPoint(p, k, 0.3f)), 1e-3f);
        }
    }
}
