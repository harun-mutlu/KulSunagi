using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KulSunagi
{
    /// <summary>Kül Öfkesi kuralları: öldürdükçe dolar, dolunca F ile çevreye büyük patlama.</summary>
    public static class KulOfkesiRules
    {
        public const float Radius = 11f;
        public const float Knockback = 14f;
        /// <summary>Patlama canının bu oranını doldurur.</summary>
        public const float HealFraction = 0.15f;
        /// <summary>Patlamadan sonra kısa dokunulmazlık (kalabalığın içinde kullanılır).</summary>
        public const float Invulnerable = 0.8f;

        /// <summary>
        /// Dolması için gereken puan. Öldürme hızı dakikayla hızla arttığından (bot: 1. dk ~3/sn, 5. dk ~26/sn,
        /// 10. dk ~50/sn) gereken puan da dakikada 250 artar; böylece her aşamada dolum ~50-70 saniye sürer.
        /// Sonsuz'da öldürme hızı düşman sınırına dayandığı için üst sınır var.
        /// </summary>
        public static float Need(float elapsed) => Mathf.Min(200f + 250f * (elapsed / 60f), MaxNeed);
        public const float MaxNeed = 4000f;


        public static float Gain(EnemyKind kind, bool champion)
        {
            if (champion) return 150f; // ara boss (Lav'da Magma Devi'nin zayıf hali de)
            if (EnemyRules.IsBoss(kind)) return 0f;
            return EnemyRules.IsElite(kind) ? 8f : 1f;
        }

        /// <summary>Hasar, o anki düşman canıyla ölçeklenir: sıradanları temizler, elitlerden büyük parça koparır.</summary>
        public static float Damage(float elapsed) => 55f * SpawnSchedule.HealthMultiplier(elapsed);
    }

    /// <summary>Kül Öfkesi: oyuncunun elle kullandığı tek güç.</summary>
    public sealed class KulOfkesi : MonoBehaviour
    {
        static readonly Color Ash = new Color(1f, 0.55f, 0.2f);
        static readonly Color AshHot = new Color(1f, 0.85f, 0.5f);

        public static KulOfkesi Instance { get; private set; }

        public float Meter { get; private set; }
        public int Uses { get; private set; }
        /// <summary>Oto Oyuncu: bu kare patlat.</summary>
        public bool BotTrigger;

        InputAction act;
        readonly List<Enemy> buffer = new List<Enemy>(256);

        public float Fraction
        {
            get
            {
                var run = RunManager.Instance;
                return ready ? 1f : run == null ? 0f : Mathf.Clamp01(Meter / KulOfkesiRules.Need(run.Elapsed));
            }
        }
        /// <summary>Bir kez dolunca dolu kalır (gereken puan zamanla arttığı için yeniden düşmesin).</summary>
        public bool Ready => ready;
        bool ready;

        void Awake()
        {
            Instance = this;
            act = Kontroller.Al(Eylem.KulOfkesi); // paylaşılır (Ayarlar → Kontroller)
        }
        void OnDestroy() { if (Instance == this) Instance = null; }


        /// <summary>Teşhis: çubuğu doldurur.</summary>
        public void DebugFill() => ready = true;

        public void OnKill(Enemy e)
        {
            var run = RunManager.Instance;
            if (run == null || ready) return;
            Meter += KulOfkesiRules.Gain(e.kind, e.champion) * run.Stats.RageGainMul;
            if (Meter >= KulOfkesiRules.Need(run.Elapsed)) ready = true;
        }

        void Update()
        {
            var run = RunManager.Instance;
            bool want = act.WasPressedThisFrame() || BotTrigger || (run != null && run.Stats.IsEvolved(PassiveId.OfkeAtesi));
            BotTrigger = false;
            if (!want || run == null || !run.Started || run.IsOver || run.IsChoosing || Time.timeScale <= 0f || !Ready) return;
            Unleash(run);
        }

        void Unleash(RunManager run)
        {
            Meter = 0f;
            ready = false;
            Uses++;
            var ayak = run.Player.transform.position;
            var center = ayak;
            center.y = 0f;
            var enemies = EnemyManager.Instance;
            float dmg = KulOfkesiRules.Damage(run.Elapsed);
            float radius = KulOfkesiRules.Radius * run.Stats.RageRadiusMul;
            if (enemies != null)
            {
                enemies.WithinAyniKat(ayak, radius, buffer);
                foreach (var e in buffer)
                {
                    if (e.index < 0) continue;
                    var away = e.transform.position - center;
                    away.y = 0f;
                    enemies.Damage(e, dmg, away.sqrMagnitude > 0.001f ? away.normalized * KulOfkesiRules.Knockback : Vector3.zero);
                }
            }
            if (EnemyProjectiles.Instance) EnemyProjectiles.Instance.Clear();
            run.PlayerHealth.Heal(run.PlayerHealth.Max * KulOfkesiRules.HealFraction);
            run.GrantInvulnerability(KulOfkesiRules.Invulnerable);

            var fx = Effects.Instance;
            if (fx)
            {
                fx.Ring(center + Vector3.up * 0.15f, radius, Ash, 0.6f, 0.6f);
                fx.Ring(center + Vector3.up * 0.12f, radius * 0.65f, AshHot, 0.45f, 0.4f);
                fx.SparkCircle(center + Vector3.up * 0.5f, radius * 0.8f, Ash, 70);
                fx.Burst(center + Vector3.up * 0.8f, new Color(0.35f, 0.3f, 0.28f), 40);
                fx.LightFlash(center + Vector3.up * 3f, Ash, 14f, radius * 2.5f, 0.6f);
                fx.Scorch(center, radius * 0.9f, new Color(0.1f, 0.09f, 0.085f, 0.7f), AshHot * 1.5f, 4f);
                fx.Smoke(center + Vector3.up * 0.5f, new Color(0.3f, 0.28f, 0.26f, 0.7f), 10, radius * 0.5f, radius * 0.6f);
            }
            FollowCamera.Shake(0.7f);
            GameAudio.Play("boss_slam", 1f, 0.05f, 0.3f, 0.9f);
            GameAudio.Play("shock", 0.8f, 0.05f, 0.2f, 0.7f);
        }
    }
}
