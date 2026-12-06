using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class GuncellemeTestleri
    {
        [Test]
        public void YalnizDahaYeniSurumGuncellenir()
        {
            Assert.IsTrue(SurumKurallari.DahaYeni("v0.3.0", "0.2.0"));
            Assert.IsTrue(SurumKurallari.DahaYeni("v0.10.0", "0.9.5"), "sayısal karşılaştırma, yazı değil");
            Assert.IsFalse(SurumKurallari.DahaYeni("v0.3.0", "0.3.0"));
            Assert.IsFalse(SurumKurallari.DahaYeni("v0.2.9", "0.3.0"), "eski sürüme inmez");
            Assert.IsTrue(SurumKurallari.DahaYeni("1", "0.9"));
        }

        [Test]
        public void BozukEtiketGuncellemez()
        {
            Assert.IsFalse(SurumKurallari.DahaYeni("son-surum", "0.2.0"));
            Assert.IsFalse(SurumKurallari.DahaYeni(null, "0.2.0"));
            Assert.IsFalse(SurumKurallari.DahaYeni("", "0.2.0"));
        }

        [Test]
        public void GitHubCevabindanKurulumSecilir()
        {
            const string json = "{\"tag_name\":\"v0.3.0\",\"draft\":false,\"assets\":[" +
                "{\"id\":11,\"name\":\"notlar.txt\",\"size\":5}," +
                "{\"id\":42,\"name\":\"KulSunagi_Kurulum_0.3.0.exe\",\"size\":447000000}]}";
            var s = SurumKurallari.Coz(json);
            Assert.AreEqual("v0.3.0", s.tag_name);
            var v = SurumKurallari.Kurulum(s);
            Assert.AreEqual(42, v.id);
            Assert.AreEqual(447000000, v.size);
            Assert.AreEqual("0.3.0", SurumKurallari.Sade(s.tag_name));
        }

        [Test]
        public void KurulumYoksaYaDaTaslaksaGuncellenmez()
        {
            Assert.IsNull(SurumKurallari.Kurulum(SurumKurallari.Coz("{\"tag_name\":\"v1.0.0\",\"assets\":[{\"id\":1,\"name\":\"a.zip\"}]}")));
            Assert.IsNull(SurumKurallari.Kurulum(SurumKurallari.Coz("{\"tag_name\":\"v1.0.0\",\"draft\":true,\"assets\":[{\"id\":1,\"name\":\"KulSunagi_Kurulum_1.0.0.exe\"}]}")));
            Assert.IsNull(SurumKurallari.Coz("bozuk"));
        }
    }
}
