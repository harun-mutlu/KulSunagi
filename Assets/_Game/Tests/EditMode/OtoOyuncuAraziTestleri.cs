using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    /// <summary>Test botunun haritayı okuması: lav nehri, köprüler, yamaçlar.</summary>
    public class OtoOyuncuAraziTestleri
    {
        HaritaVerisi eski;
        [SetUp] public void Kur() { eski = Zemin.Harita; Zemin.Harita = HaritaVerisi.LavSunagi; }
        [TearDown] public void Birak() => Zemin.Harita = eski;

        // Lav nehrinin köprüsüz bir parçası: orta nokta ve dereye dik yön
        static void KopruszParca(out Vector3 orta, out Vector3 dik)
        {
            var d = Zemin.Harita.dereler[0];
            var a = d[0]; var b = d[1];
            var m = (a + b) * 0.5f;
            var y = (b - a).normalized;
            orta = new Vector3(m.x, 0f, m.y);
            dik = new Vector3(-y.y, 0f, y.x);
        }

        [Test]
        public void NehirOrtasiLavKopruOrtasiDegil()
        {
            KopruszParca(out var orta, out _);
            Assert.IsTrue(Zemin.LavdaMi(orta.x, orta.z));
            Zemin.Harita.Kopru(0, out var k, out _);
            Assert.IsFalse(Zemin.LavdaMi(k.x, k.y));
        }

        [Test]
        public void NehirKarsisinaGidenYolKopruyeSapar()
        {
            KopruszParca(out var orta, out var dik);
            var pos = orta + dik * 15f;
            var hedef = orta - dik * 15f;
            Assert.IsTrue(OtoOyuncu.LavKeser(pos, hedef));
            var ara = OtoOyuncu.KopruUzerinden(pos, hedef);
            Assert.AreNotEqual(hedef, ara);
            Assert.IsFalse(Zemin.LavdaMi(ara.x, ara.z));
            // ara hedef bir köprünün başında
            var H = Zemin.Harita;
            float enYakin = float.MaxValue;
            for (int i = 0; i < H.kopruler.Length; i++)
            {
                H.Kopru(i, out var k, out _);
                enYakin = Mathf.Min(enYakin, (new Vector2(ara.x, ara.z) - k).magnitude);
            }
            Assert.Less(enYakin, H.dereGen + 0.5f);
        }

        [Test]
        public void AyniYakadakiHedefDegismez()
        {
            KopruszParca(out var orta, out var dik);
            var pos = orta + dik * 15f;
            var hedef = orta + dik * 25f;
            Assert.AreEqual(hedef, OtoOyuncu.KopruUzerinden(pos, hedef));
        }

        [Test]
        public void KiyidanLavaYurunmezAcikYonBulunur()
        {
            KopruszParca(out var orta, out var dik);
            var kiyi = orta + dik * 5f;
            Assert.IsFalse(Zemin.LavdaMi(kiyi.x, kiyi.z));
            Assert.IsFalse(OtoOyuncu.Yurunur(kiyi, -dik));
            var yon = OtoOyuncu.AcikYon(kiyi, -dik);
            Assert.IsTrue(OtoOyuncu.Yurunur(kiyi, yon));
        }

        [Test]
        public void LavIcindenKiyiyaCikar()
        {
            KopruszParca(out var orta, out _);
            Assert.IsTrue(OtoOyuncu.LavdanCikis(orta, out var yon));
            var q = orta + yon * 12f;
            Assert.IsFalse(Zemin.LavdaMi(q.x, q.z));
        }

        [Test]
        public void HaritaSiniriYurunmez()
        {
            var kenar = new Vector3(RunConfig.ArenaRadius - 3f, 0f, 0f);
            Assert.IsFalse(OtoOyuncu.Yurunur(kenar, Vector3.right));
        }
    }
}
