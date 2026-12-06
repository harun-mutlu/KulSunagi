using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class SilahTestleri
    {
        [Test]
        public void AlevHalkasiYakindakileriTutusturur()
        {
            // Harun 2026-12-06: yerde iz yok; etrafta dönen küçük halka yakındaki birkaç düşmanı tutuşturur
            Assert.AreEqual(3, FlameStats.TutusmaSayisi(1, false));
            Assert.AreEqual(15, FlameStats.TutusmaSayisi(6, false));
            Assert.Greater(FlameStats.TutusmaSayisi(6, true), FlameStats.TutusmaSayisi(6, false), "evrim daha çok yakar");
            Assert.Less(FlameStats.HalkaYaricapi(1f), 1.6f, "halka çok küçük");
            Assert.Greater(FlameStats.Menzil(1, 1f), FlameStats.HalkaYaricapi(1f));
            // Harun 2026-12-06: tutuşan düşman ilk vuruştan önce görünür şekilde yanar; yoksa zayıf mob alev çizilmeden ölür
            Assert.Greater(FlameStats.IlkVurus, 0.2f);
            Assert.Less(FlameStats.IlkVurus, FlameStats.TickInterval);
        }

        [Test]
        public void AlevYalnizEvrimdeVeBirKezSeker()
        {
            Assert.IsFalse(FlameStats.Sekebilir(false, false), "evrimsiz sekmez");
            Assert.IsTrue(FlameStats.Sekebilir(true, false), "halkanın yaktığı seker");
            Assert.IsFalse(FlameStats.Sekebilir(true, true), "sekmeyle yanan bir daha sekmez");
        }

        [Test]
        public void AlevSeviyeyleGuclenir()
        {
            for (int l = 1; l < SkillInfo.MaxLevel; l++)
            {
                Assert.Greater(FlameStats.Damage(l + 1), FlameStats.Damage(l));
                Assert.Greater(FlameStats.Menzil(l + 1, 1f), FlameStats.Menzil(l, 1f));
                Assert.Greater(FlameStats.Duration(l + 1), FlameStats.Duration(l));
                Assert.GreaterOrEqual(FlameStats.TutusmaSayisi(l + 1, false), FlameStats.TutusmaSayisi(l, false));
            }
        }

        [Test]
        public void BuzMizragiCizgidekileriVurur()
        {
            // (0,0)'dan +x yönüne 10 m, yarı genişlik 1
            Assert.IsTrue(FrostStats.InLance(0f, 0f, 1f, 0f, 10f, 1f, 5f, 0.5f));
            Assert.IsTrue(FrostStats.InLance(0f, 0f, 1f, 0f, 10f, 1f, 9.9f, -0.9f));
            Assert.IsFalse(FrostStats.InLance(0f, 0f, 1f, 0f, 10f, 1f, -1f, 0f), "arkada");
            Assert.IsFalse(FrostStats.InLance(0f, 0f, 1f, 0f, 10f, 1f, 11f, 0f), "menzil dışı");
            Assert.IsFalse(FrostStats.InLance(0f, 0f, 1f, 0f, 10f, 1f, 5f, 1.5f), "yanda");
        }

        [Test]
        public void BuzBossuDahaAzYavaslatir()
        {
            Assert.Less(EnemyRules.SlowMul(EnemyKind.Minion, false), EnemyRules.SlowMul(EnemyKind.Spider, true));
            Assert.Less(EnemyRules.SlowMul(EnemyKind.Spider, true), EnemyRules.SlowMul(EnemyKind.Dragon, false));
            Assert.Less(EnemyRules.SlowMul(EnemyKind.Dragon, false), 1f);
        }

        [Test]
        public void AlevKalkaniDeler()
        {
            Assert.IsFalse(EnemyRules.ShieldBlocks(SkillId.Alev, 1f), "yerdeki ateş kalkana takılmaz");
            Assert.IsTrue(EnemyRules.ShieldBlocks(SkillId.Buz, 1f), "mızrak önden kalkana takılır");
        }

        [Test]
        public void YuvalarDolunacaYeniSilahGelmez()
        {
            var six = Enum.GetValues(typeof(SkillId)).Cast<SkillId>().Take(YuvaKurallari.Taban).ToDictionary(id => id, _ => 1);
            var stats = new PlayerStats();
            for (int seed = 0; seed < 60; seed++)
                foreach (var o in UpgradePicker.Pick(six, stats, new Random(seed)))
                    if (o.Kind == UpgradeKind.Skill) Assert.IsTrue(six.ContainsKey(o.Skill), $"yeni silah çıktı: {o.Skill}");

            var five = six.Take(YuvaKurallari.Taban - 1).ToDictionary(kv => kv.Key, kv => kv.Value);
            bool newOne = false;
            for (int seed = 0; seed < 200 && !newOne; seed++)
                newOne = UpgradePicker.Pick(five, stats, new Random(seed)).Any(o => o.Kind == UpgradeKind.Skill && !five.ContainsKey(o.Skill));
            Assert.IsTrue(newOne, "boş yuva varken yeni silah gelebilmeli");
        }

        [Test]
        public void KanEmiciHavuzuSinirli()
        {
            var s = new PlayerStats();
            Assert.AreEqual(0f, s.LifeSteal);
            s.Apply(PassiveId.KanEmici);
            Assert.AreEqual(PlayerStats.BaseAmount(PassiveId.KanEmici), s.LifeSteal, 1e-5f);
            Assert.AreEqual(1.2f, PlayerStats.LeechPool(0f, 100f, 0.012f), 1e-4f);
            Assert.AreEqual(PlayerStats.LeechCap, PlayerStats.LeechPool(3f, 100000f, 0.05f), 1e-4f, "büyük vuruş havuzu taşırmaz");
            Assert.AreEqual(2f, PlayerStats.LeechPool(2f, -50f, 0.05f), 1e-4f);
        }

        [Test]
        public void DevAvcisiYalnizBuyukHedefleri()
        {
            var s = new PlayerStats();
            s.Apply(PassiveId.DevAvcisi, 2f);
            Assert.AreEqual(0.24f, s.BigGameDamage, 1e-4f);
            Assert.IsTrue(EnemyRules.IsBigGame(EnemyKind.Elite, false));
            Assert.IsTrue(EnemyRules.IsBigGame(EnemyKind.Spider, true), "ara boss");
            Assert.IsTrue(EnemyRules.IsBigGame(EnemyKind.Dragon, false));
            Assert.IsFalse(EnemyRules.IsBigGame(EnemyKind.Minion, false));
        }

        [Test]
        public void YeniPasiflerinKartMetniVar()
        {
            foreach (var id in new[] { PassiveId.KanEmici, PassiveId.DevAvcisi })
            {
                var card = UpgradeOption.ForPassive(id, 0);
                Assert.IsFalse(string.IsNullOrEmpty(card.Title));
                StringAssert.Contains("%", card.Description);
            }
            StringAssert.Contains("1.2", UpgradeOption.FormatPassive(PassiveId.KanEmici, 0.012f).Replace(',', '.'));
        }

        [Test]
        public void CehennemYoluLekeleriGenisletir()
        {
            var s = new PlayerStats();
            Assert.AreEqual(1f, s.EvoArea(SkillId.Alev));
            s.Evolve(SkillId.Alev);
            Assert.AreEqual(1.4f, s.EvoArea(SkillId.Alev), 1e-4f);
            Assert.AreEqual(0, s.EvoCount(SkillId.Alev));
            s.Evolve(SkillId.Buz);
            Assert.AreEqual(2, s.EvoCount(SkillId.Buz));
        }
    }
}
