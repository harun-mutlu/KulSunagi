using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class XpProgressionTests
    {
        [Test]
        public void IlkSeviye5TecrubeIster()
        {
            var xp = new XpProgression();
            Assert.AreEqual(1, xp.Level);
            Assert.AreEqual(5, xp.XpToNext);
            Assert.AreEqual(0, xp.Add(4));
            Assert.AreEqual(1, xp.Add(1));
            Assert.AreEqual(2, xp.Level);
            Assert.AreEqual(0, xp.Xp);
        }

        [Test]
        public void EgriOnizlemeyleAyni()
        {
            Assert.AreEqual(5, DengeKurallari.Istek(1));
            Assert.AreEqual(10, DengeKurallari.Istek(2));
            Assert.AreEqual(18, DengeKurallari.Istek(3));
        }

        [Test]
        public void TekSeferdeBirdenFazlaSeviyeAtlanabilir()
        {
            var xp = new XpProgression();
            Assert.AreEqual(2, xp.Add(5 + 10 + 3));
            Assert.AreEqual(3, xp.Level);
            Assert.AreEqual(3, xp.Xp);
            Assert.AreEqual(18, xp.XpToNext);
        }

        [Test]
        public void SifirVeNegatifTecrubeYokSayilir()
        {
            var xp = new XpProgression();
            Assert.AreEqual(0, xp.Add(0));
            Assert.AreEqual(0, xp.Add(-3));
            Assert.AreEqual(0, xp.Xp);
        }
    }

    public class HealthTests
    {
        [Test]
        public void HasarCaniDusurur_SifirinAltinaInmez()
        {
            var h = new Health(100f);
            Assert.IsTrue(h.TakeDamage(30f, 0f));
            Assert.AreEqual(70f, h.Current);
            h.TakeDamage(500f, 1f);
            Assert.AreEqual(0f, h.Current);
            Assert.IsTrue(h.IsDead);
        }

        [Test]
        public void DokunulmazlikSuresiIcindekiHasarYokSayilir()
        {
            var h = new Health(100f, 0.45f);
            Assert.IsTrue(h.TakeDamage(6f, 10f));
            Assert.IsFalse(h.TakeDamage(6f, 10.3f));
            Assert.IsTrue(h.TakeDamage(6f, 10.46f));
            Assert.AreEqual(88f, h.Current);
        }

        [Test]
        public void OluyeHasarVeIyilesmeIslemez()
        {
            var h = new Health(10f);
            h.TakeDamage(10f, 0f);
            Assert.IsFalse(h.TakeDamage(1f, 5f));
            h.Heal(5f);
            Assert.AreEqual(0f, h.Current);
        }

        [Test]
        public void IyilesmeMaksimumuGecmez_SetMaxDoldurabilir()
        {
            var h = new Health(100f);
            h.TakeDamage(50f, 0f);
            h.Heal(80f);
            Assert.AreEqual(100f, h.Current);
            h.TakeDamage(40f, 1f);
            h.SetMax(120f, fill: true);
            Assert.AreEqual(120f, h.Current);
            h.SetMax(50f, fill: false);
            Assert.AreEqual(50f, h.Current);
        }
    }

    public class PlayerStatsTests
    {
        [Test]
        public void BaslangicDegerleri()
        {
            var s = new PlayerStats();
            Assert.AreEqual(7f, s.MoveSpeed);
            Assert.AreEqual(100f, s.MaxHealth);
            Assert.AreEqual(3.2f, s.MagnetRadius, 1e-5);
            Assert.AreEqual(1f, s.DamageMul);
        }

        [Test]
        public void PasiflerDogruEtkiyiVerir()
        {
            var s = new PlayerStats();
            s.Apply(PassiveId.Guc);
            s.Apply(PassiveId.Ceviklik);
            s.Apply(PassiveId.Genislik);
            s.Apply(PassiveId.SeriEl);
            s.Apply(PassiveId.Dayaniklilik);
            s.Apply(PassiveId.Miknatis);
            Assert.AreEqual(1.15f, s.DamageMul, 1e-5);
            Assert.AreEqual(7.7f, s.MoveSpeed, 1e-4);
            Assert.AreEqual(1.12f, s.AreaMul, 1e-5);
            Assert.AreEqual(0.92f, s.CooldownMul, 1e-5);
            Assert.AreEqual(120f, s.MaxHealth);
            Assert.AreEqual(4.16f, s.MagnetRadius, 1e-4);
        }

        [Test]
        public void PasifEnFazla5Seviye()
        {
            var s = new PlayerStats();
            for (int i = 0; i < 5; i++) Assert.IsTrue(s.Apply(PassiveId.Guc));
            Assert.IsFalse(s.Apply(PassiveId.Guc));
            Assert.AreEqual(5, s.LevelOf(PassiveId.Guc));
            Assert.AreEqual(1.75f, s.DamageMul, 1e-5);
        }
    }

    public class SparkBoltStatsTests
    {
        [Test]
        public void SeviyeyeGoreDegerler()
        {
            Assert.AreEqual(0.88f, SparkBoltStats.Cooldown(1, 1f), 1e-5);
            Assert.AreEqual(0.53f, SparkBoltStats.Cooldown(6, 1f), 1e-5);
            Assert.AreEqual(2, SparkBoltStats.Count(1));
            Assert.AreEqual(3, SparkBoltStats.Count(2));
            Assert.AreEqual(5, SparkBoltStats.Count(6));
            Assert.AreEqual(20.8f, SparkBoltStats.Damage(1), 1e-3f);
            Assert.AreEqual(52.8f, SparkBoltStats.Damage(6), 1e-3f);
            Assert.AreEqual(4, SparkBoltStats.Pierce(3));
            Assert.AreEqual(9, SparkBoltStats.Pierce(4));
        }

        [Test]
        public void BeklemeAltSiniri035_SonraCarpanUygulanir()
        {
            Assert.AreEqual(0.35f * 0.5f, SparkBoltStats.Cooldown(20, 0.5f), 1e-5);
        }
    }

    public class SpawnTests
    {
        [Test]
        public void DogmaHiziVeCanCarpani()
        {
            Assert.AreEqual(2.4f, SpawnSchedule.SpawnsPerSecond(0f), 1e-5);
            Assert.AreEqual(22.4f, SpawnSchedule.SpawnsPerSecond(300f), 1e-4);
            Assert.AreEqual(1f, SpawnSchedule.HealthMultiplier(0f));
            Assert.AreEqual(2.65f, SpawnSchedule.HealthMultiplier(300f), 1e-4);
            Assert.AreEqual(1f, SpawnSchedule.DamageMultiplier(0f));
            Assert.AreEqual(1.68f, SpawnSchedule.DamageMultiplier(300f), 1e-4);
        }

        [Test]
        public void BirikimTamSayiyaCevrilir()
        {
            var a = new SpawnAccumulator();
            int total = 0;
            for (int i = 0; i < 100; i++) total += a.Tick(0.01f, 0f, 0); // 1 saniye, 2,4 doğum/sn
            Assert.AreEqual(2, total);
        }

        [Test]
        public void CanliSiniriAsilmaz()
        {
            var a = new SpawnAccumulator();
            Assert.AreEqual(0, a.Tick(10f, 300f, SpawnSchedule.MaxAlive));
            Assert.AreEqual(2, new SpawnAccumulator().Tick(10f, 300f, SpawnSchedule.MaxAlive - 2));
        }
    }

    public class UpgradePickerTests
    {
        static Dictionary<SkillId, int> Skills(int level) =>
            Enum.GetValues(typeof(SkillId)).Cast<SkillId>().ToDictionary(id => id, _ => level);

        static PlayerStats MaxedStats(PassiveId? except = null)
        {
            var s = new PlayerStats();
            foreach (PassiveId id in Enum.GetValues(typeof(PassiveId)))
                for (int i = 0; i < (id == except ? 1 : 5); i++) s.Apply(id); // istisna elde ama en üstte değil (yuvası dolu)
            foreach (SkillId id in Enum.GetValues(typeof(SkillId))) s.Evolve(id);
            return s;
        }

        [Test]
        public void UcFarkliKartCikar()
        {
            var picks = UpgradePicker.Pick(new Dictionary<SkillId, int> { [SkillId.Kivilcim] = 1 }, new PlayerStats(), new Random(1));
            Assert.AreEqual(3, picks.Count);
            Assert.AreEqual(3, picks.Select(p => (p.Kind, p.Skill, p.Passive)).Distinct().Count());
        }

        [Test]
        public void SahipOlunmayanSkillYeniOlarakGelir()
        {
            var picks = UpgradePicker.Pick(new Dictionary<SkillId, int> { [SkillId.Kivilcim] = 1 }, MaxedStats(), new Random(5), count: Enum.GetValues(typeof(SkillId)).Length);
            Assert.AreEqual(Enum.GetValues(typeof(SkillId)).Length, picks.Count);
            Assert.IsTrue(picks.All(p => p.Kind == UpgradeKind.Skill));
            Assert.AreEqual(1, picks.Single(p => p.Skill == SkillId.Kivilcim).CurrentLevel);
            Assert.AreEqual(0, picks.Single(p => p.Skill == SkillId.Yildirim).CurrentLevel);
        }

        [Test]
        public void EnUstSeviyedekilerCikmaz()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var picks = UpgradePicker.Pick(Skills(SkillInfo.MaxLevel), MaxedStats(except: PassiveId.Guc), new Random(seed));
                Assert.AreEqual(3, picks.Count);
                Assert.AreEqual(UpgradeKind.Passive, picks[0].Kind);
                Assert.AreEqual(PassiveId.Guc, picks[0].Passive);
                Assert.IsTrue(picks.Skip(1).All(p => p.Kind == UpgradeKind.Boon), "boş yuvalar kutsamayla dolar");
            }
        }

        [Test]
        public void HerSeyMaksimumdaysaUcKutsamaCikar()
        {
            var picks = UpgradePicker.Pick(Skills(SkillInfo.MaxLevel), MaxedStats(), new Random(3));
            Assert.AreEqual(3, picks.Count);
            Assert.IsTrue(picks.All(p => p.Kind == UpgradeKind.Boon));
        }

        [Test]
        public void KartMetinleriSeviyeyiGosterir()
        {
            Assert.AreEqual("Silah, seviye 2 → 3", UpgradeOption.ForSkill(SkillId.Kivilcim, 2).LevelText);
            Assert.AreEqual("Yeni silah", UpgradeOption.ForSkill(SkillId.Bicak, 0).LevelText);
            Assert.AreEqual("Dönen Bıçaklar", UpgradeOption.ForSkill(SkillId.Bicak, 0).Title);
            Assert.AreEqual("Yeni pasif", UpgradeOption.ForPassive(PassiveId.Miknatis, 0).LevelText);
            Assert.AreEqual("Mıknatıs", UpgradeOption.ForPassive(PassiveId.Miknatis, 0).Title);
        }
    }

    public class NadirlikTests
    {
        [Test]
        public void CarpanlarVeSkillSeviyesi()
        {
            Assert.AreEqual(1f, RarityInfo.Multiplier(Rarity.Siradan));
            Assert.AreEqual(2.75f, RarityInfo.Multiplier(Rarity.Efsanevi));
            Assert.AreEqual(1, RarityInfo.SkillLevels(Rarity.Nadir));
            Assert.AreEqual(2, RarityInfo.SkillLevels(Rarity.Destansi));
        }

        [Test]
        public void NadirPasifDahaGucluEtkiVerir()
        {
            var s = new PlayerStats();
            s.Apply(PassiveId.Guc, RarityInfo.Multiplier(Rarity.Destansi));
            Assert.AreEqual(1.30f, s.DamageMul, 1e-5);
            Assert.AreEqual(1, s.LevelOf(PassiveId.Guc));
            Assert.AreEqual("+%30 hasar", UpgradeOption.ForPassive(PassiveId.Guc, 0, Rarity.Destansi).Description);
            Assert.AreEqual("+55 maks can, canı doldurur", UpgradeOption.ForPassive(PassiveId.Dayaniklilik, 0, Rarity.Efsanevi).Description);
        }

        [Test]
        public void DestansiSkillIkiSeviyeAtlarAmaSiniriAsmaz()
        {
            Assert.AreEqual(4, UpgradeOption.ForSkill(SkillId.Halka, 2, Rarity.Destansi).TargetLevel);
            Assert.AreEqual(SkillInfo.MaxLevel, UpgradeOption.ForSkill(SkillId.Halka, 5, Rarity.Efsanevi).TargetLevel);
            Assert.AreEqual("Silah, seviye 2 → 4", UpgradeOption.ForSkill(SkillId.Halka, 2, Rarity.Destansi).LevelText);
        }

        [Test]
        public void NadirlikDagilimiMakul()
        {
            var rng = new Random(42);
            var counts = new int[4];
            for (int i = 0; i < 10000; i++) counts[(int)RarityInfo.Roll(rng)]++;
            Assert.That(counts[0], Is.InRange(5600, 6400));
            Assert.That(counts[1], Is.InRange(2500, 3100));
            Assert.That(counts[2], Is.InRange(800, 1200));
            Assert.That(counts[3], Is.InRange(120, 300));
        }
    }

    public class YeniSkillTests
    {
        [Test]
        public void BicakDegerleri()
        {
            Assert.AreEqual(2, BladeStats.Count(1));
            Assert.AreEqual(7, BladeStats.Count(6));
            Assert.AreEqual(3.25f, BladeStats.Radius(1, 1f), 1e-5);
            Assert.AreEqual(9.2f, BladeStats.Damage(1), 1e-3f);
        }

        [Test]
        public void HalkaDegerleri()
        {
            Assert.AreEqual(2.75f, ShockStats.Cooldown(1, 1f), 1e-5);
            Assert.AreEqual(1.2f, ShockStats.Cooldown(10, 1f), 1e-5);
            Assert.AreEqual(5.8f, ShockStats.Radius(1, 1f), 1e-5);
            Assert.AreEqual(12.8f, ShockStats.Damage(1), 1e-3f);
        }

        [Test]
        public void YildirimDegerleri()
        {
            Assert.AreEqual(2.0f, LightningStats.Cooldown(1, 1f), 1e-5);
            Assert.AreEqual(0.95f, LightningStats.Cooldown(9, 1f), 1e-5);
            Assert.AreEqual(3, LightningStats.Strikes(3));
            Assert.AreEqual(19.8f, LightningStats.Damage(1), 1e-3f);
        }
    }
}
