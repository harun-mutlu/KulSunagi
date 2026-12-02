using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Kül Kasırgası: düşmanlara doğru sürüklenen, yakındakileri içine çekip öğüten kül hortumları.</summary>
    public sealed class TornadoSkill : MonoBehaviour
    {
        const int Points = 28;
        const float Height = 3.4f;
        static readonly Color Ash = new Color(0.75f, 0.68f, 0.62f);
        static readonly Color Ember = new Color(1f, 0.5f, 0.18f);

        sealed class Twister
        {
            public LineRenderer line;
            public Vector3 pos, dir;
            public Enemy target;
            public float life, tick, spin, radius, damage;
        }

        readonly List<Twister> live = new List<Twister>();
        readonly Stack<Twister> pool = new Stack<Twister>();
        readonly List<Enemy> cand = new List<Enemy>(32);
        readonly List<Enemy> hits = new List<Enemy>(64);
        float cooldown = 1.5f;
        int yenileme;
        Transform root;

        void Awake() => root = new GameObject("KulKasirgalari").transform;

        void Update()
        {
            float dt = Time.deltaTime;
            var run = RunManager.Instance;
            var enemies = EnemyManager.Instance;
            if (run == null || enemies == null) return;

            for (int i = live.Count - 1; i >= 0; i--)
            {
                var t = live[i];
                t.life -= dt;
                if (t.life <= 0f || run.IsOver)
                {
                    t.line.enabled = false;
                    live.RemoveAt(i);
                    pool.Push(t);
                    continue;
                }
                if (dt > 0f) Move(t, enemies, dt);
                Draw(t, dt);
            }

            if (dt <= 0f || run.IsOver) return;
            int level = run.LevelOf(SkillId.Kasirga);
            if (level == 0) return;
            cooldown -= dt;
            if (ZamanBukucu.Yeni(ref yenileme)) cooldown = Mathf.Min(cooldown, 0f);
            if (cooldown > 0f) return;

            var s = run.Stats;
            var origin = run.Player.transform.position;
            int count = TornadoStats.Count(level) + s.EvoCount(SkillId.Kasirga);
            enemies.FindNearest(origin, Mathf.Max(6, count * 3), TornadoStats.Range, cand);
            if (cand.Count == 0) return;
            cooldown = TornadoStats.Cooldown(level, s.CooldownMul);
            float radius = TornadoStats.Radius(level, s.AreaMul);
            float damage = TornadoStats.Damage(level) * s.SkillDamageMul(SkillId.Kasirga);
            for (int i = 0; i < count; i++)
            {
                var t = pool.Count > 0 ? pool.Pop() : new Twister { line = Line() };
                t.target = cand[(i * 2) % cand.Count];
                t.pos = new Vector3(origin.x, 0f, origin.z);
                var to = t.target.transform.position - t.pos;
                to.y = 0f;
                float a = (i - (count - 1) * 0.5f) * 0.5f;
                t.dir = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f) * (to.sqrMagnitude > 0.01f ? to.normalized : Vector3.forward);
                t.life = TornadoStats.Duration;
                t.tick = 0f;
                t.spin = Random.value * 10f;
                t.radius = radius;
                t.damage = damage;
                t.line.enabled = true;
                live.Add(t);
            }
            GameAudio.Play("dash", 0.35f, 0.15f, 0.1f, 0.6f);
        }

        void Move(Twister t, EnemyManager enemies, float dt)
        {
            // Hedefine doğru yavaşça döner; hedef öldüyse en yakın düşmanı arar
            if (t.target == null || t.target.index < 0)
            {
                enemies.FindNearest(t.pos, 1, TornadoStats.Range, cand);
                t.target = cand.Count > 0 ? cand[0] : null;
            }
            if (t.target != null)
            {
                var to = t.target.transform.position - t.pos;
                to.y = 0f;
                if (to.sqrMagnitude > 0.04f) t.dir = Vector3.RotateTowards(t.dir, to.normalized, TornadoStats.TurnRate * dt, 0f);
            }
            t.pos = RunConfig.ClampToArena(t.pos + t.dir * TornadoStats.Speed * dt, 1f);

            // İçine çek
            enemies.Within(t.pos, t.radius * TornadoStats.PullRange, hits);
            foreach (var e in hits)
            {
                if (e.index < 0 || EnemyRules.IsBoss(e.kind) || e.champion) continue;
                var pull = t.pos - e.transform.position;
                pull.y = 0f;
                if (pull.sqrMagnitude > 0.09f) e.knockback += pull.normalized * TornadoStats.Pull * dt * 6f;
            }

            t.tick -= dt;
            if (t.tick > 0f) return;
            t.tick = TornadoStats.Tick;
            enemies.Within(t.pos, t.radius, hits);
            foreach (var e in hits)
                if (e.index >= 0) enemies.Damage(e, t.damage, Vector3.zero, SkillId.Kasirga);
            var fx = Effects.Instance;
            if (fx && Random.value < 0.6f) { fx.Burst(t.pos + Vector3.up * 0.3f, new Color(0.4f, 0.36f, 0.33f), 3); fx.Smoke(t.pos + Vector3.up * 0.3f, new Color(0.3f, 0.27f, 0.25f, 0.6f), 1, 1.4f, 0.6f); }
        }

        void Draw(Twister t, float dt)
        {
            t.spin += dt * 9f;
            float fade = Mathf.Clamp01(t.life / 0.4f) * Mathf.Clamp01((TornadoStats.Duration - t.life) / 0.25f);
            for (int i = 0; i < Points; i++)
            {
                float k = i / (float)(Points - 1);
                float r = t.radius * (0.25f + 0.9f * k) * fade;
                float a = t.spin + k * 14f;
                // Gövde hafifçe yalpalar
                float sway = Mathf.Sin(t.spin * 0.6f + k * 3f) * 0.35f * k;
                t.line.SetPosition(i, Zemin.Yere(t.pos) + new Vector3(Mathf.Cos(a) * r + sway, k * Height + 0.05f, Mathf.Sin(a) * r));
            }
            t.line.widthMultiplier = 0.32f * Mathf.Max(0.2f, fade);
        }

        LineRenderer Line()
        {
            var go = new GameObject("KulKasirgasi");
            go.transform.SetParent(root);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = EfektKiti.Iz(Ember * 0.5f, 1f, 0.9f, 4f, 2f, 0f);
            line.textureMode = LineTextureMode.Stretch;
            line.useWorldSpace = true;
            line.positionCount = Points;
            line.numCapVertices = 2;
            line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 1.2f));
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Ember, 0f), new GradientColorKey(Ash * 0.45f, 0.45f), new GradientColorKey(Ash * 0.25f, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 1f) });
            line.colorGradient = g;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }
    }
}
