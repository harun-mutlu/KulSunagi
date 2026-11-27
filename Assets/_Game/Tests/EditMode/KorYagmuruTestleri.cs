using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    /// <summary>Kor Akrebi'nin Kor Yağmuru saldırısı.</summary>
    public class KorYagmuruTestleri
    {
        [Test]
        public void IlkPatlamaOyuncununUstunde()
        {
            Assert.AreEqual(Vector3.zero, EnemyRules.KorYagmuru.Offset(0, 1.3f));
            for (int k = 1; k < EnemyRules.KorYagmuru.Count; k++)
                Assert.AreEqual(EnemyRules.KorYagmuru.Spread, EnemyRules.KorYagmuru.Offset(k, 0.4f).magnitude, 1e-4f);
        }

        [Test]
        public void KacisBosluguVar()
        {
            // Halkadaki patlamalar arasında geçilebilir boşluk kalır
            float gap = (EnemyRules.KorYagmuru.Offset(1, 0f) - EnemyRules.KorYagmuru.Offset(2, 0f)).magnitude;
            Assert.Greater(gap, EnemyRules.KorYagmuru.Radius * 2f, "komşu patlamalar birleşmez");
            // Merkezdeki patlamadan atılmadan da çıkılabilir (~6 m/sn koşu)
            Assert.Less(EnemyRules.KorYagmuru.Radius / 6f, EnemyRules.KorYagmuru.Delay);
        }

        [Test]
        public void ZamanlamaSirali()
        {
            Assert.Greater(EnemyRules.KorYagmuru.DelayOf(4), EnemyRules.KorYagmuru.DelayOf(0));
            Assert.Greater(EnemyRules.KorYagmuru.Interval, EnemyRules.KorYagmuru.DelayOf(EnemyRules.KorYagmuru.Count - 1), "yeni yağmur eskisi bitmeden gelmez");
        }
    }
}
