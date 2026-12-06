using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    /// <summary>Ebedi Kış (Buz Mızrağı evrimi): mızraklar yıldız gibi her yöne açılır, sıradan düşmanı kısa dondurur.</summary>
    public class EbediKisTestleri
    {
        [Test]
        public void YildizMizraklariEsitAralikla()
        {
            var ilk = new Vector3(1f, 0f, 0f);
            Assert.AreEqual(0f, Vector3.Angle(ilk, FrostStats.YildizYonu(ilk, 0, 6)), 0.01f, "ilk mızrak hedefe");
            for (int i = 1; i < 6; i++)
            {
                var a = FrostStats.YildizYonu(ilk, i - 1, 6);
                var b = FrostStats.YildizYonu(ilk, i, 6);
                Assert.AreEqual(60f, Vector3.Angle(a, b), 0.01f);
                Assert.AreEqual(1f, b.magnitude, 0.001f);
                Assert.AreEqual(0f, b.y, 0.0001f);
            }
        }

        [Test]
        public void DonmaSiradanaVarBuyugeYok()
        {
            Assert.AreEqual(1f, FrostStats.DonmaSuresi(EnemyKind.Minion, false, true), 0.0001f);
            Assert.AreEqual(0f, FrostStats.DonmaSuresi(EnemyKind.Minion, false, false), "evrimsiz dondurmaz");
            Assert.AreEqual(0f, FrostStats.DonmaSuresi(EnemyKind.Minion, true, true), "şampiyon donmaz");
            Assert.AreEqual(0f, FrostStats.DonmaSuresi(EnemyKind.Boss, false, true), "boss donmaz");
            Assert.AreEqual(0f, FrostStats.DonmaSuresi(EnemyKind.ForestTroll, false, true), "elit donmaz");
        }
    }
}
