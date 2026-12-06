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

        [Test]
        public void SurumListesiVeYamaListesiCozulur()
        {
            var liste = SurumKurallari.ListeCoz("[{\"tag_name\":\"v0.3.2\",\"assets\":[{\"id\":7,\"name\":\"d_abc.gz\",\"size\":9}]},{\"tag_name\":\"v0.3.1\",\"assets\":[]}]");
            Assert.AreEqual(2, liste.Length);
            Assert.AreEqual(7, liste[0].assets[0].id);
            var m = SurumKurallari.ManifestCoz("{\"surum\":\"0.3.2\",\"dosyalar\":[{\"yol\":\"KulSunagi_Data/Managed/Assembly.dll\",\"sha\":\"" + new string('a', 64) + "\",\"boy\":12}]}");
            Assert.AreEqual("0.3.2", m.surum);
            Assert.AreEqual(12, m.dosyalar[0].boy);
            Assert.AreEqual("d_" + new string('a', 32) + ".gz", SurumKurallari.YamaAdi(m.dosyalar[0].sha));
            Assert.IsNull(SurumKurallari.ListeCoz(null));
        }

        [Test]
        public void BuyukYamaYerineTamKurulum()
        {
            Assert.IsTrue(SurumKurallari.YamaDeger(5_000_000, 470_000_000), "kod yaması birkaç MB");
            Assert.IsFalse(SurumKurallari.YamaDeger(400_000_000, 470_000_000), "neredeyse hepsi değiştiyse installer");
            Assert.IsTrue(SurumKurallari.YamaDeger(0, 470_000_000));
        }

        [Test]
        public void UygulamaBetigiOyunuBekleyipKopyalarVeYenidenAcar()
        {
            string b = SurumKurallari.UygulamaBetigi(4242, @"C:\Temp\yeni\", @"C:\Users\a\AppData\Local\Programs\Kül Sunağı", "KulSunagi.exe", "0.3.2", true);
            StringAssert.Contains("Wait-Process -Id 4242", b);
            StringAssert.Contains(@"$hedef = 'C:\Users\a\AppData\Local\Programs\Kül Sunağı'", b);
            StringAssert.Contains(@"$kaynak = 'C:\Temp\yeni'", b);
            StringAssert.Contains("Copy-Item", b);
            StringAssert.Contains("DisplayVersion -Value '0.3.2'", b);
            StringAssert.Contains("Start-Process", b);
            Assert.IsFalse(SurumKurallari.UygulamaBetigi(-1, "a", "b", "c.exe", "1", false).Contains("Start-Process"), "denemede oyunu açmaz");
            StringAssert.Contains("'O''Brien'", SurumKurallari.UygulamaBetigi(1, "a", "O'Brien", "c.exe", "1", false), "tırnak kaçar");
        }
    }
}
