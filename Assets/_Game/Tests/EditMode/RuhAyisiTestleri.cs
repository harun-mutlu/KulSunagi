using NUnit.Framework;

namespace KulSunagi.Tests
{
    /// <summary>Ruh Ayısı Devi'nin Yer Sarsıntısı.</summary>
    public class RuhAyisiTestleri
    {
        [Test]
        public void YakindaVeHazirkenVurur()
        {
            Assert.IsTrue(EnemyRules.BearSlam.CanStart(3f, 0f));
            Assert.IsFalse(EnemyRules.BearSlam.CanStart(3f, 1f), "bekleme sürerken vurmaz");
            Assert.IsFalse(EnemyRules.BearSlam.CanStart(EnemyRules.BearSlam.Range + 1f, 0f), "uzaktayken kovalar");
        }

        [Test]
        public void KacmayaZamanVar()
        {
            // Hazırlık süresinde ~6 m/sn koşuyla vuruş halkasından çıkılabilir
            Assert.Less(EnemyRules.BearSlam.Radius / 6f, EnemyRules.BearSlam.Windup);
            Assert.Greater(EnemyRules.BearSlam.Cooldown, EnemyRules.BearSlam.Windup + ShockwaveRules.MaxRadius / ShockwaveRules.Speed * 0.5f);
            Assert.Less(EnemyRules.BearSlam.Radius, ShockwaveRules.MaxRadius);
        }
    }
}
