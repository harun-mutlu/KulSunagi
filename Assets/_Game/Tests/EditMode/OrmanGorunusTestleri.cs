using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    /// <summary>Orman mobları (Harun 2026-12-06): ormanda doğan sıradanlar orman modelini giyer, davranış aynı kalır.</summary>
    public class OrmanGorunusTestleri
    {
        [Test]
        public void OrmandaGorunusVarsaOGelir()
        {
            var c = ScriptableObject.CreateInstance<RunConfig>();
            var iskelet = new GameObject("iskelet");
            var agac = new GameObject("agac");
            c.enemyPrefab = iskelet;
            c.ormanMinionPrefab = agac;
            try
            {
                Assert.AreSame(agac, c.PrefabFor(EnemyKind.Minion, RegionId.KulluOrman));
                Assert.AreSame(iskelet, c.PrefabFor(EnemyKind.Minion, RegionId.DonmusMezarlik));
                Assert.AreSame(iskelet, c.PrefabFor(EnemyKind.Minion, RegionId.LavSunagi));
                Assert.AreEqual(1, c.Gorunus(EnemyKind.Minion, RegionId.KulluOrman));
                Assert.AreEqual(0, c.Gorunus(EnemyKind.Minion, RegionId.DonmusMezarlik));
            }
            finally
            {
                Object.DestroyImmediate(iskelet);
                Object.DestroyImmediate(agac);
                Object.DestroyImmediate(c);
            }
        }

        [Test]
        public void OrmanGorunusuYoksaEskiPrefab()
        {
            var c = ScriptableObject.CreateInstance<RunConfig>();
            var haydut = new GameObject("haydut");
            c.roguePrefab = haydut;
            try
            {
                Assert.AreSame(haydut, c.PrefabFor(EnemyKind.Rogue, RegionId.KulluOrman));
                Assert.AreEqual(0, c.Gorunus(EnemyKind.Rogue, RegionId.KulluOrman));
                Assert.AreEqual(0, c.Gorunus(EnemyKind.ForestTroll, RegionId.KulluOrman));
            }
            finally
            {
                Object.DestroyImmediate(haydut);
                Object.DestroyImmediate(c);
            }
        }
    }
}
