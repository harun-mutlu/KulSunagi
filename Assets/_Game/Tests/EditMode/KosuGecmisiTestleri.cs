using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class KosuGecmisiTestleri
    {
        static GecmisKaydi K(bool kazandi, float sure, int seviye, RunMode mod = RunMode.Bolum, CharacterId c = CharacterId.Sovalye, long zaman = 0)
            => new GecmisKaydi { kazandi = kazandi, sure = sure, seviye = seviye, mod = mod, kahraman = c, zaman = zaman, zorluk = Zorluk.Normal, oldurme = 100, kul = 50 };

        [Test]
        public void YazOkuAyniKayitlariVerir()
        {
            var l = new List<GecmisKaydi> { K(true, 1200f, 34, c: CharacterId.Barbar, zaman: 1234567890L), K(false, 871.5f, 21, RunMode.Sonsuz) };
            var geri = KosuGecmisi.Oku(KosuGecmisi.Yaz(l));
            Assert.AreEqual(2, geri.Count);
            Assert.AreEqual(CharacterId.Barbar, geri[0].kahraman);
            Assert.AreEqual(1234567890L, geri[0].zaman);
            Assert.IsTrue(geri[0].kazandi);
            Assert.AreEqual(871.5f, geri[1].sure, 1e-3f);
            Assert.AreEqual(RunMode.Sonsuz, geri[1].mod);
        }

        [Test]
        public void BozukKayitBosListeVerir()
        {
            Assert.AreEqual(0, KosuGecmisi.Oku("").Count);
            Assert.AreEqual(0, KosuGecmisi.Oku(null).Count);
            Assert.AreEqual(0, KosuGecmisi.Oku("{bozuk").Count);
        }

        [Test]
        public void EkleEnBasaKoyarVeSiniriAsmaz()
        {
            var l = new List<GecmisKaydi>();
            for (int i = 0; i < KosuGecmisi.EnFazla + 5; i++) KosuGecmisi.Ekle(l, K(false, i, 1));
            Assert.AreEqual(KosuGecmisi.EnFazla, l.Count);
            Assert.AreEqual(KosuGecmisi.EnFazla + 4, l[0].sure, 1e-3f, "en yeni başta");
        }

        [Test]
        public void EnIyiKazananUzunSureVeYuksekSeviye()
        {
            var l = new List<GecmisKaydi> { K(false, 1500f, 40), K(true, 1200f, 30), K(true, 1200f, 37), K(true, 1100f, 50) };
            Assert.AreEqual(2, KosuGecmisi.EnIyi(l, RunMode.Bolum), "kazanan, sonra süre, sonra seviye");
        }

        [Test]
        public void EnIyiAyniModdanSecilir()
        {
            var l = new List<GecmisKaydi> { K(false, 2400f, 40, RunMode.Sonsuz), K(false, 300f, 9) };
            Assert.AreEqual(1, KosuGecmisi.EnIyi(l, RunMode.Bolum));
            Assert.AreEqual(0, KosuGecmisi.EnIyi(l, RunMode.Sonsuz));
            Assert.AreEqual(-1, KosuGecmisi.EnIyi(new List<GecmisKaydi>(), RunMode.Bolum));
        }

        [Test]
        public void GoreliGunTakvimGununeGore()
        {
            var simdi = new DateTime(2026, 12, 4, 0, 30, 0);
            Assert.AreEqual("Bugün", KosuGecmisi.GoreliGun(simdi, new DateTime(2026, 12, 4, 0, 5, 0)));
            Assert.AreEqual("Dün", KosuGecmisi.GoreliGun(simdi, new DateTime(2026, 12, 3, 23, 50, 0)), "gece yarısından önce oynanan dün sayılır");
            Assert.AreEqual("2 gün önce", KosuGecmisi.GoreliGun(simdi, new DateTime(2026, 12, 2, 12, 0, 0)));
            Assert.AreEqual("12.11.2026", KosuGecmisi.GoreliGun(simdi, new DateTime(2026, 11, 12, 12, 0, 0)), "bir haftadan eskiyse tarih");
        }

        [Test]
        public void SureVeSonucYazisi()
        {
            Assert.AreEqual("20:00 · Sv 34", KosuGecmisi.SureSeviye(K(true, 1200f, 34)));
            Assert.AreEqual("4:05 · Sv 7", KosuGecmisi.SureSeviye(K(false, 245.9f, 7)));
        }

        [Test]
        public void SifirlamaGecmisiDeSiler()
        {
            Assert.IsTrue(Array.IndexOf(IlerlemeSifirlama.SilinenAnahtarlar, KosuGecmisi.Anahtar) >= 0);
        }
    }
}
