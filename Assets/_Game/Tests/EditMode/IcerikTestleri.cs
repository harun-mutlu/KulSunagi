using System.Collections.Generic;
using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    public class SpawnPointTests
    {
        [Test]
        public void KenardakiOyuncudaDaSabitUzaklikVeArenaIcinde()
        {
            var player = new Vector3(RunConfig.ArenaRadius - 3f, 0f, 0f);
            for (int i = 0; i < 64; i++)
            {
                float angle = i * Mathf.PI * 2f / 64f;
                var p = EnemyManager.SpawnPoint(player, 30f, angle);
                Assert.AreEqual(30f, Vector3.Distance(p, player), 0.01f, "açı " + angle);
                Assert.LessOrEqual(new Vector2(p.x, p.z).magnitude, RunConfig.ArenaRadius - 2f + 0.01f);
            }
        }

        [Test]
        public void MerkezdeVerilenAciKullanilir()
        {
            var p = EnemyManager.SpawnPoint(Vector3.zero, 30f, 0f);
            Assert.AreEqual(30f, p.x, 0.01f);
            Assert.AreEqual(0f, p.z, 0.01f);
        }
    }

    public class ItemTests
    {
        [Test]
        public void EnvanterYiginlar()
        {
            var inv = new Inventory();
            inv.Add(ItemId.KeskinKilic);
            inv.Add(ItemId.KeskinKilic);
            inv.Add(ItemId.KumSaati);
            Assert.AreEqual(2, inv.Count(ItemId.KeskinKilic));
            Assert.AreEqual(1, inv.Count(ItemId.KumSaati));
            Assert.AreEqual(0, inv.Count(ItemId.Arbalet));
            Assert.AreEqual(3, inv.Total);
        }

        [Test]
        public void SansNadirEsyaOraniniArtirir()
        {
            int Rare(float luck)
            {
                var rng = new System.Random(7);
                return Enumerable.Range(0, 4000).Count(_ => ItemInfo.RarityOf(ItemInfo.Roll(rng, luck)) >= Rarity.Destansi);
            }
            Assert.Greater(Rare(1f), Rare(0f));
        }

        [Test]
        public void ZirhSinirliKalir()
        {
            var s = new PlayerStats();
            for (int i = 0; i < 30; i++) s.ApplyItem(ItemId.EjderKalkani);
            Assert.AreEqual(PlayerStats.MaxArmor, s.Armor, 1e-4f);
        }

        [Test]
        public void KoruyucuKalkanAraligiKisalir()
        {
            var s = new PlayerStats();
            Assert.AreEqual(0f, s.ShieldInterval);
            s.ApplyItem(ItemId.KoruyucuKalkan);
            Assert.AreEqual(12f, s.ShieldInterval, 1e-4f);
            for (int i = 0; i < 10; i++) s.ApplyItem(ItemId.KoruyucuKalkan);
            Assert.AreEqual(6f, s.ShieldInterval, 1e-4f);
        }

        [Test]
        public void KutsamaToplamlariBirikir()
        {
            var s = new PlayerStats();
            float a = s.ApplyBoon(BoonId.Hasar);
            float b = s.ApplyBoon(BoonId.Hasar, 2f);
            Assert.AreEqual(a * 3f, b + a, 1e-4f);
            Assert.AreEqual(a + b, s.BoonTotals[BoonId.Hasar], 1e-4f);
            Assert.AreEqual(1f + a + b, s.DamageMul, 1e-4f);
        }
    }

    public class ZorlukVeEvreTests
    {
        [Test]
        public void GuclenmeOtuzSaniyelikBasamaklarla()
        {
            Assert.AreEqual(1f, SpawnSchedule.HealthMultiplier(10f));
            Assert.AreEqual(1f, SpawnSchedule.HealthMultiplier(29.9f));
            Assert.AreEqual(1.1245f, SpawnSchedule.HealthMultiplier(30f), 1e-5f);
            Assert.AreEqual(1.1245f, SpawnSchedule.HealthMultiplier(59f), 1e-5f);
            Assert.AreEqual(8.65f * DengeKurallari.GecCan(900f), SpawnSchedule.HealthMultiplier(900f), 1e-3f);   // 10. dakikadan sonra geç oyun çarpanı
            Assert.AreEqual(1f, SpawnSchedule.DamageMultiplier(20f));
        }

        [Test]
        public void BossOncesiSadeceElitBosstaHicDogmaYok()
        {
            float b = ModeRules.BossTime(RunMode.Bolum, 0);
            Assert.AreEqual(SpawnPhase.Normal, SpawnSchedule.Phase(b - 61f, b, false, false));
            Assert.AreEqual(SpawnPhase.ElitesOnly, SpawnSchedule.Phase(b - 59f, b, false, false));
            Assert.AreEqual(SpawnPhase.Boss, SpawnSchedule.Phase(b + 5f, b, true, false));
            Assert.AreEqual(SpawnPhase.Done, SpawnSchedule.Phase(b + 30f, b, false, true));
        }
    }

    public class ModTests
    {
        [Test]
        public void BolumBosslariBesDakikaArayla()
        {
            Assert.AreEqual(900f, ModeRules.BossTime(RunMode.Bolum, 0));
            Assert.AreEqual(300f, ModeRules.MiniBossTime(RunMode.Bolum, 0));
            Assert.AreEqual(600f, ModeRules.MiniBossTime(RunMode.Bolum, 1));
            Assert.AreEqual(1200f, ModeRules.BossTime(RunMode.Bolum, 1), "ejderha Lord'dan 5 dk sonra");
            Assert.IsTrue(float.IsPositiveInfinity(ModeRules.BossTime(RunMode.Bolum, 2)));
            Assert.IsTrue(float.IsPositiveInfinity(ModeRules.MiniBossTime(RunMode.Bolum, 2)));
            Assert.IsTrue(ModeRules.BossEndsRun(RunMode.Bolum, ModeRules.StageBossCount));
        }

        [Test]
        public void SonsuzBosslarTekrarlarVeGuclenir()
        {
            Assert.AreEqual(600f, ModeRules.BossTime(RunMode.Sonsuz, 0));
            Assert.AreEqual(1200f, ModeRules.BossTime(RunMode.Sonsuz, 1));
            Assert.AreEqual(300f, ModeRules.MiniBossTime(RunMode.Sonsuz, 0));
            Assert.AreEqual(900f, ModeRules.MiniBossTime(RunMode.Sonsuz, 1));
            Assert.IsFalse(ModeRules.BossEndsRun(RunMode.Sonsuz, 3));
            Assert.Greater(ModeRules.BossHealthScale(2), ModeRules.BossHealthScale(1));
        }

        [Test]
        public void SonsuzdaDogmaHiziSinirli()
        {
            Assert.AreEqual(SpawnSchedule.MaxSpawnRate, SpawnSchedule.SpawnsPerSecond(3600f));
            Assert.AreEqual(30f, SpawnSchedule.EliteInterval(3600f));
            Assert.AreEqual(60f, SpawnSchedule.EliteInterval(300f));
        }

        [Test]
        public void SureBicimi()
        {
            Assert.AreEqual("7:30", ModeRules.FormatTime(450f));
            Assert.AreEqual("1:02:05", ModeRules.FormatTime(3725f));
        }
    }

    public class AyarTests
    {
        [Test]
        public void SesOnluAdimlarlaVeSinirli()
        {
            Assert.AreEqual(0.9f, GameSettings.StepVolume(0.8f, 1), 1e-5f);
            Assert.AreEqual(1f, GameSettings.StepVolume(1f, 1), 1e-5f);
            Assert.AreEqual(0f, GameSettings.StepVolume(0f, -1), 1e-5f);
            Assert.AreEqual(0.7f, GameSettings.StepVolume(0.8f, -1), 1e-5f);
        }

        [Test]
        public void SecenekBasaSarar()
        {
            Assert.AreEqual(0, GameSettings.Cycle(2, 3, 1));
            Assert.AreEqual(2, GameSettings.Cycle(0, 3, -1));
        }
    }

    public class KartNadirlikTests
    {
        [Test]
        public void NadirSilahKartiSiradandanFarkli()
        {
            var common = UpgradeOption.ForSkill(SkillId.Balta, 1, Rarity.Siradan);
            var rare = UpgradeOption.ForSkill(SkillId.Balta, 1, Rarity.Nadir);
            Assert.AreNotEqual(common.Description, rare.Description);
            StringAssert.Contains("+%15 kalıcı silah hasarı", rare.Description);
            StringAssert.Contains("Hasar 18 → 23", common.Description);
        }

        [Test]
        public void SilahBonusuSadeceOSilahaUygulanir()
        {
            var s = new PlayerStats();
            s.AddSkillDamage(SkillId.Balta, RarityInfo.SkillDamageBonus(Rarity.Nadir));
            s.AddSkillDamage(SkillId.Balta, RarityInfo.SkillDamageBonus(Rarity.Efsanevi));
            Assert.AreEqual(1.55f, s.SkillDamageMul(SkillId.Balta), 1e-5f);
            Assert.AreEqual(1f, s.SkillDamageMul(SkillId.Hancer));
        }

        [Test]
        public void KartHavuzuGenisledi()
        {
            var picks = UpgradePicker.Pick(new Dictionary<SkillId, int>(), new PlayerStats(), new System.Random(1), count: 100);
            Assert.AreEqual(Enum.GetValues(typeof(SkillId)).Length + Enum.GetValues(typeof(PassiveId)).Cast<PassiveId>().Count(PlayerStats.Havuzda), picks.Count);
            Assert.GreaterOrEqual(picks.Count, 18);
        }

        [Test]
        public void YeniPasiflerEtkiliVeYazili()
        {
            foreach (PassiveId id in Enum.GetValues(typeof(PassiveId)))
            {
                if (!PlayerStats.Havuzda(id)) continue;
                var s = new PlayerStats();
                Assert.IsTrue(s.Apply(id));
                Assert.IsFalse(string.IsNullOrEmpty(UpgradeOption.ForPassive(id, 0).Description), id.ToString());
            }
            var titles = Enum.GetValues(typeof(PassiveId)).Cast<PassiveId>().Select(UpgradeOption.PassiveTitle).ToList();
            Assert.AreEqual(titles.Count, titles.Distinct().Count());
            var k = new PlayerStats();
            k.Apply(PassiveId.Keskinlik);
            Assert.AreEqual(PlayerStats.BaseAmount(PassiveId.Keskinlik), k.CritChance, 1e-5f);
        }
    }

    public class CharacterTests
    {
        [Test]
        public void KahramanBonuslariUygulanir()
        {
            var knight = new PlayerStats();
            CharacterInfo.Apply(CharacterId.Sovalye, knight);
            Assert.AreEqual(140f, knight.MaxHealth, 1e-3f);
            Assert.AreEqual(0.10f, knight.Armor, 1e-3f);

            var barb = new PlayerStats();
            CharacterInfo.Apply(CharacterId.Barbar, barb);
            Assert.AreEqual(1.2f, barb.DamageMul, 1e-3f);
        }

        [Test]
        public void HerKahramaninFarkliBaslangicSilahiVar()
        {
            var skills = Enum.GetValues(typeof(CharacterId)).Cast<CharacterId>().Select(CharacterInfo.StartSkill).ToList();
            Assert.AreEqual(skills.Count, skills.Distinct().Count());
        }
    }
}
