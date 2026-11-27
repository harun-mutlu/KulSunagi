using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    public class KulTazisiTestleri
    {
        [Test]
        public void TaziElitSayilir()
        {
            Assert.IsTrue(EnemyRules.IsElite(EnemyKind.Hound));
            Assert.IsTrue(EnemyRules.IsElite(EnemyKind.Elite));
            Assert.IsFalse(EnemyRules.IsElite(EnemyKind.Knight));
            Assert.IsTrue(EnemyRules.IsBigGame(EnemyKind.Hound, false), "Dev Avcısı tazıya da işler");
            Assert.AreEqual(KulOfkesiRules.Gain(EnemyKind.Elite, false), KulOfkesiRules.Gain(EnemyKind.Hound, false));
        }

        [Test]
        public void HerTurunIstatistigiVar()
        {
            Assert.AreEqual(System.Enum.GetValues(typeof(EnemyKind)).Length, EnemyManager.Types.Length);
            var h = EnemyManager.Types[(int)EnemyKind.Hound];
            var bear = EnemyManager.Types[(int)EnemyKind.Elite];
            Assert.Greater(h.speed, bear.speed, "tazı ayıdan hızlı");
            Assert.LessOrEqual(h.hp, bear.hp, "ama daha az dayanıklı");
            Assert.AreEqual(bear.xp, h.xp);
        }

        [Test]
        public void LavBolgesiTazilarin()
        {
            Assert.AreEqual(EnemyKind.Hound, EnemyRules.PickElite(RegionId.LavSunagi, 0.99f));
            Assert.AreEqual(EnemyKind.Elite, EnemyRules.PickElite(RegionId.KulluOrman, 0.99f), "ormanda hâlâ ayı da gelir");
            Assert.AreEqual(EnemyKind.Hound, EnemyRules.PickElite(RegionId.KulluOrman, 0.01f));
            Assert.Less(EnemyRules.HoundChance(RegionId.KulluOrman), EnemyRules.HoundChance(RegionId.DonmusMezarlik));
        }

        [Test]
        public void SicrayisMenzilVeKacisPayi()
        {
            Assert.IsTrue(EnemyRules.HoundLeap.CanStart(7f, 0f));
            Assert.IsFalse(EnemyRules.HoundLeap.CanStart(7f, 0.5f), "bekleme sürüyor");
            Assert.IsFalse(EnemyRules.HoundLeap.CanStart(2f, 0f), "dibindeyken ısırır, sıçramaz");
            Assert.IsFalse(EnemyRules.HoundLeap.CanStart(EnemyRules.HoundLeap.MaxRange + 1f, 0f));
            // Uyarı halkası inişten en az 0.8 sn önce görünsün (atılma bekleme süresinden uzun)
            Assert.GreaterOrEqual(EnemyRules.HoundLeap.Windup + EnemyRules.HoundLeap.Flight, 0.8f);
        }

        [Test]
        public void SicrayisYayiVeInisNoktasi()
        {
            Assert.AreEqual(0f, EnemyRules.HoundLeap.Arc(0f), 1e-5f);
            Assert.AreEqual(0f, EnemyRules.HoundLeap.Arc(1f), 1e-5f);
            Assert.AreEqual(EnemyRules.HoundLeap.Height, EnemyRules.HoundLeap.Arc(0.5f), 1e-5f);
            var from = new Vector3(0f, 0f, 0f);
            // Oyuncunun içine değil, burnu ona değecek kadar önüne iner (alan hasarı yine onu kapsar)
            var near = EnemyRules.HoundLeap.Landing(from, new Vector3(3f, 0f, 4f));
            float stop = 5f - EnemyRules.HoundLeap.Stop;
            Assert.AreEqual(3f * stop / 5f, near.x, 1e-4f); Assert.AreEqual(4f * stop / 5f, near.z, 1e-4f);
            Assert.Less(EnemyRules.HoundLeap.Stop, EnemyRules.HoundLeap.Radius, "iniş patlaması oyuncuya ulaşır");
            var far = EnemyRules.HoundLeap.Landing(from, new Vector3(0f, 0f, 30f));
            Assert.AreEqual(EnemyRules.HoundLeap.MaxRange, far.z, 1e-4f, "menzilden öteye sıçramaz");
        }

        [Test]
        public void TaziOyuncununUstuneCikmaz()
        {
            var h = EnemyManager.Types[(int)EnemyKind.Hound];
            Assert.AreEqual(0f, EnemyRules.HoundLeap.Approach(h.radius + 0.2f, h.radius), "dibine gelince durur");
            Assert.AreEqual(1f, EnemyRules.HoundLeap.Approach(6f, h.radius));
            // durduğu yer ısırma menzilinin içinde kalmalı (temas hasarı: yarıçap + 0.6)
            Assert.Less(h.radius + EnemyRules.HoundLeap.BiteGap, h.radius + 0.6f);
        }

        [Test]
        public void HavadakiTaziTemasHasariVermez()
        {
            Assert.IsFalse(EnemyRules.ContactHits(EnemyKind.Hound, airborne: true));
            Assert.IsTrue(EnemyRules.ContactHits(EnemyKind.Hound, airborne: false));
            Assert.AreEqual(1f, EnemyRules.ContactMul(EnemyKind.Hound, 0.3f), "şövalye hücum çarpanı tazıya işlemez");
            Assert.AreEqual(EnemyRules.KnightChargeDamage, EnemyRules.ContactMul(EnemyKind.Knight, 0.3f));
            Assert.AreEqual(1f, EnemyRules.ContactMul(EnemyKind.Knight, 0f));
        }

    }
}
