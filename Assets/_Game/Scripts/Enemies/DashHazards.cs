using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Atılmayla (Shift) geçilen boss saldırıları. Üstünden zıplanmaz; atılırken dokunulmazsın, içinden geçersin.
    /// Kemik Çemberi: oyuncunun çevresinde belirip merkeze daralan kemik halkası (Kemik Lordu).
    /// Ateş Duvarı: alanı baştan başa süpüren geniş alev hattı (Kül Ejderhası).
    /// </summary>
    public static class DashHazardRules
    {
        // ---- Kemik Çemberi ----
        public const float RingStart = 8f;
        /// <summary>Daralma hızı (m/sn). Merkezde beklersen ~2.4 sn sonra sana ulaşır.</summary>
        public const float RingSpeed = 3.4f;
        public const float RingBand = 0.8f;
        /// <summary>Halka belirdikten sonra daralmaya başlamadan önceki uyarı süresi.</summary>
        public const float RingWindup = 0.7f;
        public const float RingDamage = 24f;
        public const float RingCooldown = 11f;
        public const float RingCastRange = 15f;

        public static float RingRadius(float age) => Mathf.Max(0f, RingStart - RingSpeed * Mathf.Max(0f, age - RingWindup));
        public static bool RingDone(float age) => RingRadius(age) <= 0f;

        /// <summary>Atılma başladıktan sonra bu süre boyunca tehlikeler içinden geçersin (atılma 0.18 sn + biraz tolerans).</summary>
        public const float DodgeWindow = 0.34f;

        /// <summary>Bu kare halkanın orta çizgisi (prevR → nowR, daralan) oyuncunun üstünden geçti mi?</summary>
        public static bool RingHits(float dist, float prevR, float nowR, bool dodging) =>
            !dodging && prevR > nowR && dist <= prevR && dist >= nowR;

        // ---- Ateş Duvarı ----
        /// <summary>Duvarın yarı genişliği: yana kaçarak kurtulmak pratikte mümkün değil.</summary>
        public const float WallHalfWidth = 14f;
        public const float WallSpeed = 9f;
        public const float WallBand = 1f;
        public const float WallWindup = 0.9f;
        /// <summary>Duvar bossun bu kadar gerisinden çıkar, bu kadar ilerleyince söner.</summary>
        public const float WallStartBack = 2f, WallTravel = 30f;
        public const float WallDamage = 26f;

        public static float WallOffset(float age) => -WallStartBack + WallSpeed * Mathf.Max(0f, age - WallWindup);
        public static bool WallDone(float age) => WallOffset(age) > WallTravel;

        /// <summary>along: oyuncunun duvar yönündeki konumu, lateral: yana uzaklığı. prev → now duvarın bu kareki ilerleyişi.</summary>
        public static bool WallHits(float along, float lateral, float prev, float now, bool dodging) =>
            !dodging && now > prev && Mathf.Abs(lateral) <= WallHalfWidth && along >= prev && along <= now;
    }

    /// <summary>Etkin atılma tehlikeleri: BossDirector günceller ve çizer, Oto Oyuncu atılmak için okur.</summary>
    public static class DashHazards
    {
        public sealed class Ring
        {
            public Vector3 center;
            public float age, damage;
            public bool hit;
            public float Radius => DashHazardRules.RingRadius(age);
        }

        public sealed class Wall
        {
            public Vector3 origin, dir;
            public float age, damage;
            public bool hit;
            public float Offset => DashHazardRules.WallOffset(age);
            public Vector3 Side => Vector3.Cross(Vector3.up, dir);
            /// <summary>Noktanın duvar eksenindeki (ileri, yan) konumu.</summary>
            public Vector2 Local(Vector3 p)
            {
                var d = p - origin;
                d.y = 0f;
                return new Vector2(Vector3.Dot(d, dir), Vector3.Dot(d, Side));
            }
        }

        public static readonly List<Ring> Rings = new List<Ring>();
        public static readonly List<Wall> Walls = new List<Wall>();

        public static void SpawnRing(Vector3 center, float damage)
        {
            center.y = 0f;
            Rings.Add(new Ring { center = center, damage = damage });
        }

        public static void SpawnWall(Vector3 origin, Vector3 dir, float damage)
        {
            origin.y = 0f;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
            Walls.Add(new Wall { origin = origin, dir = dir.normalized, damage = damage });
        }

        public static void Clear() { Rings.Clear(); Walls.Clear(); }
    }
}
