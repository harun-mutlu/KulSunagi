using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Yere vuruşun dışa yayılan şok dalgası: genişleyen ince bir halka. Yerdeysen çarpar, üstünden zıplarsan geçer.
    /// (Oyuncu geri bildirimi: zıplamanın bir anlamı olsun.)
    /// </summary>
    public static class ShockwaveRules
    {
        /// <summary>Halkanın genişleme hızı (m/sn).</summary>
        public const float Speed = 8f;
        public const float MaxRadius = 17f;
        /// <summary>Halkanın kalınlığı (m).</summary>
        public const float Band = 0.9f;
        /// <summary>Bu yüksekliğin üstündeysen dalga altından geçer.</summary>
        public const float JumpClear = 0.6f;
        /// <summary>Yere vuruş hasarına göre dalga hasarı.</summary>
        public const float DamageMul = 0.6f;

        public static float Radius(float start, float age) => start + Speed * age;

        /// <summary>Bu kare halka (prevR → nowR) oyuncunun üstünden geçti mi? Hızlandırılmış zamanda atlamasın diye aralık kontrolü.</summary>
        public static bool Hits(float dist, float prevR, float nowR, float height) =>
            height < JumpClear && dist >= prevR - Band * 0.5f && dist <= nowR + Band * 0.5f;
    }

    /// <summary>Etkin şok dalgaları: BossDirector günceller ve çizer, Oto Oyuncu zıplamak için okur.</summary>
    public static class Shockwaves
    {
        public sealed class Wave
        {
            public Vector3 center;
            public float start, age, damage;
            public bool hit;
            public float Radius => ShockwaveRules.Radius(start, age);
        }

        public static readonly List<Wave> Active = new List<Wave>();

        public static void Spawn(Vector3 center, float start, float damage)
        {
            center.y = 0f;
            Active.Add(new Wave { center = center, start = start, damage = damage });
        }

        public static void Clear() => Active.Clear();
    }
}
