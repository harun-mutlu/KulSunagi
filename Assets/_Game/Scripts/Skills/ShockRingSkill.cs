using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Şok Halkası: aralıklarla oyuncudan yayılan, yakındakileri savuran enerji dalgası.</summary>
    public sealed class ShockRingSkill : MonoBehaviour
    {
        static readonly Color Cyan = new Color(0.45f, 0.85f, 1f);

        readonly List<Enemy> targets = new List<Enemy>(64);
        float cooldown = 0.5f;
        int yenileme;

        void Update()
        {
            float dt = Time.deltaTime;
            var run = RunManager.Instance;
            var enemies = EnemyManager.Instance;
            if (dt <= 0f || run == null || enemies == null || run.IsOver) return;
            int level = run.LevelOf(SkillId.Halka);
            if (level == 0) return;

            cooldown -= dt;

            if (ZamanBukucu.Yeni(ref yenileme)) cooldown = Mathf.Min(cooldown, 0f);
            if (cooldown > 0f) return;
            cooldown = ShockStats.Cooldown(level, run.Stats.CooldownMul) * run.Stats.EvoCooldown(SkillId.Halka);

            var center = run.Player.transform.position;
            float radius = ShockStats.Radius(level, run.Stats.AreaMul);
            float damage = ShockStats.Damage(level) * RunManager.Instance.Stats.SkillDamageMul(SkillId.Halka);
            enemies.WithinAyniKat(center, radius, targets);
            foreach (var e in targets)
            {
                var d = e.transform.position - center;
                d.y = 0f;
                var dir = d.sqrMagnitude > 0.0001f ? d.normalized : Vector3.forward;
                enemies.Damage(e, damage, dir * ShockStats.Knockback, SkillId.Halka);
            }

            var fx = Effects.Instance;
            if (fx)
            {
                fx.Ring(center + Vector3.up * 0.12f, radius, Cyan, 0.45f, 0.6f);
                fx.Ring(center + Vector3.up * 0.1f, radius * 0.65f, Color.white, 0.28f, 0.3f);
                fx.SparkCircle(center + Vector3.up * 0.4f, radius * 0.9f, Cyan, 28);
                fx.LightFlash(center + Vector3.up * 1.5f, Cyan, 6f, radius * 1.6f, 0.3f);
                fx.Glow(center + Vector3.up * 0.8f, Cyan, radius * 1.1f, 0.25f);
            }
            FollowCamera.Shake(0.12f);
            GameAudio.Play("shock", 0.6f, 0.06f, 0.1f);
            run.Player.PlayCast();
        }
    }
}
