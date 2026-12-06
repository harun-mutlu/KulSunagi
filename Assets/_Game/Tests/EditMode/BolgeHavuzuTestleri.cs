using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class BolgeHavuzuTestleri
    {
        static HashSet<EnemyKind> Havuz(RegionId r)
        {
            var s = new HashSet<EnemyKind>();
            for (int t = 0; t <= 1200; t += 30) for (int i = 0; i < 1000; i++) s.Add(SpawnSchedule.PickKind(r, t, i / 1000f));
            return s;
        }

        [Test]
        public void LavdaYalnizLavMoblari() =>
            CollectionAssert.AreEquivalent(new[] { EnemyKind.MagmaSlime, EnemyKind.Scorpion, EnemyKind.EmberSpirit, EnemyKind.Exploder, EnemyKind.ObsidianGolem }, Havuz(RegionId.LavSunagi));

        [Test]
        public void OrmanVeMezarliktaLavMobuYok([Values(RegionId.KulluOrman, RegionId.DonmusMezarlik)] RegionId r)
        {
            var h = Havuz(r);
            foreach (var k in new[] { EnemyKind.Scorpion, EnemyKind.Exploder, EnemyKind.MagmaSlime, EnemyKind.EmberSpirit, EnemyKind.ObsidianGolem }) Assert.IsFalse(h.Contains(k), k.ToString());
            Assert.IsTrue(h.Contains(EnemyKind.Minion) && h.Contains(EnemyKind.Spider));
        }

        [Test]
        public void LavBaslangictaYalnizBalcik() => Assert.AreEqual(EnemyKind.MagmaSlime, SpawnSchedule.PickKind(RegionId.LavSunagi, 10f, 0.01f));

        [Test]
        public void LavPaylariEsiklerleAcilir()
        {
            int Say(float t, EnemyKind k) { int n = 0; for (int i = 0; i < 1000; i++) if (SpawnSchedule.PickKind(RegionId.LavSunagi, t, i / 1000f) == k) n++; return n; }
            Assert.AreEqual(1000, Say(30f, EnemyKind.MagmaSlime), "ilk dakika yalnız balçık");
            Assert.AreEqual(0, Say(200f, EnemyKind.ObsidianGolem), "golem 210 sn'den önce gelmez");
            Assert.That(Say(600f, EnemyKind.MagmaSlime), Is.InRange(400, 500), "geç dakikada balçık ~%45");
            Assert.That(Say(600f, EnemyKind.ObsidianGolem), Is.InRange(100, 140));
        }

        [Test]
        public void LavSurusu()
        {
            for (int i = 0; i < 8; i++) CollectionAssert.Contains(new[] { EnemyKind.MagmaSlime, EnemyKind.Scorpion, EnemyKind.Exploder }, SwarmSchedule.Kind(RegionId.LavSunagi, i));
        }

        [Test]
        public void OrmanSurusuDegismedi()
        {
            CollectionAssert.AreEqual(new[] { EnemyKind.Minion, EnemyKind.Bug, EnemyKind.Rogue, EnemyKind.Spider },
                Enumerable.Range(0, 4).Select(i => SwarmSchedule.Kind(RegionId.KulluOrman, i)).ToArray());
        }

        [Test]
        public void HerBolgeEliteleriniEsitVerir([Values] RegionId r)
        {
            var s = new HashSet<EnemyKind>();
            for (int i = 0; i < 300; i++) s.Add(EnemyRules.PickElite(r, i / 300f));
            Assert.AreEqual(r == RegionId.LavSunagi ? 4 : 3, s.Count, "lavda Ateş Elementali dördüncü elite");
            CollectionAssert.AreEquivalent(EnemyRules.ElitesOf(r), s);
            foreach (var k in s) Assert.IsTrue(EnemyRules.IsElite(k));
        }

        [Test]
        public void TaziYalnizLavda()
        {
            Assert.IsFalse(EnemyRules.ElitesOf(RegionId.KulluOrman).Contains(EnemyKind.Hound));
            Assert.IsFalse(EnemyRules.ElitesOf(RegionId.DonmusMezarlik).Contains(EnemyKind.Hound));
            Assert.IsTrue(EnemyRules.ElitesOf(RegionId.LavSunagi).Contains(EnemyKind.Hound));
        }

        [Test]
        public void RollBirdeTasmaz() => Assert.AreEqual(EnemyRules.ElitesOf(RegionId.LavSunagi)[EnemyRules.ElitesOf(RegionId.LavSunagi).Length - 1], EnemyRules.PickElite(RegionId.LavSunagi, 1f));
    }
}
