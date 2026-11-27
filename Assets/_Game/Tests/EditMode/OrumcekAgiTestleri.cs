using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    /// <summary>Örümcek Anası'nın Ağ Atışı.</summary>
    public class OrumcekAgiTestleri
    {
        [Test]
        public void IlkAgOyuncununOnune()
        {
            var o = WebRules.Offset(0, Vector3.right);
            Assert.Greater(o.x, 0f);
            Assert.AreEqual(0f, o.z, 1e-4f);
            Assert.Less(o.magnitude, WebRules.Radius, "oyuncu ağın kenarında başlar, geri dönerse çıkar");
        }

        [Test]
        public void YanAglarArasindaGecitVar()
        {
            var a = WebRules.Offset(1, Vector3.forward);
            var b = WebRules.Offset(0, Vector3.forward);
            Assert.Greater((a - b).magnitude, WebRules.Radius * 2f, "ön ve yan ağlar birleşmez");
            Assert.AreEqual(WebRules.Offset(1, Vector3.forward).magnitude, WebRules.Offset(2, Vector3.forward).magnitude, 1e-4f);
            Assert.AreEqual(Vector3.forward * 1.5f, WebRules.Offset(0, Vector3.zero), "yön yoksa ileri");
        }

        [Test]
        public void AgYavaslatirAmaDurdurmaz()
        {
            Assert.Greater(WebRules.SlowMul, 0.4f);
            Assert.Less(WebRules.SlowMul, 1f);
            Assert.IsTrue(WebRules.Inside(Vector3.zero, new Vector3(1f, 0f, 1f)));
            Assert.IsFalse(WebRules.Inside(Vector3.zero, new Vector3(WebRules.Radius + 0.1f, 0f, 0f)));
            Assert.Less(WebRules.Land + WebRules.Duration, WebRules.Interval + 0.5f, "ağlar birikip alanı kaplamaz");
        }
    }
}
