using NUnit.Framework;

namespace KulSunagi.Tests
{
    /// <summary>Kan Ayı olayı.</summary>
    public class KanAyiTestleri
    {
        [SetUp] public void Kur() => KanAyi.Reset();
        [TearDown] public void Temizle() => KanAyi.Reset();

        [Test]
        public void YogunlukYavascaGelirVeGider()
        {
            Assert.AreEqual(0f, KanAyiRules.Intensity(-1f));
            Assert.AreEqual(0f, KanAyiRules.Intensity(0f), 1e-5f);
            Assert.AreEqual(1f, KanAyiRules.Intensity(KanAyiRules.Duration * 0.5f), 1e-5f);
            Assert.Less(KanAyiRules.Intensity(KanAyiRules.Duration - 0.5f), 0.5f);
            Assert.AreEqual(0f, KanAyiRules.Intensity(KanAyiRules.Duration + 1f));
        }

        [Test]
        public void TecrubeIkiKat()
        {
            Assert.AreEqual(6, KanAyiRules.Xp(3, true));
            Assert.AreEqual(3, KanAyiRules.Xp(3, false));
        }

        [Test]
        public void ZamaniGelinceUyarirBaslarVeBiter()
        {
            int warned = 0, started = 0, ended = 0;
            void W() => warned++; void S() => started++; void E() => ended++;
            KanAyi.Warned += W; KanAyi.Started += S; KanAyi.Ended += E;
            try
            {
                float t = 0f;
                while (t < KanAyiRules.FirstAt - KanAyiRules.Warning - 1f) { t += 0.5f; KanAyi.Tick(t, 0.5f, true); }
                Assert.AreEqual(0, warned);
                Assert.IsFalse(KanAyi.Active);
                while (t < KanAyiRules.FirstAt + 1f) { t += 0.5f; KanAyi.Tick(t, 0.5f, true); }
                Assert.AreEqual(1, warned);
                Assert.AreEqual(1, started);
                Assert.IsTrue(KanAyi.Active);
                Assert.AreEqual(KanAyiRules.SpawnMul, KanAyi.SpawnMul);
                for (int i = 0; i < (int)(KanAyiRules.Duration * 2f) + 10; i++) { t += 0.5f; KanAyi.Tick(t, 0.5f, true); }
                Assert.AreEqual(1, ended);
                Assert.IsFalse(KanAyi.Active);
                Assert.AreEqual(1f, KanAyi.SpawnMul);
            }
            finally { KanAyi.Warned -= W; KanAyi.Started -= S; KanAyi.Ended -= E; }
        }

        [Test]
        public void BossDonemindeBaslamazSurerkenBiter()
        {
            KanAyi.Tick(KanAyiRules.FirstAt + 1f, 0.5f, false);
            Assert.IsFalse(KanAyi.Active, "boss dönemi");
            KanAyi.Soon(500f);
            KanAyi.Tick(500f + KanAyiRules.Warning, 0.5f, true);
            Assert.IsTrue(KanAyi.Active);
            KanAyi.Tick(501f + KanAyiRules.Warning, 0.5f, false);
            Assert.IsFalse(KanAyi.Active, "boss gelince söner");
        }
        [Test]
        public void AltmisSaniyeSurerOtuzSaniyeOnceUyarir()
        {
            Assert.AreEqual(60f, KanAyiRules.Duration);
            Assert.AreEqual(30f, KanAyiRules.Warning);
        }

        [Test]
        public void HalkaKalanSureyleAzalir()
        {
            KanAyi.Reset();
            Assert.AreEqual(0f, KanAyi.LeftFraction);
            KanAyi.Soon(100f);
            KanAyi.Tick(100f + KanAyiRules.Warning, 0.5f, true);
            Assert.AreEqual(1f, KanAyi.LeftFraction, 1e-4f);
            KanAyi.Tick(100f + KanAyiRules.Warning + 30f, 30f, true);
            Assert.AreEqual(0.5f, KanAyi.LeftFraction, 1e-4f);
            KanAyi.Reset();
        }

        [Test]
        public void ErtelenenKanAyiYenidenUyarir()
        {
            KanAyi.Reset();
            int warns = 0;
            void W() => warns++;
            KanAyi.Warned += W;
            try
            {
                float t = KanAyiRules.FirstAt - KanAyiRules.Warning + 0.5f;
                KanAyi.Tick(t, 0.5f, true);
                Assert.AreEqual(1, warns);
                KanAyi.Tick(t + 1f, 0.5f, false); // boss geldi: ertelendi
                float next = KanAyi.NextAt;
                KanAyi.Tick(next - KanAyiRules.Warning + 0.5f, 0.5f, true);
                Assert.AreEqual(2, warns, "ertelenince yeniden uyarı");
            }
            finally { KanAyi.Warned -= W; KanAyi.Reset(); }
        }
    }
}
