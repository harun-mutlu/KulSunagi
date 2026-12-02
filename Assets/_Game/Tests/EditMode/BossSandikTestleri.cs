using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class BossSandikTestleri
    {
        [Test]
        public void AraBossHerTurdeIkiSandikDusurur()
        {
            foreach (var k in new[] { EnemyKind.Elite, EnemyKind.Spider, EnemyKind.Scorpion, EnemyKind.Hound })
                Assert.AreEqual(2, EnemyRules.ChestsOnDeath(k, champion: true, eliteKillNo: 0), k.ToString());
        }

        [Test]
        public void SiradanElitHerIkincideBir()
        {
            Assert.AreEqual(1, EnemyRules.ChestsOnDeath(EnemyKind.Elite, false, 1));
            Assert.AreEqual(0, EnemyRules.ChestsOnDeath(EnemyKind.Elite, false, 2));
            Assert.AreEqual(0, EnemyRules.ChestsOnDeath(EnemyKind.Minion, false, 1), "sıradan mob sandık düşürmez");
        }
    }
}
