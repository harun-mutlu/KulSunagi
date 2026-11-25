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
        public static int Count(int level) => 1 + level / 2;
        public static float Damage(int level) => 9f + 4f * level;
        public static int Pierce(int level) => level >= 4 ? 3 : 1;
    }
}
