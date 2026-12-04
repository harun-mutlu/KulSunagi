using System;

namespace KulSunagi
{
    /// <summary>
    /// Geç oyun dengesi (Harun 2026-12-04: Normal'de 15. dakikadan sonra oyun kolaylaşıyordu, moblar yanaşamıyordu).
    /// Bosslar, ara bosslar ve elitler 2 kat dayanıklı; 10. dakikadan sonra düşman canı hızlanarak artar;
    /// 15. seviyeden sonra seviye daha çok tecrübe ister; 10. dakikadan sonra sıradan mobların bir kısmı yakına gelince atılır.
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

        public const int YavasSeviye = 15;
        /// <summary>Sonraki seviyenin isteği: 15. seviyeye kadar ×1,22+3, sonra ×1,3+6.</summary>
        public static int SonrakiIstek(int current, int level) => level < YavasSeviye
            ? (int)Math.Round(current * 1.22 + 3, MidpointRounding.AwayFromZero)
            : (int)Math.Round(current * 1.3 + 6, MidpointRounding.AwayFromZero);

        // ---------- atılma ----------
        public const float AtilmaBaslangic = 600f, AtilmaMesafe = 9f, AtilmaSure = 0.55f, AtilmaBekleme = 4.5f, AtilmaHiz = 2.6f;

        /// <summary>Sıradan mobların dörtte biri (kimliğine göre sabit) atılabilir.</summary>
        public static bool Atilabilir(float t, bool eliteOrBoss, int id) => t >= AtilmaBaslangic && !eliteOrBoss && (id & 3) == 0;

        public static bool AtilmaBaslar(float d, float now, float hazir) => d <= AtilmaMesafe && d > 1.5f && now >= hazir;
    }
}
