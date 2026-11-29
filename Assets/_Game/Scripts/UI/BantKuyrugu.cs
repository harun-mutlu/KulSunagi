using System.Collections.Generic;

namespace KulSunagi
{
    /// <summary>
    /// Ekran yazıları sırası: her yazı en az <see cref="EnAz"/> sn (ya da istenen süre) kalır, sonraki onun bitmesini bekler.
    /// Acil yazı (boss uyarısı) sıranın önüne geçer ama gösterileni kesmez.
    /// </summary>
    public sealed class BantKuyrugu<T> where T : class
    {
        /// <summary>Bir yazının okunması için en az süre (sn).</summary>
        public const float EnAz = 3f;
        /// <summary>Sırada en çok bu kadar yazı bekler; taşarsa en eski bekleyen düşer.</summary>
        public const int AzamiBekleyen = 4;

        readonly List<(T yazi, float sure)> sira = new List<(T, float)>();
        T simdiki;
        float kalan;

        /// <summary>Şu an gösterilen yazı (yoksa null).</summary>
        public T Simdiki => simdiki;
        public int Bekleyen => sira.Count;
        /// <summary>Son <see cref="Ilerlet"/> çağrısında yeni bir yazı başladı mı.</summary>
        public bool YeniBasladi { get; private set; }
        /// <summary>Gösterilen yazının bitmesine kalan süre (sn).</summary>
        public float Kalan => kalan;

        public void Ekle(T yazi, float sure, bool acil = false)
        {
            for (int i = 0; i < sira.Count; i++)
                if (Equals(sira[i].yazi, yazi)) return;
            var e = (yazi, System.Math.Max(EnAz, sure));
            if (acil) sira.Insert(0, e); else sira.Add(e);
            while (sira.Count > AzamiBekleyen) sira.RemoveAt(acil ? sira.Count - 1 : 0);
        }

        /// <summary>Zamanı ilerletir; gösterilecek yazıyı döner (yoksa null).</summary>
        public T Ilerlet(float dt)
        {
            YeniBasladi = false;
            if (simdiki != null)
            {
                kalan -= dt;
                if (kalan > 1e-4f) return simdiki;
                dt = -kalan;
                simdiki = null;
            }
            if (sira.Count == 0) return null;
            simdiki = sira[0].yazi;
            kalan = sira[0].sure - dt;
            sira.RemoveAt(0);
            YeniBasladi = true;
            return simdiki;
        }

        public void Temizle() { sira.Clear(); simdiki = null; kalan = 0f; }
    }
}
