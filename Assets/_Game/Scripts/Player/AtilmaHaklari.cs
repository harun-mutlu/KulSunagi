using System;

namespace KulSunagi
{
    /// <summary>
    /// Atılma hakları: koşuya 1 hakla başlanır, sunaktan gelen kutsamalarla en fazla 3 olur.
    /// Harcanan haklar sırayla, arka planda dolar; diğer hakları kullanmak dolumu beklemez.
    /// </summary>
    public sealed class AtilmaHaklari
    {
        public const int Baslangic = 1, EnFazla = 3;
        /// <summary>Bir hakkın dolma süresi (sn).</summary>
        public const float DolumSuresi = 3f;

        /// <summary>Sahip olunan hak sayısı (dolu + dolmakta olan).</summary>
        public int EnCok { get; private set; } = Baslangic;
        /// <summary>Şu an kullanılabilir hak.</summary>
        public int Hak { get; private set; } = Baslangic;
        public bool HakEklenebilir => EnCok < EnFazla;

        float dolan, sonCarpan = 1f;

        /// <summary>Sıradaki hakkın dolmasına kalan süre; hak varsa 0.</summary>
        public float SonrakiHazir => Hak > 0 || Hak >= EnCok ? 0f : Math.Max(0f, DolumSuresi * sonCarpan - dolan);
        /// <summary>Dolmakta olan hakkın oranı (0-1); hepsi doluysa 1.</summary>
        public float DolumOrani => Hak >= EnCok ? 1f : Math.Min(1f, dolan / (DolumSuresi * sonCarpan));

        public void Sifirla() { EnCok = Hak = Baslangic; dolan = 0f; sonCarpan = 1f; }

        public bool Kullan()
        {
            if (Hak <= 0) return false;
            Hak--;
            return true;
        }

        /// <param name="carpan">Dolum süresi çarpanı (Duman Bombası kısaltır).</param>
        public void Tik(float dt, float carpan = 1f)
        {
            sonCarpan = Math.Max(0.05f, carpan);
            if (Hak >= EnCok) { dolan = 0f; return; }
            dolan += dt;
            float sure = DolumSuresi * sonCarpan;
            while (dolan >= sure && Hak < EnCok)
            {
                dolan -= sure;
                Hak++;
            }
            if (Hak >= EnCok) dolan = 0f;
        }

        /// <summary>Sunak kutsaması: +1 hak (dolu gelir), en fazla <see cref="EnFazla"/>.</summary>
        public void HakEkle()
        {
            if (!HakEklenebilir) return;
            EnCok++;
            Hak++;
        }
    }
}
