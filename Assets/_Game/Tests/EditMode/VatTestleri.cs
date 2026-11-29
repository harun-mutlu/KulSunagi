using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    /// <summary>Pişirilmiş animasyon (VAT) kuralları: kare seçimi, klip bitişi, doku yerleşimi, LOD.</summary>
    public class VatTestleri
    {
        static VatKlip Dongu => new VatKlip { bas = 10, kare = 20, sure = 1f, dongu = true, cikis = -1f };
        static VatKlip Tek => new VatKlip { bas = 30, kare = 11, sure = 2f, dongu = false, cikis = 0.9f };

        [Test]
        public void VurusParlamasiHafifVeSoner()
        {
            Assert.LessOrEqual(VatKurallari.Parlama(1f), 0.5f, "tam güç parlama modeli bembeyaz yapar");
            Assert.Greater(VatKurallari.Parlama(1f), 0.2f, "vuruş yine belli olmalı");
            Assert.Less(VatKurallari.Parlama(0.5f), VatKurallari.Parlama(1f));
            Assert.AreEqual(0f, VatKurallari.Parlama(0f));
            Assert.AreEqual(0f, VatKurallari.Parlama(-1f));
        }

        [Test]
        public void DonguKlibiBasaSarar()
        {
            var a = VatKurallari.Kare(Dongu, 0f);
            Assert.AreEqual(10f, a.x); Assert.AreEqual(11f, a.y); Assert.AreEqual(0f, a.z, 1e-4f);
            // Son karede bir sonraki kare klibin ilk karesi olmalı
            var b = VatKurallari.Kare(Dongu, 0.975f);
            Assert.AreEqual(29f, b.x); Assert.AreEqual(10f, b.y); Assert.AreEqual(0.5f, b.z, 1e-3f);
            var c = VatKurallari.Kare(Dongu, 1.025f);
            Assert.AreEqual(10f, c.x); Assert.AreEqual(0.5f, c.z, 1e-3f);
        }

        [Test]
        public void TekSeferlikKlipSonKaredeKalir()
        {
            var a = VatKurallari.Kare(Tek, 1f);
            Assert.AreEqual(35f, a.x); Assert.AreEqual(36f, a.y);
            var b = VatKurallari.Kare(Tek, 50f);
            Assert.AreEqual(40f, b.x); Assert.AreEqual(40f, b.y);
        }

        [Test]
        public void KlipCikisZamanindaBiter()
        {
            Assert.IsFalse(VatKurallari.Bitti(Tek, 1.7f));
            Assert.IsTrue(VatKurallari.Bitti(Tek, 1.81f));
            Assert.IsFalse(VatKurallari.Bitti(Dongu, 100f), "döngü hiç bitmez");
            var olum = Tek; olum.cikis = -1f;
            Assert.IsFalse(VatKurallari.Bitti(olum, 100f), "ölüm son karede bekler");
        }

        [Test]
        public void DokuYerlesimiKoseleriSigdirir()
        {
            var y = VatKurallari.Yerlesim(5028);
            Assert.AreEqual(2048, y.x); Assert.AreEqual(3, y.y);
            y = VatKurallari.Yerlesim(900);
            Assert.AreEqual(900, y.x); Assert.AreEqual(1, y.y);
            Assert.AreEqual(new Vector2Int(5027 % 2048, 7 * 3 + 5027 / 2048), VatKurallari.Texel(5027, 7, 2048, 3));
        }

        [Test]
        public void UzaktakiDusmanDahaKabaLodAlir()
        {
            Assert.AreEqual(0, VatKurallari.Lod(0.5f, 1f, 4));
            int yakin = VatKurallari.Lod(0.1f, 1f, 4), uzak = VatKurallari.Lod(0.02f, 1f, 4);
            Assert.Greater(uzak, yakin);
            Assert.LessOrEqual(VatKurallari.Lod(0.0001f, 1f, 4), 3, "en kaba LOD'u aşmaz");
            Assert.AreEqual(0, VatKurallari.Lod(0.0001f, 1f, 1), "LOD yoksa hep 0");
            Assert.GreaterOrEqual(VatKurallari.Lod(0.1f, 3f, 4), VatKurallari.Lod(0.1f, 1f, 4), "düşük kalite LOD'a daha erken geçer");
        }
    }
}
