using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    public class GorusTestleri
    {
        static readonly Bounds Agac = new Bounds(new Vector3(0f, 4f, 0f), new Vector3(3f, 8f, 3f));

        [Test]
        public void AradakiAgaciKeser()
        {
            Assert.IsTrue(GorusKurallari.KesiyorMu(new Vector3(-10f, 6f, 0f), new Vector3(10f, 1f, 0f), Agac, 0f));
        }

        [Test]
        public void YanindanGecenCizgiKesmez()
        {
            Assert.IsFalse(GorusKurallari.KesiyorMu(new Vector3(-10f, 6f, 5f), new Vector3(10f, 1f, 5f), Agac, 0.5f));
        }

        [Test]
        public void OyuncununArkasindakiAgacKesilmez()
        {
            // Kamera → oyuncu çizgisi ağaçtan önce biter
            Assert.IsFalse(GorusKurallari.KesiyorMu(new Vector3(-20f, 10f, 0f), new Vector3(-5f, 1f, 0f), Agac, 0.5f));
        }

        [Test]
        public void PayKenardanGecenDaliYakalar()
        {
            var a = new Vector3(-10f, 6f, 1.8f);
            var b = new Vector3(10f, 1f, 1.8f);
            Assert.IsFalse(GorusKurallari.KesiyorMu(a, b, Agac, 0f));
            Assert.IsTrue(GorusKurallari.KesiyorMu(a, b, Agac, GorusKurallari.Pay));
        }

        [Test]
        public void DikeyCizgiDeCalisir()
        {
            Assert.IsTrue(GorusKurallari.KesiyorMu(new Vector3(0f, 20f, 0f), new Vector3(0f, 1f, 0f), Agac, 0f));
            Assert.IsFalse(GorusKurallari.KesiyorMu(new Vector3(4f, 20f, 0f), new Vector3(4f, 1f, 0f), Agac, 0f));
        }

        [Test]
        public void SaydamlikYumusakIniVeOturur()
        {
            float a = 1f;
            a = GorusKurallari.Yaklas(a, GorusKurallari.Saydamlik, 1f / 60f);
            Assert.That(a, Is.LessThan(1f).And.GreaterThan(GorusKurallari.Saydamlik));
            for (int i = 0; i < 120; i++) a = GorusKurallari.Yaklas(a, GorusKurallari.Saydamlik, 1f / 60f);
            Assert.AreEqual(GorusKurallari.Saydamlik, a);
        }
    }
}
