using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class HasarTestleri
    {
        const float EliteBaseDamage = 22f;

        [Test]
        public void AraBossBesinciDakikadaTekVurustaOldurmez()
        {
            // 5:00'te gelen ara boss: 100 canlı en zayıf kahraman en az iki vuruş dayanmalı
            float hit = EliteBaseDamage * SpawnSchedule.DamageMultiplier(300f) * ModeRules.MiniBossDamage;
            Assert.LessOrEqual(hit, 40f);
        }

        [Test]
        public void AraBossSaniyedeKirktanFazlaVuramaz()
        {
            float hit = EliteBaseDamage * SpawnSchedule.DamageMultiplier(300f) * ModeRules.MiniBossDamage;
            Assert.LessOrEqual(hit / EnemyRules.ContactCooldown(EnemyKind.Elite, true), 40f);
        }

        [Test]
        public void AgirVuranlarinBeklemesiVar()
        {
            Assert.GreaterOrEqual(EnemyRules.ContactCooldown(EnemyKind.Elite, false), 0.9f);
            Assert.GreaterOrEqual(EnemyRules.ContactCooldown(EnemyKind.Elite, true), 1f);
            Assert.GreaterOrEqual(EnemyRules.ContactCooldown(EnemyKind.Scorpion, false), 0.8f);
            Assert.AreEqual(0f, EnemyRules.ContactCooldown(EnemyKind.Minion, false), "sıradan düşmanlar yalnız oyuncu dokunulmazlığıyla sınırlı");
        }

        [Test]
        public void BuyukVurusEsigi()
        {
            Assert.IsTrue(EnemyRules.IsHeavyHit(25f, 100f));
            Assert.IsFalse(EnemyRules.IsHeavyHit(10f, 100f));
        }
    }
}
