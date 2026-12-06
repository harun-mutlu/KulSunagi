using System;

namespace KulSunagi
{
    /// <summary>Kıvılcım Oku'nun seviyeye göre değerleri.</summary>
    public static class SparkBoltStats
    {
        public const int MaxLevel = 6;
        public const float Speed = 22f;
        public const float Lifetime = 1.3f;
        public const float Range = 26f;

        public static float Cooldown(int level, float cooldownMul) => Math.Max(0.35f, 0.95f - 0.07f * level) * cooldownMul;
        public static int Count(int level) => 2 + level / 2; // 2026-12-03 denge: bir ok fazla
        public static float Damage(int level) => (9f + 4f * level) * 1.05f; // 2026-12-03 denge: ok sayısı arttı, hasar az
        public static int Pierce(int level) => level >= 4 ? 4 : 2; // 2026-12-03 denge: bir düşman fazla deler

        // Evrim ok sayısını artırır; parlaklık katlanıp gözü yormasın diye her ok biraz küçük ve sönük (Harun 2026-12-06)
        public static float Olcek(bool evrimli) => evrimli ? 1.15f : 1.4f;
        public static float IsikGucu(bool evrimli) => evrimli ? 1f : 2f;
        public static float Parlaklik(bool evrimli) => evrimli ? 0.55f : 1f;
    }
}
