using NUnit.Framework;

namespace KulSunagi.Tests
{
    /// <summary>Faz 6: zorluk başarımları, toplam öldürme, zorluk kilidi ve koşu kaydı.</summary>
    public class IlerlemeKilidiTestleri
    {
        static RunSummary Kosu(RunMode m, Zorluk z, bool won = false, float sn = 60f, int kills = 10) =>
            new RunSummary { mode = m, difficulty = z, won = won, seconds = sn, kills = kills };

        [Test]
        public void BolumZaferiYalnizKendiZorlugunuAcar()
        {
            var b = new AchievementBook(new MemoryKulStore());
            var f = b.Evaluate(Kosu(RunMode.Bolum, Zorluk.Zor, won: true));
            Assert.IsTrue(f.Contains(AchievementId.BolumZor));
            Assert.IsFalse(b.IsUnlocked(AchievementId.BolumNormal));
            Assert.IsFalse(b.IsUnlocked(AchievementId.BolumKabus));
            b.Evaluate(Kosu(RunMode.Bolum, Zorluk.Kabus, won: false, sn: 2000f));
            Assert.IsFalse(b.IsUnlocked(AchievementId.BolumKabus), "kaybedilen koşu saymaz");
        }

        [Test]
        public void SonsuzdaOtuzDakika()
        {
            var b = new AchievementBook(new MemoryKulStore());
            b.Evaluate(Kosu(RunMode.Sonsuz, Zorluk.Normal, sn: 1799f));
            Assert.IsFalse(b.IsUnlocked(AchievementId.SonsuzNormal));
            b.Evaluate(Kosu(RunMode.Bolum, Zorluk.Normal, sn: 1900f));
            Assert.IsFalse(b.IsUnlocked(AchievementId.SonsuzNormal), "Bölüm'de sayılmaz");
            b.Evaluate(Kosu(RunMode.Sonsuz, Zorluk.Normal, sn: 1800f));
            Assert.IsTrue(b.IsUnlocked(AchievementId.SonsuzNormal));
            Assert.IsFalse(b.IsUnlocked(AchievementId.SonsuzZor));
        }

        [Test]
        public void ToplamOldurmeKosularBoyuncaBirikir()
        {
            var b = new AchievementBook(new MemoryKulStore());
            b.Evaluate(Kosu(RunMode.Bolum, Zorluk.Normal, kills: 300_000));
            Assert.IsFalse(b.IsUnlocked(AchievementId.Oldurme500B));
            Assert.AreEqual("300 bin/500 bin", b.Progress(AchievementId.Oldurme500B));
            var f = b.Evaluate(Kosu(RunMode.Sonsuz, Zorluk.Kolay, kills: 250_000));
            Assert.IsTrue(f.Contains(AchievementId.Oldurme500B));
            Assert.IsFalse(f.Contains(AchievementId.Oldurme1M));
            Assert.AreEqual(550_000, b.ToplamOldurme);
            Assert.AreEqual("550 bin/1 milyon", b.Progress(AchievementId.Oldurme1M));
            Assert.AreEqual("", b.Progress(AchievementId.Oldurme500B));
        }

        [Test]
        public void YeniOyuncudaYalnizKolayAcik()
        {
            var b = new AchievementBook(new MemoryKulStore());
            b.ZorlukGecisi();
            Assert.IsTrue(b.ZorlukAcik(Zorluk.Kolay));
            Assert.IsFalse(b.ZorlukAcik(Zorluk.Normal));
            Assert.AreEqual(Zorluk.Kolay, b.AcikOlan(Zorluk.Normal));
            b.Evaluate(Kosu(RunMode.Bolum, Zorluk.Kolay, won: true));
            Assert.IsTrue(b.ZorlukAcik(Zorluk.Normal));
            Assert.IsFalse(b.ZorlukAcik(Zorluk.Zor));
            b.Evaluate(Kosu(RunMode.Bolum, Zorluk.Normal, won: true));
            Assert.IsTrue(b.ZorlukAcik(Zorluk.Zor));
            Assert.IsFalse(b.ZorlukAcik(Zorluk.Kabus));
            b.Evaluate(Kosu(RunMode.Bolum, Zorluk.Zor, won: true));
            Assert.AreEqual(Zorluk.Kabus, b.EnZorAcik);
        }

        [Test]
        public void SonsuzZaferiKilidiAcmaz()
        {
            var b = new AchievementBook(new MemoryKulStore());
            b.ZorlukGecisi();
            b.Evaluate(Kosu(RunMode.Sonsuz, Zorluk.Kolay, won: true, sn: 2000f));
            Assert.IsFalse(b.ZorlukAcik(Zorluk.Normal));
        }

        [Test]
        public void EskiKayittaNormaleKadarAcik()
        {
            var store = new MemoryKulStore();
            store.SetInt("Basarim." + AchievementId.IlkAdim, 1);
            var b = new AchievementBook(store);
            b.ZorlukGecisi();
            Assert.IsTrue(b.ZorlukAcik(Zorluk.Normal));
            Assert.IsFalse(b.ZorlukAcik(Zorluk.Zor));
            Assert.AreEqual(Zorluk.Normal, b.AcikOlan(Zorluk.Kabus));
        }

        [Test]
        public void GecisBirKezYapilir()
        {
            var b = new AchievementBook(new MemoryKulStore());
            b.ZorlukGecisi();
            b.Evaluate(Kosu(RunMode.Bolum, Zorluk.Kolay)); // İlk Adım açılır
            b.ZorlukGecisi();
            Assert.IsFalse(b.ZorlukAcik(Zorluk.Normal), "geçişten sonra kazanılan başarım eski kayıt sayılmaz");
        }

        [Test]
        public void SifirlamaKilidiVeToplamiSiler()
        {
            var store = new MemoryKulStore();
            store.SetInt("Basarim." + AchievementId.IlkAdim, 1);
            var b = new AchievementBook(store);
            b.ZorlukGecisi();
            b.Evaluate(Kosu(RunMode.Bolum, Zorluk.Normal, won: true, kills: 1000));
            IlerlemeSifirlama.Sifirla(store);
            var y = new AchievementBook(store);
            y.ZorlukGecisi();
            Assert.AreEqual(0, y.ToplamOldurme);
            Assert.IsFalse(y.ZorlukAcik(Zorluk.Normal));
            Assert.IsFalse(y.ZorlukAcik(Zorluk.Zor));
        }

        [Test]
        public void ZorlukBasarimlariDogruGruptaVeSirada()
        {
            foreach (Zorluk z in System.Enum.GetValues(typeof(Zorluk)))
            {
                Assert.AreEqual(BasarimGrubu.Bolum, AchievementInfo.Grup(AchievementInfo.Bolum(z)));
                Assert.AreEqual(BasarimGrubu.Sonsuz, AchievementInfo.Grup(AchievementInfo.Sonsuz(z)));
                Assert.AreEqual(z, AchievementInfo.ZorlukOf(AchievementInfo.Bolum(z)));
                Assert.AreEqual(z, AchievementInfo.ZorlukOf(AchievementInfo.Sonsuz(z)));
            }
            Assert.AreEqual(BasarimGrubu.Genel, AchievementInfo.Grup(AchievementId.Oldurme5M));
            Assert.AreEqual("Bölüm modunu Kâbus zorlukta bitir", AchievementInfo.Description(AchievementId.BolumKabus));
            Assert.AreEqual("Tüm koşularda 5 milyon düşman öldür", AchievementInfo.Description(AchievementId.Oldurme5M));
        }

        [Test]
        public void KosuKaydiSayarVeIlkAniTutar()
        {
            var k = new KosuKaydi();
            Assert.AreEqual(-1f, k.Since(SkillId.Balta));
            k.Aldi(SkillId.Balta, 30f);
            k.Aldi(SkillId.Balta, 90f);
            k.Aldi(PassiveId.Guc, 12f);
            k.Aldi(ItemId.KumSaati, 50f);
            k.Aldi(ItemId.KumSaati, 70f);
            k.Oldurdu(SkillId.Balta); k.Oldurdu(SkillId.Balta);
            Assert.AreEqual(2, k.Alinma(SkillId.Balta));
            Assert.AreEqual(30f, k.Since(SkillId.Balta));
            Assert.AreEqual(1, k.Alinma(PassiveId.Guc));
            Assert.AreEqual(50f, k.Since(ItemId.KumSaati));
            Assert.AreEqual(2, k.KillsOf(SkillId.Balta));
            Assert.AreEqual(10f, KosuKaydi.Dps(1000f, 130f, 30f), 0.001f);
            Assert.AreEqual(500f, KosuKaydi.Dps(500f, 30f, 30f), 0.001f, "ilk saniyede şişmez");
            Assert.AreEqual(0f, KosuKaydi.Dps(500f, 30f, -1f));
            k.Sifirla();
            Assert.AreEqual(0, k.Alinma(SkillId.Balta));
            Assert.AreEqual(-1f, k.Since(ItemId.KumSaati));
        }
    }
}
