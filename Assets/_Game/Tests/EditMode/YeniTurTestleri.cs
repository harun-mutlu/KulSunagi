using System;
using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    public class YeniTurTestleri
    {
        [Test]
        public void HerTurunIstatistigiVar() =>
            Assert.AreEqual(Enum.GetValues(typeof(EnemyKind)).Length, EnemyManager.Types.Length);

        [Test]
        public void YeniEliteler()
        {
            foreach (var k in new[] { EnemyKind.KorAkrebi, EnemyKind.BlightQueen, EnemyKind.ForestTroll, EnemyKind.MushroomGiant, EnemyKind.FrostStalker, EnemyKind.FrozenKing, EnemyKind.ShroudWraith })
                Assert.IsTrue(EnemyRules.IsElite(k), k.ToString());
            Assert.IsFalse(EnemyRules.IsElite(EnemyKind.ObsidianGolem));
            Assert.IsTrue(EnemyRules.IsBoss(EnemyKind.MagmaGiant));
            Assert.AreEqual(1f, EnemyRules.CatchUpFor(EnemyKind.MagmaGiant, false, 200f, 25f), 1e-5f);
        }

        [Test]
        public void YeniElitelerinTemasAraligiVar()
        {
            foreach (var k in new[] { EnemyKind.KorAkrebi, EnemyKind.BlightQueen, EnemyKind.ForestTroll, EnemyKind.MushroomGiant, EnemyKind.FrostStalker, EnemyKind.FrozenKing, EnemyKind.ShroudWraith, EnemyKind.MagmaGiant })
                Assert.Greater(EnemyRules.ContactCooldown(k, false), 0f, k.ToString());
        }

        [Test]
        public void PrefabYedekleri()
        {
            var c = ScriptableObject.CreateInstance<RunConfig>();
            var objs = new[] { new GameObject("i"), new GameObject("e"), new GameObject("b"), new GameObject("m"), new GameObject("a") };
            c.enemyPrefab = objs[0]; c.elitePrefab = objs[1]; c.bossPrefab = objs[2]; c.magePrefab = objs[3]; c.scorpionPrefab = objs[4];
            try
            {
                foreach (EnemyKind k in Enum.GetValues(typeof(EnemyKind)))
                    if ((int)k >= (int)EnemyKind.MagmaSlime) Assert.IsNotNull(c.PrefabFor(k), k.ToString());
            }
            finally
            {
                foreach (var o in objs) UnityEngine.Object.DestroyImmediate(o);
                UnityEngine.Object.DestroyImmediate(c);
            }
        }
    }
}
