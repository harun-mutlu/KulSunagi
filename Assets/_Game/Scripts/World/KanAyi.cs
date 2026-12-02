using System;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Kan Ayı kuralları: arada bir gök kızarır; düşmanlar daha sık gelir ama iki kat tecrübe bırakır.</summary>
    public static class KanAyiRules
    {
        /// <summary>İlk Kan Ayı'nın zamanı ve sonrakiler arası süre (sn).</summary>
        public const float FirstAt = 240f, Interval = 300f;
        /// <summary>Başlamadan 30 sn önce bildirim, 60 sn sürer.</summary>
        public const float Warning = 30f, Duration = 60f;
        public const float SpawnMul = 1.8f;
        public const int XpMul = 2;
        /// <summary>Renk geçişinin (kararma / açılma) süresi.</summary>
        public const float Fade = 2.5f;
        public static readonly Color Tint = new Color(1f, 0.74f, 0.7f);

        /// <summary>Başlangıçtan bu yana geçen süreye göre görsel yoğunluk (0-1): yavaşça kızarır, sonda açılır.</summary>
        public static float Intensity(float age)
        {
            if (age < 0f || age > Duration) return 0f;
            return Mathf.Clamp01(Mathf.Min(age / Fade, (Duration - age) / Fade));
        }

        public static int Xp(int baseXp, bool active) => active ? baseXp * XpMul : baseXp;
    }

    /// <summary>Kan Ayı olayı. EnemyManager normal doğum dönemindeyken her kare ilerletir.</summary>
    public static class KanAyi
    {
        public static event Action Warned;
        public static event Action Started;
        public static event Action Ended;

        static float next = KanAyiRules.FirstAt;
        static float age = -1f;
        static bool warned;

        /// <summary>Bu koşuda sonuna kadar süren Kan Ayı sayısı.</summary>
        public static int Completed { get; private set; }
        public static bool Active => age >= 0f;
        public static float Left => Active ? KanAyiRules.Duration - age : 0f;
        /// <summary>Kalan sürenin oranı (1 → 0); HUD'daki güneş halkası.</summary>
        public static float LeftFraction => Active ? Mathf.Clamp01(Left / KanAyiRules.Duration) : 0f;
        public static float Intensity => Active ? KanAyiRules.Intensity(age) : 0f;
        public static float SpawnMul => Active ? KanAyiRules.SpawnMul : 1f;
        public static string Debug => Active ? $"kan ayı {age:0.0}/{KanAyiRules.Duration:0} sn" : $"kan ayı yok, sıradaki {next:0} sn";

        public static void Reset()
        {
            next = KanAyiRules.FirstAt;
            age = -1f;
            warned = false;
            Completed = 0;
        }

        /// <summary>Sıradaki Kan Ayı'nı öne çeker (Kan Taşı); uyarı süresinden yakına çekmez.</summary>
        public static void Hasten(float now, float seconds)
        {
            if (Active) return;
            next = Mathf.Max(now + KanAyiRules.Warning + 0.5f, next - seconds);
        }
        public static float NextAt => next;

        /// <summary>Test için: birkaç saniye sonra başlasın.</summary>
        public static void Soon(float now) { if (!Active) { next = now + KanAyiRules.Warning; warned = false; } }

        /// <summary>normal: düşmanların olağan aktığı dönem mi (boss/elit döneminde başlamaz, sürüyorsa biter).</summary>
        public static void Tick(float now, float dt, bool normal)
        {
            if (Active)
            {
                age += dt;
                if (age > KanAyiRules.Duration) { Completed++; End(now); }
                else if (!normal) End(now);
                return;
            }
            // Boss/elit dönemi: uyarı verilmişse de ertelenir, sonra yeniden uyarılır
            if (!normal) { if (now >= next - KanAyiRules.Warning) { next = now + KanAyiRules.Interval * 0.5f; warned = false; } return; }
            if (!warned && now >= next - KanAyiRules.Warning) { warned = true; Warned?.Invoke(); }
            if (now >= next)
            {
                age = 0f;
                FollowCamera.Shake(0.15f);
                GameAudio.Play("boss_slam", 0.45f, 0.05f, 0.1f, 0.6f);
                Started?.Invoke();
            }
        }

        static void End(float now)
        {
            age = -1f;
            warned = false;
            next = now + KanAyiRules.Interval;
            Ended?.Invoke();
        }
    }
}
