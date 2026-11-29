using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    /// <summary>Gerçek haritada moblar her tepenin düzlüğüne, çevresinden yürüyerek (oyundaki duvar/kayma kuralıyla) varır.</summary>
    public class GercekHaritaYolTestleri
    {
        static AkisAlani alan;

        static AkisAlani Alan()
        {
            if (alan != null) return alan;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            alan = new AkisAlani(Zemin.Yukseklik, RunConfig.ArenaRadius, 1f, Tirmanma.YolEgimi, RunConfig.ArenaRadius - 1f, Tirmanma.TirmanmaSiniri);
            KurulumMs = sw.ElapsedMilliseconds;
            return alan;
        }

        static long KurulumMs;

        [Test]
        public void KurulumMakulSurede()
        {
            alan = null;
            Alan();
            Assert.Less(KurulumMs, 4000, "kurulum ms");
            Assert.Pass("kurulum " + KurulumMs + " ms");
        }

        [Test]
        public void UcurumDibindeGidipGelmez()
        {
            // Oyunda moblar tepe 3'ün batısında, uçurum dibindeki düzlükte (141, 63) iki yön arasında gidip gelip kalıyordu
            var a = Alan();
            var tp = Zemin.Tepeler[3];
            var hedef = new Vector2(tp.x, tp.z);
            a.Guncelle(hedef, 700f);
            float hedefY = Zemin.Yukseklik(tp.x, tp.z);
            foreach (var p in new[] { new Vector2(140.9f, 63f), new Vector2(140.6f, 62.9f), new Vector2(141f, 62.9f), new Vector2(140.8f, 63.3f), new Vector2(140.2f, 79.4f), new Vector2(140.1f, 78.8f), new Vector2(140.2f, 79.0f), new Vector2(140.2f, 78.4f), new Vector2(140.2f, 79.7f) })
            {
                var (son, _, _) = AkisAlaniTestleri.Yuru(a, p, hedef, Zemin.Yukseklik, null, 5000);
                Assert.IsTrue((son - hedef).magnitude < 3f || Mathf.Abs(Zemin.Yukseklik(son.x, son.y) - hedefY) < 2f, $"{p} başlangıcından varamadı: {son}");
            }
        }

        [Test]
        public void HerTepeyeCevresindenVarilir()
        {
            var a = Alan();
            var sb = new System.Text.StringBuilder();
            int deneme = 0, kalan = 0;
            for (int i = 0; i < Zemin.Tepeler.Length; i++)
            {
                var tp = Zemin.Tepeler[i];
                var hedef = new Vector2(tp.x, tp.z);
                a.Guncelle(hedef, 700f);
                float hedefY = Zemin.Yukseklik(tp.x, tp.z);
                for (int k = 0; k < 8; k++)
                {
                    float ang = k * Mathf.PI / 4f + 0.2f;
                    float r = tp.r * 1.2f + 25f;
                    var bas = hedef + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
                    if (bas.magnitude > RunConfig.ArenaRadius - 6f) continue;
                    if (!a.Yon(new Vector3(bas.x, 0f, bas.y), out _, out _)) continue;
                    deneme++;
                    var (son, _, _) = AkisAlaniTestleri.Yuru(a, bas, hedef, Zemin.Yukseklik, null, 5000);
                    float sonY = Zemin.Yukseklik(son.x, son.y);
                    if ((son - hedef).magnitude > 3f && Mathf.Abs(sonY - hedefY) > 2f)
                    {
                        kalan++;
                        a.Yon(new Vector3(son.x, 0f, son.y), out var yon, out float yol);
                        sb.Append($" | tepe {i} başlangıç ({bas.x:0},{bas.y:0}) → takıldı ({son.x:0.0},{son.y:0.0}) y {sonY:0.0}/{hedefY:0.0} yol {yol:0}");
                    }
                }
            }
            Assert.AreEqual(0, kalan, $"{deneme} denemeden {kalan} mob tepeye varamadı:" + sb);
        }
    }
}
