using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    public class KameraTestleri
    {
        [Test]
        public void YatayDonusSinirsiz()
        {
            // Tam tur atınca aynı açıya döner, açı sayısı şişmez
            Assert.AreEqual(10f, KameraKurallari.Yaw(350f, 20f), 1e-4f);
            Assert.AreEqual(350f, KameraKurallari.Yaw(10f, -20f), 1e-4f);
        }

        [Test]
        public void DikeyAciSinirli()
        {
            Assert.AreEqual(KameraKurallari.MinPitch, KameraKurallari.Pitch(20f, -50f), 1e-4f);
            Assert.AreEqual(KameraKurallari.MaxPitch, KameraKurallari.Pitch(70f, 50f), 1e-4f);
            Assert.AreEqual(55f, KameraKurallari.Pitch(48f, 7f), 1e-4f);
            Assert.Greater(KameraKurallari.MinPitch, 5f, "yerin altından bakmaz");
            Assert.Less(KameraKurallari.MaxPitch, 90f, "tam tepeden bakınca yön kaybolur");
        }

        [Test]
        public void TekerlekYakinlastirir()
        {
            float d = 18f;
            float yakin = KameraKurallari.Zoom(d, 1f);
            float uzak = KameraKurallari.Zoom(d, -1f);
            Assert.Less(yakin, d, "ileri tekerlek yaklaştırır");
            Assert.Greater(uzak, d);
            Assert.AreEqual(d, KameraKurallari.Zoom(d, 0f), 1e-4f);
            // Windows'ta bir tık 120 gelir: yine tek adım sayılır
            Assert.AreEqual(yakin, KameraKurallari.Zoom(d, 120f), 1e-4f);
        }

        [Test]
        public void YakinlastirmaSinirli()
        {
            float d = 18f;
            for (int i = 0; i < 100; i++) d = KameraKurallari.Zoom(d, 1f);
            Assert.AreEqual(KameraKurallari.MinDistance, d, 1e-4f);
            for (int i = 0; i < 100; i++) d = KameraKurallari.Zoom(d, -1f);
            Assert.AreEqual(KameraKurallari.MaxDistance, d, 1e-4f);
        }

        [Test]
        public void TepeKamerayiOneCeker()
        {
            var pivot = new Vector3(0f, 1f, 0f);
            var back = new Vector3(0f, 0.5f, -1f).normalized;
            // Düz zemin: tam mesafe
            Assert.AreEqual(20f, KameraKurallari.ClearDistance((x, z) => 0f, pivot, back, 20f), 1e-3f);
            // 6. metreden sonra 30 m yüksek duvar: kamera duvarın önünde kalır
            float d = KameraKurallari.ClearDistance((x, z) => z < -6f ? 30f : 0f, pivot, back, 20f);
            Assert.Less(d, 7.5f);
            Assert.GreaterOrEqual(d, KameraKurallari.MinClear);
        }

        [Test]
        public void KameraSinirOrmaninaGirmez()
        {
            // Oyuncu sınırın 2 m içinde, kamera alçaktan dışarı doğru: sınır kayalıklarının/ağaçlarının arasına girmemeli
            float R = 150f;
            var pivot = new Vector3(0f, 1f, R - 2f);
            var back = new Vector3(0f, 0.1f, 1f).normalized;
            float d = KameraKurallari.ClearDistance((x, z) => 0f, pivot, back, 30f, R);
            var cam = pivot + back * d;
            Assert.LessOrEqual(new Vector2(cam.x, cam.z).magnitude, R + KameraKurallari.BoundaryMargin + 0.6f);
            // Yüksekten (ağaçların üstünden) bakıyorsa dışarı çıkabilir
            var high = new Vector3(0f, 0.97f, 0.26f).normalized; // ~75° eğim
            Assert.AreEqual(30f, KameraKurallari.ClearDistance((x, z) => 0f, pivot, high, 30f, R), 1e-3f);
            // Arenanın ortasında sınır hiç devreye girmez
            Assert.AreEqual(30f, KameraKurallari.ClearDistance((x, z) => 0f, new Vector3(0f, 1f, 0f), back, 30f, R), 1e-3f);
        }

        [Test]
        public void UzaklasincaOyuncuNetKalir()
        {
            // Alan derinliği odağı kameranın gerçek uzaklığını izler: en uzakta da oyuncu bulanık bölgenin önünde
            foreach (float d in new[] { KameraKurallari.MinDistance, KameraKurallari.DefaultDistance, KameraKurallari.MaxDistance })
            {
                var (start, end) = KameraKurallari.DofRange(d);
                Assert.Greater(start, d + 3f, $"{d} m'de oyuncu net");
                Assert.Greater(end, start);
            }
        }

        [Test]
        public void DonusYumusakVeKisaYoldan()
        {
            // 350° → 10°: 340° geri değil, 20° ileri döner
            float a = KameraKurallari.DampAngle(350f, 10f, 20f, 0.016f);
            Assert.That(Mathf.DeltaAngle(350f, a), Is.InRange(0.01f, 20f));
            // Yeterince zaman geçince hedefe oturur, aşmaz
            float x = 0f;
            for (int i = 0; i < 120; i++) x = KameraKurallari.Damp(x, 30f, 20f, 0.016f);
            Assert.AreEqual(30f, x, 0.01f);
            Assert.LessOrEqual(x, 30f);
        }

        [Test]
        public void EngelAnindaCekerYavasBirakir()
        {
            // Engel çıkınca gecikmesiz öne gelir (yerin içine girmez)
            Assert.AreEqual(5f, KameraKurallari.ClearSmooth(20f, 5f, 0.016f), 1e-4f);
            // Engel kalkınca bir karede geri fırlamaz
            float back = KameraKurallari.ClearSmooth(5f, 20f, 0.016f);
            Assert.Greater(back, 5f);
            Assert.Less(back, 7f);
        }

        [Test]
        public void EngelMesafesiHassas()
        {
            // 6. metredeki duvar: kamera duvarın yarım metre önünde kalır, 0.5 m'lik basamaklarla sıçramaz
            var pivot = new Vector3(0f, 1f, 0f);
            var back = new Vector3(0f, 0f, -1f);
            float d = KameraKurallari.ClearDistance((x, z) => z < -6f ? 30f : 0f, pivot, back, 20f);
            Assert.AreEqual(6f, d, 0.1f);
        }

        [Test]
        public void ImlecYalnizMenuVeKartlardaGorunur()
        {
            // basladi, bitti, duraklama, kartlar, dirilme
            Assert.IsTrue(KameraKurallari.ImlecSerbest(false, false, false, false, false), "ana menü");
            Assert.IsFalse(KameraKurallari.ImlecSerbest(true, false, false, false, false), "oynanış");
            Assert.IsTrue(KameraKurallari.ImlecSerbest(true, false, false, true, false), "kart seçimi");
            Assert.IsTrue(KameraKurallari.ImlecSerbest(true, false, true, false, false), "duraklama menüsü");
            Assert.IsTrue(KameraKurallari.ImlecSerbest(true, true, false, false, false), "oyun sonu");
            Assert.IsTrue(KameraKurallari.ImlecSerbest(true, false, false, false, true), "dirilme");
        }

        [Test]
        public void GiristeKameraGirdisiKapali()
        {
            Assert.IsFalse(KameraKurallari.GirdiAcik(true), "giriş animasyonu (3-2-1)");
            Assert.IsTrue(KameraKurallari.GirdiAcik(false), "oynanış");
        }

        [Test]
        public void VarsayilanlarSinirlarIcinde()

        {
            Assert.That(KameraKurallari.DefaultPitch, Is.InRange(KameraKurallari.MinPitch, KameraKurallari.MaxPitch));
            Assert.That(KameraKurallari.DefaultDistance, Is.InRange(KameraKurallari.MinDistance, KameraKurallari.MaxDistance));
        }
    }
}
