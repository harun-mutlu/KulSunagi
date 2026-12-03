using UnityEngine;

namespace KulSunagi
{
    public enum MagmaAttack { Vurus, Halka, Yagmur }

    /// <summary>Magma Devi: yer vuruşu (lav birikintisi bırakır), ateş halkası ve kor yağmuru sırayla döner. Zayıf hali (ara boss) halkasız.</summary>
    public static class MagmaDeviKurallari
    {
        static readonly MagmaAttack[] Tam = { MagmaAttack.Vurus, MagmaAttack.Halka, MagmaAttack.Yagmur };
        static readonly MagmaAttack[] Zayif = { MagmaAttack.Vurus, MagmaAttack.Yagmur };

        public static MagmaAttack Next(int counter, bool mini)
        {
            var s = mini ? Zayif : Tam;
            return s[((counter % s.Length) + s.Length) % s.Length];
        }

        public const float BaseCooldown = 4.5f, EnragedCooldownMul = 0.7f;
        public static float Cooldown(bool enraged) => enraged ? BaseCooldown * EnragedCooldownMul : BaseCooldown;
        public static bool Enraged(float hp, float maxHp) => hp < maxHp * 0.5f;

        // Yer vuruşu: uyarı halkası SlamWarn boyunca görünür; animasyon vuruş karesi sona denk gelecek şekilde başlar.
        public const float SlamRange = 7f, SlamRadius = 5.5f, SlamWindup = 1.0f, SlamDamageMul = 1.3f;
        /// <summary>Uyarı halkasının toplam süresi: yaklaşırken 0,6 sn önce belirir, sonra ~1 sn doğrulma.</summary>
        public const float SlamWarn = SlamWindup + 0.6f;
        /// <summary>Vurus klibinde ellerin yere değdiği an (sn).</summary>
        public const float SlamAnimHit = 0.9f;

        // Ateş halkası: kollar açılınca dışa büyüyen şok dalgası (zıplayarak/atılarak geçilir)
        public const float RingWindup = 0.6f, RingDamageMul = 1.0f, RingStart = 2.5f;

        // Kor yağmuru
        public const int RainCount = 8;
        public const float RainSpreadMul = 1.5f, RainWaveGap = 1.4f, RainDamageMul = 0.8f, RainRadius = 2.4f;
        public static int RainWaves(bool enraged) => enraged ? 2 : 1;
        /// <summary>k'inci patlamanın yeri: ilki oyuncunun üstünde, gerisi çevresinde halka (KorYagmuru düzeni, daha geniş).</summary>
        public static Vector3 RainPoint(Vector3 player, int k, float angle) =>
            player + EnemyRules.KorYagmuru.Offset(k, angle, RainCount) * RainSpreadMul;

        // Lav birikintisi
        public const float PoolLife = 8f, PoolRadius = 2.6f, PoolTick = 0.5f, PoolTickDamageMul = 0.2f;
        public const int MaxPools = 3;
    }
}
