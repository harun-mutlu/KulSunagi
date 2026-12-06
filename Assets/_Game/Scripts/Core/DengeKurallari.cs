using System;

namespace KulSunagi
{
    /// <summary>
    /// Geç oyun dengesi (Harun 2026-12-04: Normal'de 15. dakikadan sonra oyun kolaylaşıyordu, moblar yanaşamıyordu).
    /// Bosslar, ara bosslar ve elitler 2 kat dayanıklı; 10. dakikadan sonra düşman canı hızlanarak artar;
    /// 10. dakikadan sonra sıradan mobların bir kısmı yakına gelince atılır.
    /// </summary>
    public static class DengeKurallari
    {
        /// <summary>Boss, ara boss ve elit canı çarpanı.</summary>
        public const float SertCan = 2f;
        /// <summary>Büyük bossun ek can çarpanı. Ejderha almaz: x2 ile 20. dakikada 300 bin candı, tam güçte bile kesilemiyordu (Harun: 150 bin).</summary>
        public static float BossSertCan(BossKind k) => k == BossKind.KulEjderhasi ? 1f : SertCan;

        public const float GecBaslangic = 600f;
        /// <summary>10. dakikadan sonra ek can çarpanı: 15. dk ≈1,32, 20. dk ≈1,9.</summary>
        public static float GecCan(float t)
        {
            if (t <= GecBaslangic) return 1f;
            float k = (t - GecBaslangic) / 600f;
            return 1f + 0.9f * (float)Math.Pow(k, 1.5);
        }

        /// <summary>
        /// Seviye isteği (Harun 2026-12-06: eski x1,3 duvarı 41. seviyede tıkıyordu; 200 seviye, uçurumsuz, 100. seviye ~45 dk).
        /// Her seviye bir öncekinin (1 + g) katı + 3 ister; g = 0,5 / (1 + seviye/30)^2,45 yavaşça küçülür, böylece artış oranı hiç sıçramaz.
        /// </summary>
        public const int EgriUzunluk = 1000;
        static int[] istekler;

        /// <summary>Bu seviyeden sonrakine geçmek için gereken tecrübe (1. seviye 5 ister).</summary>
        public static int Istek(int level)
        {
            if (istekler == null)
            {
                var t = new int[EgriUzunluk + 1];
                double r = XpProgression.FirstRequirement;
                for (int l = 1; l <= EgriUzunluk; l++)
                {
                    t[l] = (int)Math.Min(int.MaxValue, Math.Round(r, MidpointRounding.AwayFromZero));
                    r = r * (1.0 + 0.5 / Math.Pow(1.0 + l / 30.0, 2.45)) + 3.0;
                }
                istekler = t;
            }
            return istekler[Math.Max(1, Math.Min(EgriUzunluk, level))];
        }

        // ---------- atılma ----------
        public const float AtilmaBaslangic = 600f, AtilmaMesafe = 9f, AtilmaSure = 0.55f, AtilmaBekleme = 4.5f, AtilmaHiz = 2.6f;

        /// <summary>Sıradan mobların dörtte biri (kimliğine göre sabit) atılabilir.</summary>
        public static bool Atilabilir(float t, bool eliteOrBoss, int id) => t >= AtilmaBaslangic && !eliteOrBoss && (id & 3) == 0;

        public static bool AtilmaBaslar(float d, float now, float hazir) => d <= AtilmaMesafe && d > 1.5f && now >= hazir;
    }
}
