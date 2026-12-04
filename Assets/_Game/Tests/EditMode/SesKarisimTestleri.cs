using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class SesKarisimTestleri
    {
        [Test]
        public void ButceAltindaKismaYok()
        {
            Assert.AreEqual(1f, SesKarisim.Gain(0f));
            Assert.AreEqual(1f, SesKarisim.Gain(SesKarisim.Budget));
        }

        [Test]
        public void ButceUstundeToplamButceyeIner()
        {
            // Ölçülen kalabalık tepesi: toplam düzey ~6
            float sum = 6f;
            Assert.AreEqual(SesKarisim.Budget, sum * SesKarisim.Gain(sum), 1e-4f);
        }

        [Test]
        public void KismaAnindaBaslarYavasCozulur()
        {
            Assert.AreEqual(0.3f, SesKarisim.Smooth(1f, 0.3f, 0.016f), 1e-5f, "taşma anında kısılır");
            float g = SesKarisim.Smooth(0.3f, 1f, 0.016f);
            Assert.Greater(g, 0.3f);
            Assert.Less(g, 0.4f, "geri açılma yumuşak");
        }

        [Test]
        public void SadeceOnemliSesBaskasiniKeser()
        {
            Assert.IsFalse(SesKarisim.Steals(0.3f), "vuruş/ölüm gibi kalabalık sesleri kesmez");
            Assert.IsTrue(SesKarisim.Steals(0.8f), "boss, seviye, oyuncu hasarı keser");
        }
    

        [Test]
        public void YukseklikEnGurultuluPenceredenOlculur()
        {
            int rate = 1000;
            var d = new float[2000]; // 1 sn sessizlik + 1 sn 0,5 genlikli kare dalga
            for (int i = 1000; i < 2000; i++) d[i] = (i % 2 == 0) ? 0.5f : -0.5f;
            Assert.AreEqual(0.5f, SesKarisim.Loudness(d, rate), 1e-4f, "sessiz kuyruk ölçümü düşürmez");
            Assert.AreEqual(0f, SesKarisim.Loudness(new float[10], rate));
        }

        [Test]
        public void SurumlerOrtancaYukseklikteBulusur()
        {
            // hit sürümleri arasında ~14 dB fark ölçüldü
            var g = SesKarisim.VariantGains(new[] { 0.1f, 0.2f, 0.4f });
            Assert.AreEqual(2f, g[0], 1e-4f);
            Assert.AreEqual(1f, g[1], 1e-4f);
            Assert.AreEqual(0.5f, g[2], 1e-4f);
        }

        [Test]
        public void SurumKazanciSinirli()
        {
            var g = SesKarisim.VariantGains(new[] { 0.01f, 0.4f, 0.4f });
            Assert.AreEqual(SesKarisim.MaxVariantGain, g[0], 1e-4f);
            Assert.AreEqual(1f, SesKarisim.VariantGains(new[] { 0.3f })[0]);
            Assert.AreEqual(1f, SesKarisim.VariantGains(new[] { 0f, 0.2f })[0], "sessiz klip dokunulmaz");
        }
    

        [Test]
        public void KalabalikSesleriSeyrekVeAz()
        {
            foreach (var id in new[] { "hit", "death", "gem", "dagger", "axe", "enemy_shot", "zap" })
            {
                Assert.IsTrue(SesKarisim.IsCrowd(id), id);
                Assert.AreEqual(2, SesKarisim.MaxSame(id), id);
                Assert.GreaterOrEqual(SesKarisim.MinGap(id, 0.03f), SesKarisim.CrowdGap, id);
            }
            Assert.IsFalse(SesKarisim.IsCrowd("player_hurt"));
            Assert.AreEqual(3, SesKarisim.MaxSame("levelup"));
            Assert.AreEqual(1f, SesKarisim.MinGap("levelup", 1f), "uzun aralık korunur");
            Assert.AreEqual(0.04f, SesKarisim.MinGap("levelup", 0.04f));
        }

        [Test]
        public void KalabalikKanalSiniri()
        {
            Assert.IsTrue(SesKarisim.CrowdRoom(SesKarisim.CrowdVoices - 1));
            Assert.IsFalse(SesKarisim.CrowdRoom(SesKarisim.CrowdVoices));
            Assert.LessOrEqual(SesKarisim.CrowdVoices, 6);
        }

        [Test]
        public void OnemliSesKalabaligiKisar()
        {
            Assert.AreEqual(SesKarisim.DuckLevel, SesKarisim.CrowdDuck(0f), 1e-5f);
            Assert.AreEqual(SesKarisim.DuckLevel, SesKarisim.CrowdDuck(0.3f), 1e-5f);
            Assert.AreEqual(1f, SesKarisim.CrowdDuck(1f), 1e-5f);
            float mid = SesKarisim.CrowdDuck(0.6f);
            Assert.Greater(mid, SesKarisim.DuckLevel); Assert.Less(mid, 1f);
            Assert.IsTrue(SesKarisim.IsImportant("player_hurt", 0.9f));
            Assert.IsFalse(SesKarisim.IsImportant("hit", 0.9f), "kalabalık sesi kısma tetiklemez");
            Assert.IsFalse(SesKarisim.IsImportant("ui_hover", 0.5f));
        }
    }
}
