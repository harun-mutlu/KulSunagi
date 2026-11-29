using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    public class CozunurlukTestleri
    {
        [Test]
        public void SecenekleriMonitoreGoreSinirlar()
        {
            var o = GameSettings.ResolutionOptions(2560, 1440);
            Assert.AreEqual(new Vector2Int(2560, 1440), o.Last());
            Assert.IsTrue(o.All(r => r.x <= 2560 && r.y <= 1440));
            Assert.Contains(new Vector2Int(1920, 1080), o);
            Assert.IsFalse(o.Contains(new Vector2Int(3840, 2160)));
        }

        [Test]
        public void DortKeKadarDesteklerUstunuKeser()
        {
            var o = GameSettings.ResolutionOptions(5120, 2880);
            Assert.AreEqual(new Vector2Int(3840, 2160), o.Last());
            Assert.Contains(new Vector2Int(2560, 1440), o);
        }

        [Test]
        public void StandartDisiYerelCozunurlukEklenir()
        {
            var o = GameSettings.ResolutionOptions(3440, 1440);
            Assert.AreEqual(new Vector2Int(3440, 1440), o.Last());
            Assert.Contains(new Vector2Int(2560, 1440), o);
            CollectionAssert.AreEqual(o.OrderBy(r => r.x * r.y).ToList(), o);
        }

        [Test]
        public void KayitYoksaYaDaGecersizseYerelSecilir()
        {
            Assert.AreEqual(new Vector2Int(2560, 1440), GameSettings.ResolveResolution(0, 0, 2560, 1440));
            Assert.AreEqual(new Vector2Int(2560, 1440), GameSettings.ResolveResolution(3840, 2160, 2560, 1440));
            Assert.AreEqual(new Vector2Int(2560, 1440), GameSettings.ResolveResolution(1234, 567, 2560, 1440));
            Assert.AreEqual(new Vector2Int(1920, 1080), GameSettings.ResolveResolution(1920, 1080, 2560, 1440));
        }

        [Test]
        public void SecimBasaVeSonaSarar()
        {
            var o = GameSettings.ResolutionOptions(1920, 1080);
            Assert.AreEqual(o[0], GameSettings.StepResolution(o.Last(), 1, 1920, 1080));
            Assert.AreEqual(o.Last(), GameSettings.StepResolution(o[0], -1, 1920, 1080));
        }
    }
}
