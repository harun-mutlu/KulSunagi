using NUnit.Framework;

namespace KulSunagi.Tests
{
    /// <summary>Kül Öfkesi: öldürdükçe dolan, elle patlatılan güç.</summary>
    public class KulOfkesiTestleri
    {
        [Test]
        public void ElitVeAraBossDahaCokDoldurur()
        {
            Assert.AreEqual(1f, KulOfkesiRules.Gain(EnemyKind.Minion, false));
            Assert.Greater(KulOfkesiRules.Gain(EnemyKind.Elite, false), KulOfkesiRules.Gain(EnemyKind.Minion, false));
            Assert.Greater(KulOfkesiRules.Gain(EnemyKind.Spider, true), KulOfkesiRules.Gain(EnemyKind.Elite, false));
            Assert.AreEqual(0f, KulOfkesiRules.Gain(EnemyKind.Boss, false), "boss ölümü zaten can doldurur");
        }

        [Test]
        public void GerekenPuanZamanlaArtar()
        {
            Assert.Greater(KulOfkesiRules.Need(600f), KulOfkesiRules.Need(60f));
            Assert.Greater(KulOfkesiRules.Need(0f), 100f, "ilk dakikada hemen dolmaz");
        }

        [Test]
        public void DolumOldurmeHiziylaOrantiliYavaslar()
        {
            // Bot ölçümü: 5. dk ~26 öldürme/sn, 10. dk ~50/sn → dolum en az 45 sn sürmeli
            Assert.GreaterOrEqual(KulOfkesiRules.Need(300f) / 26f, 45f);
            Assert.GreaterOrEqual(KulOfkesiRules.Need(600f) / 50f, 45f);
            Assert.AreEqual(KulOfkesiRules.MaxNeed, KulOfkesiRules.Need(3600f), 1e-3f, "Sonsuz'da sınırsız büyümez");
        }


        [Test]
        public void SiradanDusmaniTekVurusta_Oldurur()
        {
            foreach (float t in new[] { 60f, 300f, 600f, 900f })
            {
                float minionHp = EnemyManager.Types[(int)EnemyKind.Minion].hp * SpawnSchedule.HealthMultiplier(t);
                Assert.Greater(KulOfkesiRules.Damage(t), minionHp, $"{t} sn");
                float eliteHp = EnemyManager.Types[(int)EnemyKind.Elite].hp * SpawnSchedule.HealthMultiplier(t);
                Assert.Less(KulOfkesiRules.Damage(t), eliteHp, "elit tek patlamada ölmez");
            }
        }

        [Test]
        public void OfkeAtesiDolumuHizlandirir()
        {
            var s = new PlayerStats();
            Assert.AreEqual(1f, s.RageGainMul, 1e-5f);
            s.Apply(PassiveId.OfkeAtesi);
            Assert.AreEqual(1f + PlayerStats.BaseAmount(PassiveId.OfkeAtesi), s.RageGainMul, 1e-5f);
            Assert.AreEqual("Öfke Ateşi", UpgradeOption.PassiveTitle(PassiveId.OfkeAtesi));
        }

        [Test]
        public void BotCanHedefi()
        {
            Assert.AreEqual(100f, OtoOyuncu.WantedMaxHealth(0f), 1e-4f);
            Assert.Greater(OtoOyuncu.WantedMaxHealth(300f), 180f);
        }
    }
}
