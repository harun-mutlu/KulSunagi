using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    /// <summary>Atılmayla geçilen boss saldırıları: Kemik Çemberi ve Ateş Duvarı.</summary>
    public class AtilmaTestleri
    {
        [Test]
        public void CemberUyarida_Daralmaz_SonraDaralir()
        {
            Assert.AreEqual(DashHazardRules.RingStart, DashHazardRules.RingRadius(0f), 1e-5f);
            Assert.AreEqual(DashHazardRules.RingStart, DashHazardRules.RingRadius(DashHazardRules.RingWindup), 1e-5f);
            Assert.Less(DashHazardRules.RingRadius(DashHazardRules.RingWindup + 1f), DashHazardRules.RingStart);
            Assert.IsTrue(DashHazardRules.RingDone(DashHazardRules.RingWindup + DashHazardRules.RingStart / DashHazardRules.RingSpeed + 0.01f));
        }

        [Test]
        public void CemberUstundenGecerseVurur_AtilirsanGecersin()
        {
            Assert.IsTrue(DashHazardRules.RingHits(4f, 4.1f, 3.9f, false));
            Assert.IsFalse(DashHazardRules.RingHits(4f, 4.1f, 3.9f, true), "atılırken içinden geçersin");
            Assert.IsFalse(DashHazardRules.RingHits(2f, 4.1f, 3.9f, false), "halka henüz gelmedi");
            Assert.IsFalse(DashHazardRules.RingHits(6f, 4.1f, 3.9f, false), "halka çoktan geçti (dışarıdasın)");
            Assert.IsFalse(DashHazardRules.RingHits(8f, 8f, 8f, false), "uyarıda (daralmıyorken) vurmaz");
            // Hızlandırılmış zamanda büyük adım atlanmaz
            Assert.IsTrue(DashHazardRules.RingHits(3f, 5f, 1f, false));
        }

        [Test]
        public void CemberMerkezdeBekleyeniDeBulur()
        {
            Assert.IsTrue(DashHazardRules.RingHits(0f, 0.1f, 0f, false), "kaçmayan merkezde vurulur: atılmak şart");
        }

        [Test]
        public void DuvarIlerler_YanaKacilmaz()
        {
            Assert.AreEqual(-DashHazardRules.WallStartBack, DashHazardRules.WallOffset(0f), 1e-5f);
            Assert.AreEqual(-DashHazardRules.WallStartBack, DashHazardRules.WallOffset(DashHazardRules.WallWindup), 1e-5f);
            Assert.IsTrue(DashHazardRules.WallHits(5f, 0f, 4.9f, 5.1f, false));
            Assert.IsTrue(DashHazardRules.WallHits(5f, 12f, 4.9f, 5.1f, false), "duvar çok geniş: yana kaçmak yetmez");
            Assert.IsFalse(DashHazardRules.WallHits(5f, DashHazardRules.WallHalfWidth + 1f, 4.9f, 5.1f, false));
            Assert.IsFalse(DashHazardRules.WallHits(5f, 0f, 4.9f, 5.1f, true), "atılırken içinden geçersin");
            Assert.IsFalse(DashHazardRules.WallHits(5f, 0f, 2f, 2f, false), "uyarıda vurmaz");
            Assert.IsTrue(DashHazardRules.WallDone(DashHazardRules.WallWindup + (DashHazardRules.WallTravel + DashHazardRules.WallStartBack) / DashHazardRules.WallSpeed + 0.01f));
        }

        [Test]
        public void DuvarYerelKonum()
        {
            DashHazards.Clear();
            DashHazards.SpawnWall(Vector3.zero, Vector3.forward, 10f);
            var w = DashHazards.Walls[0];
            var l = w.Local(new Vector3(3f, 5f, 7f));
            Assert.AreEqual(7f, l.x, 1e-4f, "ileri");
            Assert.AreEqual(3f, Mathf.Abs(l.y), 1e-4f, "yan");
            DashHazards.Clear();
        }

        [Test]
        public void AtilmaPenceresiAtilmadanUzun()
        {
            Assert.Greater(DashHazardRules.DodgeWindow, PlayerController.DashDuration, "zamanlama biraz affedici");
            Assert.Less(DashHazardRules.DodgeWindow, 0.5f);
        }

        [Test]
        public void EjderhaDuvariSiraylaKullanir()
        {
            Assert.AreEqual(DragonAttack.Wall, DragonRules.Pick(9f, 2));
            Assert.AreEqual(DragonAttack.Wall, DragonRules.Pick(16f, 1), "uzaktayken de duvar gelir");
        }

        [Test]
        public void TehlikelerTekHamledeOldurmez()
        {
            float k = SpawnSchedule.DamageMultiplier(900f) / SpawnSchedule.DamageMultiplier(240f);
            Assert.Less(DashHazardRules.RingDamage * k, 150f * 0.4f);
            Assert.Less(DashHazardRules.WallDamage * k, 150f * 0.4f);
        }
    }
}
