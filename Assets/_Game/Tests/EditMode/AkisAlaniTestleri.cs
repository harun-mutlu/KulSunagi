using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    /// <summary>Mobların yol bulması: uçurumu dolanıp rampadan çıkar, aşağı atlayabilir.</summary>
    public class AkisAlaniTestleri
    {
        // 20×20 m'lik 10 m yüksek düzlük, dört yanı 1 m'de inen uçurum; doğu yanında 20 m'lik rampa (|z| ≤ 3, kenarı 1 m'de iner).
        // Gerçek arazi gibi kesintisiz (heightmap'te dikey basamak yok).
        static float H(float x, float z)
        {
            float plato = 10f * Mathf.Clamp01(11f - Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)));
            float rampa = x >= 10f && x <= 30f ? 10f * (1f - (x - 10f) / 20f) * Mathf.Clamp01(4f - Mathf.Abs(z)) : 0f;
            return Mathf.Max(plato, rampa);
        }

        static AkisAlani Alan() => new AkisAlani(H, 40f, 1f, 0.78f, 39f);

        /// <summary>
        /// Alanı oyundaki gibi izleyerek küçük adımlarla yürür: uçurum yüzü (eğim &gt; sınır) duvardır, eksen boyunca kayılır;
        /// engel varsa içinden dışarı itilir. Her adımda yükselme sınırını aşmadığını denetler.
        /// </summary>
        internal static (Vector2 son, float enDoguX, float enBuyukYukselme) Yuru(AkisAlani a, Vector2 bas, Vector2 hedef,
            System.Func<float, float, float> h = null, Vector3[] engeller = null, int azamiAdim = 3000)
        {
            h = h ?? H;
            const float adim = 0.1f, mobR = 0.5f;
            var p = bas; float enX = p.x, enYuk = 0f;
            for (int i = 0; i < azamiAdim; i++)
            {
                Vector2 yon;
                if (a.Yon(new Vector3(p.x, h(p.x, p.y), p.y), out var y, out _)) yon = y;
                else yon = (hedef - p).normalized;
                // Oyundaki hareket kuralı (yavaşlama yürüyüşte yok sayılır: yalnız duvar ve kayma)
                var m = Tirmanma.Adim(h, new Vector3(p.x, h(p.x, p.y), p.y), yon.x * adim, yon.y * adim, adim / 3f);
                var q = m.sqrMagnitude > 0f ? p + m.normalized * adim : p;
                if (engeller != null)
                    foreach (var g in engeller)
                    {
                        var c = new Vector2(g.x, g.y); float r = g.z + mobR;
                        var o = q - c;
                        if (o.magnitude < r) q = c + (o.sqrMagnitude > 1e-6f ? o.normalized : Vector2.up) * r;
                    }
                enYuk = Mathf.Max(enYuk, h(q.x, q.y) - h(p.x, p.y));
                p = q;
                enX = Mathf.Max(enX, p.x);
                if ((p - hedef).magnitude < 1f) break;
            }
            return (p, enX, enYuk);
        }

        [Test]
        public void KayaDuvarininUcundanDolanir()
        {
            // Düz zeminde x = 0'da 13 m'lik kaya duvarı (yan yana daireler); yol alanı engelleri bilmeli
            System.Func<float, float, float> duz = (x, z) => 0f;
            var duvar = new Vector3[9];
            for (int i = 0; i < duvar.Length; i++) duvar[i] = new Vector3(0f, -6f + i * 1.5f, 1f);
            var a = new AkisAlani(duz, 40f, 1f, 0.78f, 39f);
            Assert.IsTrue(a.EngelleriYaz(duvar, 0.6f));
            var hedef = new Vector2(10f, 0f);
            a.Guncelle(hedef, 200f);
            var (son, _, _) = Yuru(a, new Vector2(-10f, 0f), hedef, duz, duvar);
            Assert.Less((son - hedef).magnitude, 1.5f, $"duvarda takıldı: {son}");
        }

        [Test]
        public void UcurumYuzundenYolaDoner()
        {
            // Mob uçurum yüzünün ortasında (hücre merkezinde değil): yukarı duvar, aşağı inip rampayı bulmalı
            var a = Alan();
            var hedef = Vector2.zero;
            a.Guncelle(hedef, 200f);
            foreach (var bas in new[] { new Vector2(-10.6f, 0.37f), new Vector2(0.4f, -10.55f), new Vector2(-10.45f, 6.3f), new Vector2(5.3f, 10.6f) })
            {
                var (son, _, enYuk) = Yuru(a, bas, hedef);
                Assert.Less((son - hedef).magnitude, 1.5f, $"{bas} başlangıcından varamadı: {son}");
                Assert.LessOrEqual(enYuk, Tirmanma.IleriBakis * Tirmanma.TirmanmaSiniri + 1e-4f, "uçuruma tırmandı");
            }
        }

        [Test]
        public void UcurumuDolanipRampadanCikar()
        {
            var a = Alan();
            var hedef = new Vector2(0f, 0f);
            a.Guncelle(hedef, 200f);
            var (son, enX, enYuk) = Yuru(a, new Vector2(-25f, 0f), hedef);
            Assert.Less((son - hedef).magnitude, 1.5f, $"hedefe varamadı: {son}");
            Assert.Greater(enX, 12f, "rampaya gitmedi");
            Assert.LessOrEqual(enYuk, Tirmanma.IleriBakis * Tirmanma.TirmanmaSiniri + 1e-4f, "uçuruma tırmandı");
        }

        [Test]
        public void TepedenAsagiAtlar()
        {
            var a = Alan();
            var hedef = new Vector2(-25f, 0f);
            a.Guncelle(hedef, 200f);
            var (son, enX, _) = Yuru(a, new Vector2(0f, 0f), hedef);
            Assert.Less((son - hedef).magnitude, 1.5f, $"hedefe varamadı: {son}");
            Assert.Less(enX, 10f, "rampadan dolaştı; doğrudan atlamalıydı");
        }

        [Test]
        public void YolMesafesiDolasmayiGosterir()
        {
            var a = Alan();
            a.Guncelle(Vector2.zero, 200f);
            Assert.IsTrue(a.Yon(new Vector3(-12f, 0f, 0f), out _, out float yol));
            Assert.Greater(yol, 40f, "uçurum dibinden tepeye yol rampadan dolaşmalı");
        }

        [Test]
        public void ArkaPlanHesabiAyniSonucuVerir()
        {
            var a = Alan();
            a.Guncelle(new Vector2(-30f, 0f), 200f);
            Assert.IsTrue(a.Yon(new Vector3(0f, 0f, 0f), out var eskiYon, out float eskiYol));
            Assert.IsTrue(a.ArkaPlanda(Vector2.zero, 200f));
            Assert.IsFalse(a.ArkaPlanda(Vector2.zero, 200f), "biri sürerken ikincisi başlamaz");
            // bitene kadar eski alan okunur
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (!a.Topla())
            {
                Assert.IsTrue(a.Yon(new Vector3(0f, 0f, 0f), out _, out float y) && Mathf.Approximately(y, eskiYol));
                Assert.Less(sw.ElapsedMilliseconds, 3000, "arka plan hesabı bitmedi");
                System.Threading.Thread.Sleep(1);
            }
            var b = Alan();
            b.Guncelle(Vector2.zero, 200f);
            a.Yon(new Vector3(-12f, 0f, 0f), out _, out float ya);
            b.Yon(new Vector3(-12f, 0f, 0f), out _, out float yb);
            Assert.AreEqual(yb, ya, 1e-4f);
        }

        [Test]
        public void MenzilDisindaYonYok()
        {
            var a = Alan();
            a.Guncelle(new Vector2(-30f, 0f), 10f);
            Assert.IsFalse(a.Yon(new Vector3(20f, 0f, 20f), out _, out _));
        }
    }
}
