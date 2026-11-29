using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    /// <summary>Düşmanların yokuş tırmanması ve uçurumdan düşmesi.</summary>
    public class TirmanmaTestleri
    {
        [Test]
        public void DuzdeVeIniste()
        {
            Assert.AreEqual(1f, Tirmanma.HizCarpani(0f, 0.05f, 3.4f));
            Assert.AreEqual(1f, Tirmanma.HizCarpani(-0.5f, 0.05f, 3.4f));
            Assert.AreEqual(1f, Tirmanma.HizCarpani(0.1f, 0f, 3.4f));
        }

        [Test]
        public void RampadaBirazYavaslar()
        {
            float m = Tirmanma.HizCarpani(0.45f, 1f, 3.4f);
            Assert.That(m, Is.InRange(0.5f, 0.8f));
        }

        [Test]
        public void UcurumaTirmanamaz()
        {
            Assert.AreEqual(0f, Tirmanma.HizCarpani(0.5f, 0.1f, 5.2f));
            Assert.AreEqual(0f, Tirmanma.HizCarpani(0.11f, 0.1f, 3.4f));
            Assert.Greater(Tirmanma.HizCarpani(0.07f, 0.1f, 3.4f), 0f);   // yürünebilir yamaç (≈35°)
        }

        [Test]
        public void AdimKucukKivrimdaTakilmaz()
        {
            // İlk 5 cm'de 1,2 eğim, sonra düz: 0,25 m ölçeğinde yürünür (oyuncu da geçer)
            System.Func<float, float, float> h = (x, z) => x <= 0f ? 0f : Mathf.Min(0.06f, x * 1.2f);
            var m = Tirmanma.Adim(h, new Vector3(0f, 0f, 0f), 0.05f, 0f, 1f / 60f);
            Assert.Greater(m.x, 0f);
        }

        [Test]
        public void AdimDuvardaDurupKayar()
        {
            // x > 0.1'de 5 m'lik duvar; çapraz giden mob z boyunca kayar
            System.Func<float, float, float> h = (x, z) => x > 0.1f ? 5f : 0f;
            var m = Tirmanma.Adim(h, new Vector3(0f, 0f, 0f), 0.035f, 0.035f, 1f / 60f);
            Assert.AreEqual(0f, m.x);
            Assert.Greater(m.y, 0f);
            var dur = Tirmanma.Adim(h, new Vector3(0f, 0f, 0f), 0.05f, 0f, 1f / 60f);
            Assert.AreEqual(Vector2.zero, dur);
        }

        [Test]
        public void AdimYokustaYavaslarInisteYavaslamaz()
        {
            System.Func<float, float, float> yokus = (x, z) => x * 0.45f;
            var m = Tirmanma.Adim(yokus, new Vector3(0f, 0f, 0f), 0.05f, 0f, 1f / 60f);
            Assert.That(m.x, Is.InRange(0.02f, 0.045f));
            var n = Tirmanma.Adim(yokus, new Vector3(0f, 0f, 0f), -0.05f, 0f, 1f / 60f);
            Assert.AreEqual(-0.05f, n.x, 1e-5f);
        }

        [Test]
        public void UcurumdanDuser()
        {
            float y = 20f, vy = 0f, t = 0f;
            while (y > 0f && t < 5f) { y = Tirmanma.Yukseklik(y, ref vy, 0f, 0.01f); t += 0.01f; }
            Assert.AreEqual(0f, y);
            Assert.AreEqual(0f, vy);
            Assert.That(t, Is.InRange(1.1f, 1.4f));   // √(2·20/26) ≈ 1.24 s
        }

        [Test]
        public void KucukBasamaktaDusmez()
        {
            float vy = 0f;
            Assert.AreEqual(1.0f, Tirmanma.Yukseklik(1.3f, ref vy, 1.0f, 0.016f));
            Assert.AreEqual(0f, vy);
            // Yokuş yukarı: hemen zemine çıkar
            Assert.AreEqual(2f, Tirmanma.Yukseklik(1.5f, ref vy, 2f, 0.016f));
        }

        [Test]
        public void MermiDuzdeVeYokustaZemineUyar()
        {
            Assert.AreEqual(1.5f, Tirmanma.MermiYuksekligi(1.5f, 0f, 1.5f, 0.2f, out bool c1), 1e-4f);
            Assert.IsFalse(c1);
            // yumuşak yokuş yukarı: zemini izler
            Assert.AreEqual(1.6f, Tirmanma.MermiYuksekligi(1.5f, 0.1f, 1.5f, 0.2f, out bool c2), 1e-4f);
            Assert.IsFalse(c2);
            // yumuşak iniş: zemini izler
            Assert.AreEqual(1.45f, Tirmanma.MermiYuksekligi(1.5f, -0.05f, 1.5f, 0.2f, out _), 1e-4f);
        }

        [Test]
        public void MermiUcurumdanAsagiSarkmaz()
        {
            // Tepeden çıkınca zemin 20 m aşağıda: mermi uçurum yüzüne yapışmaz, yavaşça alçalır
            float y = 21.5f;
            for (int i = 0; i < 10; i++) y = Tirmanma.MermiYuksekligi(y, 0f, 1.5f, 0.2f, out _);
            Assert.That(y, Is.InRange(20f, 21.5f));
            Assert.AreEqual(21.5f - Tirmanma.MermiInis * 2f, y, 1e-3f);
        }

        [Test]
        public void MermiUcurumDuvarinaCarpar()
        {
            Tirmanma.MermiYuksekligi(1.5f, 20f, 1.5f, 0.2f, out bool carpti);
            Assert.IsTrue(carpti);
        }

        [Test]
        public void YalnizErisilenYukseklikHedeflenir()
        {
            Assert.IsTrue(Tirmanma.Hedeflenir(10f, 10.5f, 8f), "aynı düzlük");
            Assert.IsTrue(Tirmanma.Hedeflenir(10f, 8f, 3f), "küçük basamak");
            Assert.IsFalse(Tirmanma.Hedeflenir(20f, 0f, 12f), "uçurum dibi");
            Assert.IsFalse(Tirmanma.Hedeflenir(0f, 20f, 12f), "tepedeki");
            Assert.IsTrue(Tirmanma.Hedeflenir(10f, 4f, 20f), "yamaç aşağısı");
        }

        [Test]
        public void MermiFarkliKattakiniVurmaz()
        {
            Assert.IsTrue(Tirmanma.Vurur(1.5f, 0f));
            Assert.IsFalse(Tirmanma.Vurur(21.5f, 0f));
            Assert.IsFalse(Tirmanma.Vurur(1.5f, 20f));
        }

        [Test]
        public void DikeyFarkliDusmanVurmaz()
        {
            Assert.IsTrue(Tirmanma.AyniKatta(10f, 11.2f));
            Assert.IsFalse(Tirmanma.AyniKatta(10f, 14f));
            Assert.IsFalse(Tirmanma.AyniKatta(14f, 10f));
        }
    }
}
