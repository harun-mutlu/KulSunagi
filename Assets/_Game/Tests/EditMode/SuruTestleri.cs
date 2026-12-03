using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class SuruTestleri
    {
        [Test]
        public void SpawnHiziOnDortDakikadanSonraDaArtar()
        {
            Assert.AreEqual(57.6f, SpawnSchedule.SpawnsPerSecond(840f), 1e-3f);
            Assert.Greater(SpawnSchedule.SpawnsPerSecond(1200f), SpawnSchedule.SpawnsPerSecond(900f));
            Assert.LessOrEqual(SpawnSchedule.SpawnsPerSecond(99999f), SpawnSchedule.MaxSpawnRate);
            Assert.AreEqual(96f, SpawnSchedule.MaxSpawnRate, 1e-4f);
        }

        [Test]
        public void SpawnHiziHicAzalmaz()
        {
            float prev = 0f;
            for (float t = 0f; t < 3600f; t += 15f)
            {
                float r = SpawnSchedule.SpawnsPerSecond(t);
                Assert.GreaterOrEqual(r, prev, "t=" + t);
                prev = r;
            }
        }

        [Test]
        public void CanliSiniriGecOyundaBuyur()
        {
            Assert.AreEqual(SpawnSchedule.MaxAlive, SpawnSchedule.MaxAliveAt(600f));
            Assert.Greater(SpawnSchedule.MaxAliveAt(1800f), SpawnSchedule.MaxAlive);
            Assert.LessOrEqual(SpawnSchedule.MaxAliveAt(99999f), 896);
        }

        [Test]
        public void SuruZamanlari()
        {
            Assert.AreEqual(75f, SwarmSchedule.Time(0));
            Assert.AreEqual(150f, SwarmSchedule.Time(1));
            // Bölüm boyunca (15 dk) en az 10 sürü zamanı var
            int n = 0;
            while (SwarmSchedule.Time(n) < ModeRules.StageLength) n++;
            Assert.GreaterOrEqual(n, 10);
        }

        [Test]
        public void SuruBuyuklugu()
        {
            Assert.AreEqual(24, SwarmSchedule.Count(0));
            Assert.AreEqual(32, SwarmSchedule.Count(1));
            Assert.AreEqual(SwarmSchedule.MaxCount, SwarmSchedule.Count(500));
        }

        [Test]
        public void HerUcuncuSuruCember()
        {
            Assert.AreEqual(SwarmShape.Arc, SwarmSchedule.Shape(0));
            Assert.AreEqual(SwarmShape.Arc, SwarmSchedule.Shape(1));
            Assert.AreEqual(SwarmShape.Ring, SwarmSchedule.Shape(2));
            Assert.AreEqual(SwarmShape.Ring, SwarmSchedule.Shape(5));
        }

        [Test]
        public void SuruTurleriDegisir()
        {
            Assert.AreNotEqual(SwarmSchedule.Kind(RegionId.KulluOrman, 0), SwarmSchedule.Kind(RegionId.KulluOrman, 1));
            Assert.AreNotEqual(SwarmSchedule.Kind(RegionId.KulluOrman, 1), SwarmSchedule.Kind(RegionId.KulluOrman, 2));
            for (int i = 0; i < 20; i++)
            {
                var k = SwarmSchedule.Kind(RegionId.KulluOrman, i);
                Assert.IsTrue(k != EnemyKind.Elite && k != EnemyKind.Boss, "sürüde elit/boss olmaz");
            }
        }

        [Test]
        public void YonAdi()
        {
            Assert.AreEqual("yukarıdan", SwarmSchedule.DirectionName(0f, 1f));
            Assert.AreEqual("aşağıdan", SwarmSchedule.DirectionName(0.2f, -1f));
            Assert.AreEqual("sağdan", SwarmSchedule.DirectionName(1f, 0.3f));
            Assert.AreEqual("soldan", SwarmSchedule.DirectionName(-1f, 0f));
        }
    }
}
