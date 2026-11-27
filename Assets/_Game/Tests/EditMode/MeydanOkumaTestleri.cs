using NUnit.Framework;

namespace KulSunagi.Tests
{
    /// <summary>Meydan Okuma Sunağı: elitleri süre bitmeden öldür, çifte ödül al.</summary>
    public class MeydanOkumaTestleri
    {
        [Test]
        public void ElitSayisiZamanlaArtarAmaSinirli()
        {
            Assert.AreEqual(2, TrialRules.Count(0f));
            Assert.Greater(TrialRules.Count(600f), TrialRules.Count(60f));
            Assert.AreEqual(7, TrialRules.Count(5000f));
        }

        [Test]
        public void KazanmaVeKaybetme()
        {
            Assert.IsTrue(TrialRules.Won(0, 5f));
            Assert.IsFalse(TrialRules.Won(1, 5f));
            Assert.IsFalse(TrialRules.Lost(1, 5f), "süre bitmeden kaybedilmez");
            Assert.IsTrue(TrialRules.Lost(2, -0.1f));
            Assert.IsFalse(TrialRules.Lost(0, -0.1f));
        }

        [Test]
        public void SadeceBirGucSunagiDonusur()
        {
            Assert.IsTrue(TrialRules.BecomesTrial(Altar.AltarType.Guc, TrialRules.Slot));
            Assert.IsFalse(TrialRules.BecomesTrial(Altar.AltarType.Hazine, TrialRules.Slot), "hazine sunağı kalır");
            Assert.IsFalse(TrialRules.BecomesTrial(Altar.AltarType.Guc, TrialRules.Slot + 1));
            // 8 sunaklı haritada bu sıradaki sunak güç sunağı olmalı (i % 4 == 3 hazine)
            int found = 0;
            for (int i = 0; i < 8; i++)
            {
                var baseType = i % 4 == 3 ? Altar.AltarType.Hazine : Altar.AltarType.Guc;
                if (TrialRules.BecomesTrial(baseType, Altar.SlotOf(i, 8))) found++;
            }
            Assert.AreEqual(1, found);
        }

        [Test]
        public void SureElitleriOldurmeyeYeter()
        {
            Assert.GreaterOrEqual(TrialRules.TimeLimit, 20f);
            // İlk meydan okuma (~1. dk): toplam elit canı saniyede ~12 hasarla süre içinde biter
            float t = 60f;
            float total = TrialRules.Count(t) * EnemyManager.Types[(int)EnemyKind.Elite].hp * SpawnSchedule.HealthMultiplier(t) * TrialRules.HealthMul;
            Assert.Less(total / TrialRules.TimeLimit, 12f);
            Assert.Greater(TrialRules.SpawnDistance, Altar.Radius, "elitler sunak halkasının dışında doğar");
        }
    }
}
