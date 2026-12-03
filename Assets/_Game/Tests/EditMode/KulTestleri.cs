using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class KulTestleri
    {
        static KulBank Bank(int balance = 0)
        {
            var b = new KulBank(new MemoryKulStore());
            b.Add(balance);
            return b;
        }

        [Test]
        public void YeniBankaBosBaslar()
        {
            var b = Bank();
            Assert.AreEqual(0, b.Balance);
            foreach (var u in KulInfo.All) Assert.AreEqual(0, b.Rank(u));
        }

        [Test]
        public void SatinAlmaBakiyedenDuserVeSeviyeArtar()
        {
            var b = Bank(100);
            int cost = b.NextCost(KulUpgrade.Can);
            Assert.IsTrue(b.TryBuy(KulUpgrade.Can));
            Assert.AreEqual(100 - cost, b.Balance);
            Assert.AreEqual(1, b.Rank(KulUpgrade.Can));
        }

        [Test]
        public void YetersizKulleAlinamaz()
        {
            var b = Bank(10);
            Assert.IsFalse(b.TryBuy(KulUpgrade.Guc));
            Assert.AreEqual(10, b.Balance);
            Assert.AreEqual(0, b.Rank(KulUpgrade.Guc));
        }

        [Test]
        public void MaksSeviyedenSonraAlinamaz()
        {
            var b = Bank(100000);
            for (int i = 0; i < 10; i++) b.TryBuy(KulUpgrade.YenidenDogus);
            Assert.AreEqual(2, b.Rank(KulUpgrade.YenidenDogus));
            Assert.IsTrue(b.IsMaxed(KulUpgrade.YenidenDogus));
            Assert.IsFalse(b.CanBuy(KulUpgrade.YenidenDogus));
            Assert.AreEqual(2, b.Revives);
        }

        [Test]
        public void BedelHerSeviyedeArtar()
        {
            foreach (var u in KulInfo.All)
                for (int r = 1; r < KulInfo.MaxRank(u); r++)
                    Assert.Greater(KulInfo.Cost(u, r), KulInfo.Cost(u, r - 1), u + " r" + r);
        }

        [Test]
        public void HerSeyiAlmakBirkacKosuSurer()
        {
            // (Toplam süre EkonomiTestleri'nde: 30-40 koşu.) Erken ölen kısa koşu bile bir şey kazandırır, ilk ucuz geliştirmeye 1-3 koşuda ulaşılır
            // 2026-12-03 bot ölçümü: 5. dakikada ~7 bin öldürme (eski 150 öldürme/3 dk artık gerçekçi değil)
            int shortRun = KulInfo.Earn(7000, 300f, 0, 0, false);
            Assert.Greater(shortRun, 0);
            Assert.LessOrEqual(KulInfo.Cost(KulUpgrade.Miknatis, 0), shortRun * 3);
        }

        [Test]
        public void KazancFormulu()
        {
            Assert.AreEqual(0, KulInfo.Earn(0, 0f, 0, 0, false));
            Assert.AreEqual(0 + 5 + 10 + 40 + 60, KulInfo.Earn(80, 125f, 1, 1, true));
            Assert.AreEqual(10 + 26 + 10, KulInfo.Earn(20493, 628f, 1, 0, false), "bot koşusu 10:28 ölüm (2026-12-03)");

        }

        [Test]
        public void GelistirmelerIstatistiklereUygulanir()
        {
            var b = Bank(100000);
            b.TryBuy(KulUpgrade.Guc);
            b.TryBuy(KulUpgrade.Guc);
            b.TryBuy(KulUpgrade.Can);
            b.TryBuy(KulUpgrade.Hiz);
            b.TryBuy(KulUpgrade.Yenilenme);
            var s = new PlayerStats();
            float baseSpeed = s.MoveSpeed, baseHp = s.MaxHealth, baseDmg = s.DamageMul;
            b.ApplyTo(s);
            Assert.AreEqual(baseDmg + 0.10f, s.DamageMul, 1e-4f);
            Assert.AreEqual(baseHp + 10f, s.MaxHealth, 1e-4f);
            Assert.AreEqual(baseSpeed * 1.03f, s.MoveSpeed, 1e-4f);
            Assert.AreEqual(0.2f, s.Regen, 1e-4f);
        }

        [Test]
        public void BosBankaIstatistikleriDegistirmez()
        {
            var s = new PlayerStats();
            float speed = s.MoveSpeed, hp = s.MaxHealth, dmg = s.DamageMul, mag = s.MagnetRadius;
            Bank().ApplyTo(s);
            Assert.AreEqual(speed, s.MoveSpeed);
            Assert.AreEqual(hp, s.MaxHealth);
            Assert.AreEqual(dmg, s.DamageMul);
            Assert.AreEqual(mag, s.MagnetRadius);
        }

        [Test]
        public void DirilmeCaniYariyaGetirir()
        {
            var h = new Health(100f, 0.45f);
            h.TakeDamage(200f, 1f);
            Assert.IsTrue(h.IsDead);
            h.Revive(0.5f, 1f);
            Assert.IsFalse(h.IsDead);
            Assert.AreEqual(50f, h.Current, 1e-4f);
            Assert.IsFalse(h.TakeDamage(10f, 1.2f), "dirilince kısa dokunulmazlık");
        }

        [Test]
        public void EtkiYazilari()
        {
            Assert.AreEqual("+%10 hasar", KulInfo.Effect(KulUpgrade.Guc, 2));
            Assert.AreEqual("+30 maks can", KulInfo.Effect(KulUpgrade.Can, 3));
            foreach (var u in KulInfo.All) Assert.IsNotEmpty(KulInfo.Title(u));
        }
    }
}
