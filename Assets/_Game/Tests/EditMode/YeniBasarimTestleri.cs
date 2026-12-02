using NUnit.Framework;

namespace KulSunagi.Tests
{
    /// <summary>Meydan Okuma, Kayıp Ruh, Kan Ayı ve ara boss başarımları.</summary>
    public class YeniBasarimTestleri
    {
        [Test]
        public void KosulSaglanincaAcilir()
        {
            var s = new RunSummary();
            Assert.IsFalse(AchievementInfo.Met(AchievementId.SinavGalibi, s));
            Assert.IsFalse(AchievementInfo.Met(AchievementId.RuhAvcisi, s));
            Assert.IsFalse(AchievementInfo.Met(AchievementId.KanAyiniAtlat, s));
            Assert.IsFalse(AchievementInfo.Met(AchievementId.UcDev, s));
            s.trialsWon = 1; s.spiritsCaught = 2; s.bloodMoons = 1; s.miniBosses = 2;
            Assert.IsTrue(AchievementInfo.Met(AchievementId.SinavGalibi, s));
            Assert.IsFalse(AchievementInfo.Met(AchievementId.RuhAvcisi, s));
            Assert.IsTrue(AchievementInfo.Met(AchievementId.KanAyiniAtlat, s));
            Assert.IsFalse(AchievementInfo.Met(AchievementId.UcDev, s));
            s.spiritsCaught = 3; s.miniBosses = 3;
            Assert.IsTrue(AchievementInfo.Met(AchievementId.RuhAvcisi, s));
            Assert.IsTrue(AchievementInfo.Met(AchievementId.UcDev, s));
        }

        [Test]
        public void AdlarFarkliVeOdulVar()
        {
            var titles = new System.Collections.Generic.HashSet<string>();
            foreach (var a in AchievementInfo.All)
            {
                Assert.IsTrue(titles.Add(AchievementInfo.Title(a)), a.ToString());
                Assert.Greater(AchievementInfo.Reward(a), 0);
                Assert.IsFalse(string.IsNullOrEmpty(AchievementInfo.Description(a)));
            }
            Assert.AreEqual("Kızıl Gece", AchievementInfo.Title(AchievementId.KanAyiniAtlat));
            Assert.AreEqual(100, AchievementInfo.Reward(AchievementId.UcDev));
        }

        [Test]
        public void YarimKalanKanAyiSayilmaz()
        {
            KanAyi.Reset();
            try
            {
                KanAyi.Soon(500f);
                KanAyi.Tick(500f + KanAyiRules.Warning, 0.5f, true);
                KanAyi.Tick(501f + KanAyiRules.Warning, 0.5f, false); // boss geldi
                Assert.AreEqual(0, KanAyi.Completed);
                KanAyi.Soon(900f);
                float t = 900f + KanAyiRules.Warning;
                KanAyi.Tick(t, 0.5f, true);
                for (int i = 0; i < (int)(KanAyiRules.Duration * 2f) + 10; i++) { t += 0.5f; KanAyi.Tick(t, 0.5f, true); }
                Assert.AreEqual(1, KanAyi.Completed);
            }
            finally { KanAyi.Reset(); }
        }
    }
}
