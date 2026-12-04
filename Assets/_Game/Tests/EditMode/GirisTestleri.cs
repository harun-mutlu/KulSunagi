using NUnit.Framework;

namespace KulSunagi.Tests
{
    /// <summary>Giriş: süzülerek iniş (1.5 sn) → kamera tam tur (3 sn) → 3-2-1-BAŞLA (her biri 0.75 sn).</summary>
    public class GirisTestleri
    {
        [Test]
        public void YukaridanSuzulerekIner()
        {
            Assert.AreEqual(12f, GirisKurallari.Height(0f), 1e-4f);
            Assert.AreEqual(0f, GirisKurallari.Height(1.5f), 1e-4f);
            Assert.AreEqual(0f, GirisKurallari.Height(5f), 1e-4f);
            for (float t = 0f; t < 1.5f; t += 0.1f) Assert.Greater(GirisKurallari.Height(t), GirisKurallari.Height(t + 0.1f));
            Assert.Less(GirisKurallari.Height(1.4f), 0.1f, "yere yaklaşınca yavaşlar");
        }

        [Test]
        public void IniseBirKezDegdi()
        {
            Assert.IsTrue(GirisKurallari.Landed(1.51f, 0.02f));
            Assert.IsFalse(GirisKurallari.Landed(1.4f, 0.02f));
            Assert.IsFalse(GirisKurallari.Landed(1.6f, 0.02f));
        }

        [Test]
        public void KameraTamTurAtar()
        {
            Assert.AreEqual(0f, GirisKurallari.OrbitAngle(1f), 1e-4f);
            Assert.AreEqual(0f, GirisKurallari.OrbitAngle(1.5f), 1e-4f);
            Assert.AreEqual(180f, GirisKurallari.OrbitAngle(3f), 1e-3f);
            Assert.AreEqual(360f, GirisKurallari.OrbitAngle(4.5f), 1e-4f);
            Assert.AreEqual(360f, GirisKurallari.OrbitAngle(7f), 1e-4f, "tur bitince oyuncunun açısına döner (360 = 0)");
        }

        [Test]
        public void GeriSayim()
        {
            Assert.AreEqual(-1, GirisKurallari.CountNumber(3f));
            Assert.AreEqual(3, GirisKurallari.CountNumber(4.6f));
            Assert.AreEqual(2, GirisKurallari.CountNumber(5.6f));
            Assert.AreEqual(1, GirisKurallari.CountNumber(6.6f));
            Assert.AreEqual(0, GirisKurallari.CountNumber(7.4f), "BAŞLA!");
            Assert.AreEqual(-1, GirisKurallari.CountNumber(7.6f));
            Assert.AreEqual(7.5f, GirisKurallari.Total, 1e-4f);
            Assert.AreEqual(6.75f, GirisKurallari.GoTime, 1e-4f, "oyun BAŞLA'da başlar");
        }

        [Test]
        public void GirisSirasindaSaatDurur()
        {
            Assert.IsFalse(GirisKurallari.ClockRuns(true));
            Assert.IsTrue(GirisKurallari.ClockRuns(false));
            Assert.IsFalse(GirisKurallari.ControlsOn(0.1f), "giriş atlanamaz");
            Assert.IsFalse(GirisKurallari.ControlsOn(GirisKurallari.GoTime - 0.01f));
            Assert.IsTrue(GirisKurallari.ControlsOn(GirisKurallari.GoTime));
        }
    }
}
