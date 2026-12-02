using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    /// <summary>Gerçek haritada moblar her platonun düzlüğüne, çevresinden yürüyerek (oyundaki duvar/kayma kuralıyla) varır.</summary>
    public class GercekHaritaYolTestleri
    {
        static AkisAlani alan;
        static long KurulumMs;

        static AkisAlani Alan()
        {
            if (alan != null) return alan;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            alan = new AkisAlani(Zemin.Yukseklik, RunConfig.ArenaRadius, 1f, Tirmanma.YolEgimi, RunConfig.ArenaRadius - 1f, Tirmanma.TirmanmaSiniri);
            KurulumMs = sw.ElapsedMilliseconds;
            return alan;
        }

        [Test]
        public void KurulumMakulSurede()
        {
            alan = null;
            Alan();
            Assert.Less(KurulumMs, 8000, "kurulum ms");
            Assert.Pass("kurulum " + KurulumMs + " ms");
        }

        [Test]
        public void HerPlatoyaCevresindenVarilir()
        {
            var a = Alan();
            var sb = new System.Text.StringBuilder();
            int deneme = 0, kalan = 0;
            foreach (var tp in Zemin.Harita.platolar)
            {
                var hedef = tp.Merkez;
                a.Guncelle(hedef, 900f);
                float hedefY = Zemin.Yukseklik(tp.x, tp.z);
                for (int k = 0; k < 8; k++)
                {
                    float ang = k * Mathf.PI / 4f + 0.2f;
                    var bas = hedef + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (tp.r * 1.2f + 25f);
                    if (bas.magnitude > RunConfig.ArenaRadius - 6f) continue;
                    if (!a.Yon(new Vector3(bas.x, 0f, bas.y), out _, out _)) continue;
                    deneme++;
                    var (son, _, _) = AkisAlaniTestleri.Yuru(a, bas, hedef, Zemin.Yukseklik, null, 8000);
                    float sonY = Zemin.Yukseklik(son.x, son.y);
                    if ((son - hedef).magnitude > 3f && Mathf.Abs(sonY - hedefY) > 2f)
                    {
                        kalan++;
                        sb.Append($" | {tp.ad} başlangıç ({bas.x:0},{bas.y:0}) → takıldı ({son.x:0.0},{son.y:0.0}) y {sonY:0.0}/{hedefY:0.0}");
                    }
                }
            }
            Assert.AreEqual(0, kalan, $"{deneme} denemeden {kalan} mob platoya varamadı:" + sb);
        }
    }
}
