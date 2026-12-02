using System;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Takılan mob: 3 sn boyunca 1,2 m'den az ilerleyen, ekran dışındaki mob, yolu kısaltan yakın ve yürünebilir
    /// bir noktaya alınır (saf kurallar, test edilebilir).
    /// </summary>
    public static class TakilmaKurallari
    {
        public const float Sure = 3f;
        /// <summary>Bu pencerede bu kadar yer değiştiren mob takılmış sayılmaz.</summary>
        public const float Esik = 1.2f;
        /// <summary>Oyuncuya bundan yakın mob sayılmaz (menzilli moblar durarak saldırır, okçu 13 m).</summary>
        public const float MinUzaklik = 16f;
        /// <summary>Yeni yer, mobun çevresinde bu aralıkta aranır.</summary>
        public const float AramaMin = 3f, AramaMax = 10f;
        public const int Aday = 16;
        /// <summary>Yeni yerde kalan yol en az bu kadar kısalmalı.</summary>
        public const float Kazanc = 3f;

        /// <summary>Sayacı ilerletir; mob takıldıysa true döner (çapa ve sayaç sıfırlanır).</summary>
        public static bool Say(ref Vector3 capa, ref float sure, Vector3 p, float dt, float oyuncuyaUzaklik)
        {
            float dx = p.x - capa.x, dz = p.z - capa.z;
            if (oyuncuyaUzaklik < MinUzaklik || dx * dx + dz * dz > Esik * Esik)
            {
                capa = p;
                sure = 0f;
                return false;
            }
            sure += dt;
            if (sure < Sure) return false;
            capa = p;
            sure = 0f;
            return true;
        }

        /// <summary>
        /// Mobun çevresindeki halkada aday noktalar dener; yürünebilir (engel dışı, yol alanına bağlı), kalan yolu en az
        /// <see cref="Kazanc"/> kısaltan ve ekranda görünmeyen ilk uygun noktalar arasından yolu en kısa olanı seçer.
        /// </summary>
        /// <param name="yol">Noktadan oyuncuya kalan yürüme yolu; ulaşılamıyorsa false.</param>
        /// <param name="uygun">Engel dışı ve ekran dışı mı.</param>
        public static bool YeniYer(Vector3 p, float simdikiYol, Func<Vector3, (bool ok, float yol)> yol, Func<Vector3, bool> uygun, float aci0, out Vector3 sonuc)
        {
            sonuc = p;
            float enIyi = simdikiYol - Kazanc;
            bool bulundu = false;
            for (int i = 0; i < Aday; i++)
            {
                float a = aci0 + i * (Mathf.PI * 2f / Aday) * 7f;   // 7 asal: halkayı karışık sırayla tarar
                float r = Mathf.Lerp(AramaMin, AramaMax, (i % 4 + 0.5f) / 4f);
                var q = new Vector3(p.x + Mathf.Cos(a) * r, p.y, p.z + Mathf.Sin(a) * r);
                if (!uygun(q)) continue;
                var (ok, y) = yol(q);
                if (!ok || y >= enIyi) continue;
                enIyi = y;
                sonuc = q;
                bulundu = true;
            }
            return bulundu;
        }
    }
}
