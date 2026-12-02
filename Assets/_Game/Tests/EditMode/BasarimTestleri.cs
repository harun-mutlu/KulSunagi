using System.Linq;
using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class BasarimTestleri
    {
        static AchievementBook Book() => new AchievementBook(new MemoryKulStore());

        static RunSummary Run(float seconds = 60f, int kills = 50, RunMode mode = RunMode.Bolum, bool won = false,
            CharacterId c = CharacterId.Buyucu, int mini = 0, int bosses = 0, int evo = 0, int portals = 0) =>
            new RunSummary { seconds = seconds, kills = kills, mode = mode, won = won, character = c, miniBosses = mini, bosses = bosses, evolutions = evo, portals = portals };

        [Test]
        public void IlkKosuIlkAdimiAcar()
        {
            var b = Book();
            var fresh = b.Evaluate(Run());
            CollectionAssert.AreEqual(new[] { AchievementId.IlkAdim }, fresh);
            Assert.IsTrue(b.IsUnlocked(AchievementId.IlkAdim));
        }

        [Test]
        public void BasarimBirKezAcilir()
        {
            var b = Book();
            b.Evaluate(Run(kills: 400));
            var again = b.Evaluate(Run(kills: 400));
            Assert.IsEmpty(again);
            Assert.AreEqual(2, b.UnlockedCount);
        }

        [Test]
        public void EsikDegerleri()
        {
            var b = Book();
            var f = b.Evaluate(Run(seconds: 299f, kills: 299));
            Assert.IsFalse(f.Contains(AchievementId.Dayanikli));
            Assert.IsFalse(f.Contains(AchievementId.YuzOlu));
            f = b.Evaluate(Run(seconds: 300f, kills: 300));
            Assert.IsTrue(f.Contains(AchievementId.Dayanikli));
            Assert.IsTrue(f.Contains(AchievementId.YuzOlu));
        }

        [Test]
        public void BolumZaferiVeBolgeler()
        {
            var b = Book();
            var f = b.Evaluate(Run(seconds: 900f, kills: 1600, won: true, mini: 2, bosses: 1, evo: 3, portals: 2));
            foreach (var a in new[] { AchievementId.Zafer, AchievementId.Kiyim, AchievementId.Kararli, AchievementId.AraBossAvcisi,
                         AchievementId.Gezgin, AchievementId.LavYuruyucu, AchievementId.Evrim, AchievementId.UcEvrim })
                Assert.IsTrue(f.Contains(a), a.ToString());
            Assert.IsFalse(f.Contains(AchievementId.LordAvcisi), "lord avcısı yalnız sonsuzda");
            Assert.IsFalse(f.Contains(AchievementId.DortKahraman));
        }

        [Test]
        public void SonsuzBasarimlariBolumdeAcilmaz()
        {
            var b = Book();
            var f = b.Evaluate(Run(seconds: 1300f, mode: RunMode.Bolum, bosses: 2));
            Assert.IsFalse(f.Contains(AchievementId.SonsuzYirmi));
            Assert.IsFalse(f.Contains(AchievementId.LordAvcisi));
            f = b.Evaluate(Run(seconds: 1300f, mode: RunMode.Sonsuz, bosses: 2));
            Assert.IsTrue(f.Contains(AchievementId.SonsuzYirmi));
            Assert.IsTrue(f.Contains(AchievementId.LordAvcisi));
        }

        [Test]
        public void SonsuzdaOlmekZaferSayilmaz()
        {
            var b = Book();
            b.Evaluate(Run(mode: RunMode.Sonsuz, won: true));
            Assert.IsFalse(b.IsUnlocked(AchievementId.Zafer));
            Assert.AreEqual(0, b.CharactersWon);
        }

        [Test]
        public void DortKahramanHerKahramanlaZaferIster()
        {
            var b = Book();
            var all = new[] { CharacterId.Buyucu, CharacterId.Sovalye, CharacterId.Barbar, CharacterId.Haydut };
            for (int i = 0; i < all.Length - 1; i++)
            {
                b.Evaluate(Run(won: true, c: all[i]));
                b.Evaluate(Run(won: true, c: all[i]));
            }
            Assert.AreEqual(3, b.CharactersWon);
            Assert.AreEqual("3/4", b.Progress(AchievementId.DortKahraman));
            Assert.IsFalse(b.IsUnlocked(AchievementId.DortKahraman));
            var f = b.Evaluate(Run(won: true, c: all[3]));
            Assert.IsTrue(f.Contains(AchievementId.DortKahraman));
            Assert.AreEqual("", b.Progress(AchievementId.DortKahraman));
        }

        [Test]
        public void OdulToplami()
        {
            var b = Book();
            var f = b.Evaluate(Run(kills: 300));
            Assert.AreEqual(20 + 30, AchievementBook.TotalReward(f));
            int all = AchievementInfo.All.Sum(AchievementInfo.Reward);
            Assert.Greater(all, 1000);
            int gelistirme = 0;
            foreach (var u in KulInfo.All) for (int r = 0; r < KulInfo.MaxRank(u); r++) gelistirme += KulInfo.Cost(u, r);
            Assert.Less(all, gelistirme / 2, "başarımlar tüm geliştirmelerin yarısından azını karşılamalı");
        }

        [Test]
        public void HerBasarimaYaziVar()
        {
            foreach (var a in AchievementInfo.All)
            {
                Assert.IsNotEmpty(AchievementInfo.Title(a));
                Assert.IsNotEmpty(AchievementInfo.Description(a));
                Assert.Greater(AchievementInfo.Reward(a), 0);
            }
        }
    }
}
