using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    /// <summary>Harita geçişi beklemesin: yol alanı başka haritalar için arka planda önceden hesaplanır.</summary>
    public class HaritaOnHesapTestleri
    {
        HaritaVerisi eski;
        [SetUp] public void Kur() => eski = Zemin.Harita;
        [TearDown] public void Birak() => Zemin.Harita = eski;

        [Test]
        public void BaskaHaritaninYuksekligiEtkinmisGibiHesaplanir()
        {
            var noktalar = new[] { new Vector2(0f, 0f), new Vector2(40f, -25f), new Vector2(-120f, 80f), new Vector2(200f, 150f) };
            Zemin.Harita = HaritaVerisi.LavSunagi;
            var beklenen = new float[noktalar.Length];
            for (int i = 0; i < noktalar.Length; i++) beklenen[i] = Zemin.Yukseklik(noktalar[i].x, noktalar[i].y);
            bool lav = Zemin.LavdaMi(Zemin.Harita.dereler[0][0].x, Zemin.Harita.dereler[0][0].y);

            Zemin.Harita = HaritaVerisi.KulluOrman;
            Zemin.Haritada(HaritaVerisi.LavSunagi, () =>
            {
                for (int i = 0; i < noktalar.Length; i++) Assert.AreEqual(beklenen[i], Zemin.Yukseklik(noktalar[i].x, noktalar[i].y), 1e-4f);
                Assert.AreEqual(lav, Zemin.LavdaMi(HaritaVerisi.LavSunagi.dereler[0][0].x, HaritaVerisi.LavSunagi.dereler[0][0].y));
            });
            Assert.AreSame(HaritaVerisi.KulluOrman, Zemin.Harita, "genel harita değişmez");
        }

        [Test]
        public void OnHesapHazirOluncaVerilir()
        {
            var on = new YolAlaniOnbellek<object>(h => new object());
            on.Baslat(HaritaVerisi.DonmusMezarlik);
            object a = null;
            for (int i = 0; i < 200 && a == null; i++) { System.Threading.Thread.Sleep(10); a = on.Al(HaritaVerisi.DonmusMezarlik); }
            Assert.IsNotNull(a);
            Assert.AreSame(a, on.Al(HaritaVerisi.DonmusMezarlik), "bir kez hesaplanır");
            Assert.IsNull(on.Al(HaritaVerisi.LavSunagi), "başlatılmayan hazır değil");
        }
    }
}
