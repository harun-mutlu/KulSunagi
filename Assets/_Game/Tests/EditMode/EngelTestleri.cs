using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    /// <summary>Aşılmaz engeller ve düşmanların dolanması (Görsel Aşama 2, Görev 6).</summary>
    public class EngelTestleri
    {
        readonly object a = new object(), b = new object();

        [SetUp] public void Kur() => Engeller.Temizle();
        [TearDown] public void Bitir() => Engeller.Temizle();

        [Test]
        public void OndekiEngeldenSaparakGecer()
        {
            Engeller.Ekle(new Vector2(3f, 0f), 1f, a);
            var d = Engeller.Kacin(Vector2.zero, Vector2.right, 0.4f);
            Assert.Greater(d.x, 0f);
            Assert.Greater(Mathf.Abs(d.y), 0.3f);
            Assert.AreEqual(1f, d.magnitude, 1e-4f);
        }

        [Test]
        public void EngelYoksaYonDegismez()
        {
            var dir = new Vector2(0.6f, 0.8f);
            Assert.AreEqual(dir, Engeller.Kacin(new Vector2(5f, 5f), dir, 0.4f));
            // Yandaki/arkadaki engel yönü değiştirmez
            Engeller.Ekle(new Vector2(5f, 9f), 1f, a);
            Engeller.Ekle(new Vector2(2f, 2f), 1f, b);
            Assert.AreEqual(Vector2.right, Engeller.Kacin(new Vector2(5f, 5f), Vector2.right, 0.4f));
        }

        [Test]
        public void IcindeyseDisariItilir()
        {
            Engeller.Ekle(new Vector2(3f, 0f), 1f, a);
            var p = Engeller.DisariIt(new Vector2(3.2f, 0f), 0.5f);
            Assert.GreaterOrEqual((p - new Vector2(3f, 0f)).magnitude, 1.5f - 1e-4f);
            // Dışarıdaki nokta değişmez
            Assert.AreEqual(new Vector2(6f, 0f), Engeller.DisariIt(new Vector2(6f, 0f), 0.5f));
        }

        [Test]
        public void IkiEngelArasindaSikismaz()
        {
            Engeller.Ekle(new Vector2(4f, 1.1f), 1f, a);
            Engeller.Ekle(new Vector2(4f, -1.1f), 1f, b);
            var target = new Vector2(10f, 0f);
            var p = Vector2.zero;
            for (int i = 0; i < 200 && (target - p).magnitude > 0.2f; i++)
            {
                var dir = Engeller.Kacin(p, (target - p).normalized, 0.4f);
                p = Engeller.DisariIt(p + dir * 0.1f, 0.4f);
            }
            Assert.Greater(p.x, 8f, p.ToString());
        }

        [Test]
        public void CikarSahibininDairesiniSiler()
        {
            Engeller.Ekle(new Vector2(3f, 0f), 1f, a);
            Engeller.Ekle(new Vector2(3f, 5f), 1f, a);
            Engeller.Ekle(new Vector2(-3f, 0f), 1f, b);
            Assert.AreEqual(3, Engeller.Sayi);
            Engeller.Cikar(a);
            Assert.AreEqual(1, Engeller.Sayi);
            Assert.AreEqual(Vector2.right, Engeller.Kacin(Vector2.zero, Vector2.right, 0.4f));
        }
    }
}
