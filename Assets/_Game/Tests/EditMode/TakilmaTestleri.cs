using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    public class TakilmaTestleri
    {
        static bool Sur(Vector3 hareket, float uzaklik, float saniye)
        {
            var capa = Vector3.zero; float sure = 0f; var p = Vector3.zero;
            for (float t = 0f; t < saniye; t += 0.1f)
            {
                p += hareket * 0.1f;
                if (TakilmaKurallari.Say(ref capa, ref sure, p, 0.1f, uzaklik)) return true;
            }
            return false;
        }

        [Test]
        public void UcSaniyeKipirdamayanTakilir() => Assert.IsTrue(Sur(Vector3.zero, 30f, 3.3f));

        [Test]
        public void IkiSaniyeYetmez() => Assert.IsFalse(Sur(Vector3.zero, 30f, 2.5f));

        [Test]
        public void YurueyenTakilmaz() => Assert.IsFalse(Sur(new Vector3(1f, 0f, 0f), 30f, 10f));

        [Test]
        public void YakindakiMenzilliTakilmaz() => Assert.IsFalse(Sur(Vector3.zero, 11f, 10f));

        [Test]
        public void YerindeSaySayarakTitremeTakilir()
        {
            // Duvara yüklenip ileri geri titreyen mob: yer değiştirme eşiği aşılmaz
            var capa = Vector3.zero; float sure = 0f; bool takildi = false;
            for (int i = 0; i < 40 && !takildi; i++)
                takildi = TakilmaKurallari.Say(ref capa, ref sure, new Vector3((i & 1) * 0.6f, 0f, 0f), 0.1f, 40f);
            Assert.IsTrue(takildi);
        }

        [Test]
        public void YeniYerYoluKisaltaniSecer()
        {
            // Oyuncu +x yönünde; yol = oyuncuya düz uzaklık. Yalnız z < 0 yarısı uygun.
            var p = new Vector3(0f, 0f, 0f);
            var oyuncu = new Vector3(40f, 0f, 0f);
            bool ok = TakilmaKurallari.YeniYer(p, 40f, q => (true, Vector3.Distance(q, oyuncu)), q => q.z < 0f, 0.3f, out var yeni);
            Assert.IsTrue(ok);
            Assert.Less(yeni.z, 0f);
            Assert.Less(Vector3.Distance(yeni, oyuncu), 40f - TakilmaKurallari.Kazanc);
            Assert.That(Vector3.Distance(yeni, p), Is.InRange(TakilmaKurallari.AramaMin - 0.01f, TakilmaKurallari.AramaMax + 0.01f));
        }

        [Test]
        public void UygunYerYoksaYerindeKalir()
        {
            var p = new Vector3(5f, 1f, 5f);
            Assert.IsFalse(TakilmaKurallari.YeniYer(p, 40f, q => (true, 10f), q => false, 0f, out var yeni));
            Assert.AreEqual(p, yeni);
            Assert.IsFalse(TakilmaKurallari.YeniYer(p, 40f, q => (false, 0f), q => true, 0f, out _));
        }
    }
}
