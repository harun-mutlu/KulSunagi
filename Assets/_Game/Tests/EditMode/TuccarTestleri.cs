using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class TuccarTestleri
    {
        [Test]
        public void HakBedeliOnBindenBaslayipIkiBinBesYuzArtar()
        {
            // Harun 2026-12-06: ilk evrim 10.000 kesme, sonra her hak bir öncekinden 2.500 pahalı (toplamda 10.000, 22.500, 37.500 ...)
            Assert.AreEqual(10000, EvrimKurallari.HakEsigi(1));
            Assert.AreEqual(22500, EvrimKurallari.HakEsigi(2));
            Assert.AreEqual(37500, EvrimKurallari.HakEsigi(3));
            Assert.AreEqual(55000, EvrimKurallari.HakEsigi(4));
            Assert.AreEqual(0, EvrimKurallari.Kazanilan(0));
            Assert.AreEqual(0, EvrimKurallari.Kazanilan(9999));
            Assert.AreEqual(1, EvrimKurallari.Kazanilan(10000), "ilk hak 10.000'de");
            Assert.AreEqual(1, EvrimKurallari.Kazanilan(22499));
            Assert.AreEqual(2, EvrimKurallari.Kazanilan(22500));
            Assert.AreEqual(3, EvrimKurallari.Kazanilan(40000));
            Assert.AreEqual(10000, EvrimKurallari.SonrakineKalan(0));
            Assert.AreEqual(1, EvrimKurallari.SonrakineKalan(9999));
            Assert.AreEqual(12500, EvrimKurallari.SonrakineKalan(10000), "ikinci hak 12.500 kesme sonra");
            Assert.AreEqual(0, EvrimKurallari.Kazanilan(-5));
        }

        [Test]
        public void TuccarUcDakikadaGelirDoksanSaniyeKalir()
        {
            Assert.IsFalse(TuccarKurallari.Burada(179f));
            Assert.IsTrue(TuccarKurallari.Burada(180f));
            Assert.IsTrue(TuccarKurallari.Burada(269f));
            Assert.IsFalse(TuccarKurallari.Burada(271f));
            Assert.IsTrue(TuccarKurallari.Burada(360f), "her 3 dakikada bir");
            Assert.AreEqual(-1, TuccarKurallari.Gelis(100f));
            Assert.AreEqual(0, TuccarKurallari.Gelis(200f));
            Assert.AreEqual(1, TuccarKurallari.Gelis(400f));
            Assert.AreEqual(60f, TuccarKurallari.KalanSure(210f), 1e-3f);
        }

        [Test]
        public void HazirListeleriEnUstSeviyeVeEvrimsiz()
        {
            var s = new PlayerStats();
            var skills = new Dictionary<SkillId, int> { [SkillId.Balta] = SkillInfo.MaxLevel, [SkillId.Hancer] = 3, [SkillId.Zincir] = SkillInfo.MaxLevel };
            s.Evolve(SkillId.Zincir);
            CollectionAssert.AreEqual(new[] { SkillId.Balta }, EvrimKurallari.HazirSilahlar(skills, s));
            for (int i = 0; i < PlayerStats.PassiveMaxLevel; i++) s.Apply(PassiveId.Guc);
            s.Apply(PassiveId.Zirh);
            CollectionAssert.AreEqual(new[] { PassiveId.Guc }, EvrimKurallari.HazirPasifler(s));
            s.Evolve(PassiveId.Guc);
            Assert.AreEqual(0, EvrimKurallari.HazirPasifler(s).Count);
        }

        [Test]
        public void EvrimSeviyeKartlarindaCikmaz()
        {
            var s = new PlayerStats();
            var skills = new Dictionary<SkillId, int> { [SkillId.Balta] = SkillInfo.MaxLevel };
            for (int seed = 0; seed < 50; seed++)
                Assert.IsFalse(UpgradePicker.Pick(skills, s, new Random(seed)).Any(o => o.Kind == UpgradeKind.Evolution));
        }

        [Test]
        public void HerPasifinEvrimiVarAdlariFarkli()
        {
            var ids = Enum.GetValues(typeof(PassiveId)).Cast<PassiveId>().Where(PlayerStats.Havuzda).ToList();
            Assert.AreEqual(16, ids.Count);
            foreach (var id in ids)
            {
                Assert.IsFalse(string.IsNullOrEmpty(PasifEvrimInfo.Title(id)), id.ToString());
                Assert.IsFalse(string.IsNullOrEmpty(PasifEvrimInfo.Description(id)), id.ToString());
            }
            Assert.AreEqual(ids.Count, ids.Select(PasifEvrimInfo.Title).Distinct().Count());
        }

        [Test]
        public void PasifEvrimIstatistikleri()
        {
            var s = new PlayerStats();
            float dmg = s.DamageMul, area = s.AreaMul, dur = s.DurationMul, hp = s.MaxHealth, rage = s.RageRadiusMul;
            Assert.AreEqual(2f, s.CritMul);
            Assert.AreEqual(0f, s.DoubleHitChance);
            Assert.IsTrue(s.Evolve(PassiveId.Guc));
            Assert.IsFalse(s.Evolve(PassiveId.Guc), "bir kez");
            Assert.AreEqual(dmg + 0.2f, s.DamageMul, 1e-4f);
            Assert.AreEqual(0.1f, s.DoubleHitChance, 1e-4f);
            s.Evolve(PassiveId.Keskinlik); Assert.AreEqual(3f, s.CritMul);
            s.Evolve(PassiveId.Genislik); Assert.AreEqual(area + 0.2f, s.AreaMul, 1e-4f); Assert.AreEqual(dur + 0.25f, s.DurationMul, 1e-4f);
            s.Evolve(PassiveId.Dayaniklilik); Assert.AreEqual(hp + 50f, s.MaxHealth, 1e-4f);
            s.Evolve(PassiveId.OfkeAtesi); Assert.AreEqual(rage * 1.5f, s.RageRadiusMul, 1e-4f);
            Assert.AreEqual(1f, s.RegenMul(0.2f));
            s.Evolve(PassiveId.Yenilenme);
            Assert.AreEqual(2f, s.RegenMul(0.8f)); Assert.AreEqual(4f, s.RegenMul(0.2f));
            Assert.AreEqual(1f, s.IncomingMul(true));
            s.Evolve(PassiveId.Ceviklik);
            Assert.AreEqual(0.9f, s.IncomingMul(true), 1e-4f); Assert.AreEqual(1f, s.IncomingMul(false));
            Assert.IsFalse(s.Evolve(PassiveId.Atilganlik));
        }

        [Test]
        public void ZamanBukucuSurumuSilahlariYeniler()
        {
            int gorulen = ZamanBukucu.Surum;
            Assert.IsFalse(ZamanBukucu.Yeni(ref gorulen));
            ZamanBukucu.Yenile();
            Assert.IsTrue(ZamanBukucu.Yeni(ref gorulen));
            Assert.IsFalse(ZamanBukucu.Yeni(ref gorulen));
        }

        [Test]
        public void SicrayisHasariSeviyeyleBuyur()
        {
            Assert.Greater(PasifEvrimInfo.SicrayisHasari(30), PasifEvrimInfo.SicrayisHasari(5));
        }
    }
}
