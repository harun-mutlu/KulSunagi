using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    /// <summary>Orman ve Mezarlık elitelerinin kuralları (Faz C).</summary>
    public class EliteKurallariTestleri
    {
        [Test]
        public void TrolKayaFirlatir()
        {
            Assert.GreaterOrEqual(EnemyRules.TrollRock.WarnTime, UyariKurallari.EnAz);
            Assert.GreaterOrEqual(EnemyRules.TrollRock.WarnTime, EnemyRules.TrollRock.Windup + EnemyRules.TrollRock.Flight);
            Assert.IsTrue(EnemyRules.TrollRock.CanThrow(10f, 0f));
            Assert.IsFalse(EnemyRules.TrollRock.CanThrow(3f, 0f), "çok yakın: tokmak");
            Assert.IsFalse(EnemyRules.TrollRock.CanThrow(25f, 0f), "çok uzak");
            Assert.IsFalse(EnemyRules.TrollRock.CanThrow(10f, 1f), "bekleme sürüyor");
            Assert.AreEqual(1.4f, EnemyRules.ContactMul(EnemyKind.ForestTroll, 0f), 1e-5f, "tokmak vuruşu");
            Assert.AreEqual(EnemyRules.TrollRock.FirstDelay, EnemyRules.FirstAttackDelay(EnemyKind.ForestTroll));
        }

        [Test]
        public void ZehirBulutuEnEskisiniSiler()
        {
            var z = new ZehirBulutlari();
            for (int i = 0; i < EnemyRules.MushroomCloud.MaxClouds + 3; i++) z.Add(new Vector3(i * 10f, 0f, 0f), 1.8f, 5f, 1f);
            Assert.AreEqual(EnemyRules.MushroomCloud.MaxClouds, z.Count);
            Assert.IsFalse(z.Inside(Vector3.zero, out _), "en eskisi silindi");
            Assert.IsFalse(z.Inside(new Vector3(20f, 0f, 0f), out _));
            Assert.IsTrue(z.Inside(new Vector3(30f, 0f, 0f), out _));
            Assert.IsTrue(z.Inside(new Vector3((EnemyRules.MushroomCloud.MaxClouds + 2) * 10f, 0f, 0f), out float dmg));
            Assert.AreEqual(1f, dmg);
            z.Clear();
            Assert.AreEqual(0, z.Count);
        }

        [Test]
        public void ZehirBulutuSuresiBitinceDuser()
        {
            var z = new ZehirBulutlari();
            z.Add(Vector3.zero, 1.8f, 5f, 2f);
            z.Add(Vector3.right * 10f, 4.5f, 6f, 2f);
            z.Tick(5.1f);
            Assert.AreEqual(1, z.Count);
            Assert.IsFalse(z.Inside(Vector3.zero, out _));
            Assert.IsTrue(z.Inside(Vector3.right * 9f, out _));
            z.Tick(1f);
            Assert.AreEqual(0, z.Count);
        }

        [Test]
        public void MantarBulutlariUygun()
        {
            Assert.Greater(EnemyRules.MushroomCloud.DeathRadius, EnemyRules.MushroomCloud.Radius);
            Assert.Less(EnemyRules.MushroomCloud.DropInterval, EnemyRules.MushroomCloud.Life);
        }

        [Test]
        public void AvciAlcakVeKisaSicrar()
        {
            Assert.Less(EnemyRules.StalkerLeap.Params.MaxRange, EnemyRules.HoundLeap.Params.MaxRange);
            Assert.Less(EnemyRules.StalkerLeap.Params.Height, EnemyRules.HoundLeap.Params.Height);
            Assert.GreaterOrEqual(EnemyRules.StalkerLeap.Params.Radius, 2f);
            Assert.AreEqual(EnemyRules.HoundLeap.MaxRange, EnemyRules.HoundLeap.Params.MaxRange, "tazı değerleri aynı kaldı");
            Assert.IsTrue(EnemyRules.LeapOf(EnemyKind.Hound, out var h));
            Assert.AreEqual(EnemyRules.HoundLeap.Params.Radius, h.Radius);
            Assert.IsTrue(EnemyRules.LeapOf(EnemyKind.FrostStalker, out var s));
            Assert.AreEqual(EnemyRules.StalkerLeap.Params.Radius, s.Radius);
            Assert.IsFalse(EnemyRules.LeapOf(EnemyKind.Minion, out _));
            Assert.IsTrue(s.CanStart(5f, 0f));
            Assert.IsFalse(s.CanStart(10f, 0f));
            Assert.AreEqual(0f, s.Arc(0f), 1e-5f);
            Assert.AreEqual(s.Height, s.Arc(0.5f), 1e-5f);
            Assert.Less((s.Landing(Vector3.zero, new Vector3(30f, 0f, 0f))).magnitude, s.MaxRange + 0.01f);
            Assert.Greater(EnemyRules.StalkerLeap.SlowDuration, 0f);
            Assert.Less(EnemyRules.StalkerLeap.SlowMul, 1f);
        }

        [Test]
        public void KralIskeletCagirir()
        {
            Assert.AreEqual(EnemyKind.Minion, EnemyRules.KingSummon.Child);
            Assert.AreEqual(3, EnemyRules.KingSummon.Count);
            Assert.Less(EnemyRules.KingSummon.Windup, EnemyRules.KingSummon.Interval);
            Assert.AreEqual(EnemyRules.KingSummon.FirstDelay, EnemyRules.FirstAttackDelay(EnemyKind.FrozenKing));
            Assert.AreEqual(0, EnemyRules.SplitRoom(SpawnSchedule.MaxAliveAt(300f) + SwarmSchedule.Headroom, 300f, EnemyRules.KingSummon.Count));
        }

        [Test]
        public void HayaletSoluklasinca()
        {
            Assert.IsTrue(EnemyRules.IgnoresObstacles(EnemyKind.ShroudWraith));
            Assert.IsTrue(EnemyRules.IgnoresObstacles(EnemyKind.Bug));
            Assert.IsFalse(EnemyRules.IgnoresObstacles(EnemyKind.Minion));
            Assert.IsFalse(EnemyRules.WraithPhase.TakesDamage(0.5f));
            Assert.IsTrue(EnemyRules.WraithPhase.TakesDamage(0f));
            Assert.AreEqual(0f, EnemyRules.DamageAfterPhase(500f, true));
            Assert.AreEqual(500f, EnemyRules.DamageAfterPhase(500f, false));
            Assert.AreEqual(EnemyRules.WraithPhase.FirstDelay, EnemyRules.FirstAttackDelay(EnemyKind.ShroudWraith));
            Assert.Less(EnemyRules.WraithPhase.Duration, EnemyRules.WraithPhase.Interval);
            var at = EnemyRules.WraithPhase.ReappearAt(new Vector3(3f, 0f, 2f), 1.1f);
            Assert.AreEqual(EnemyRules.WraithPhase.ReappearDistance, (at - new Vector3(3f, 0f, 2f)).magnitude, 1e-4f);
        }
    }
}
