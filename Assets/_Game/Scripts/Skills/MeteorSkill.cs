using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Göktaşı: yakındaki düşman kümelerine gökten kor taşları düşürür; yere değdiği yerde alan hasarı verir.
    /// Düşmeden önce yerde hedef halkası belirir.</summary>
    public sealed class MeteorSkill : MonoBehaviour
    {
        static readonly Color Hot = new Color(1f, 0.6f, 0.2f);
        static readonly Color Ember = new Color(1f, 0.3f, 0.05f);

        sealed class Rock
        {
            public LineRenderer streak;
            public Vector3 from, to;
            public float time, radius, damage;
        }

        readonly List<Rock> live = new List<Rock>();
        readonly Stack<Rock> pool = new Stack<Rock>();
        readonly List<Enemy> cand = new List<Enemy>(64);
        readonly List<Enemy> hits = new List<Enemy>(64);
        float cooldown = 1f;
        int yenileme;
        Transform root;

        void Awake() => root = new GameObject("Goktaslari").transform;

        void Update()
        {
            float dt = Time.deltaTime;
            var run = RunManager.Instance;
            var enemies = EnemyManager.Instance;
            if (run == null || enemies == null) return;

            for (int i = live.Count - 1; i >= 0; i--)
            {
                var r = live[i];
                r.time += dt;
                float k = Mathf.Max(0f, r.time) / MeteorStats.FallTime;
                if (k >= 1f)
                {
                    Impact(run, enemies, r);
                    r.streak.enabled = false;
                    live.RemoveAt(i);
                    pool.Push(r);
                    continue;
                }
                // Hızlanarak düşer
                var head = Vector3.Lerp(r.from, r.to, k * k);
                var tail = Vector3.Lerp(r.from, r.to, Mathf.Max(0f, k * k - 0.18f));
                r.streak.SetPosition(0, tail);
                r.streak.SetPosition(1, head);
            }

            if (dt <= 0f || run.IsOver) return;
            int level = run.LevelOf(SkillId.Meteor);
            if (level == 0) return;
            cooldown -= dt;
            if (ZamanBukucu.Yeni(ref yenileme)) cooldown = Mathf.Min(cooldown, 0f);
            if (cooldown > 0f) return;

            var s = run.Stats;
            var origin = run.Player.transform.position;
            int count = MeteorStats.Count(level) + s.EvoCount(SkillId.Meteor);
            enemies.FindNearest(origin, Mathf.Max(8, count * 4), MeteorStats.Range, cand);
            if (cand.Count == 0) return;
            cooldown = MeteorStats.Cooldown(level, s.CooldownMul);

            float radius = MeteorStats.Radius(level, s.AreaMul);
            float damage = MeteorStats.Damage(level) * s.SkillDamageMul(SkillId.Meteor);
            var fx = Effects.Instance;
            for (int i = 0; i < count; i++)
            {
                // Hedefler adaylar arasından dağıtılır; aynı yere iki taş düşmesin diye kaydırılır
                var t = cand[(i * 3 + Random.Range(0, 2)) % cand.Count].transform.position;
                if (i >= cand.Count) { var o = Random.insideUnitCircle * radius; t += new Vector3(o.x, 0f, o.y); }
                t = Zemin.Yere(t);
                var r = pool.Count > 0 ? pool.Pop() : new Rock { streak = Streak() };
                r.to = t;
                var cam = Camera.main;
                r.from = MeteorStats.FallOrigin(t, cam ? cam.transform.forward : Vector3.forward, Random.Range(-3f, 3f));

                r.time = -i * 0.12f;
                r.radius = radius;
                r.damage = damage;
                r.streak.enabled = true;
                r.streak.SetPosition(0, r.from);
                r.streak.SetPosition(1, r.from);
                live.Add(r);
                if (fx) fx.Ring(t + Vector3.up * 0.1f, radius, Ember * 0.7f, MeteorStats.FallTime + i * 0.12f, radius * 0.15f);
            }
        }

        void Impact(RunManager run, EnemyManager enemies, Rock r)
        {
            enemies.Within(r.to, r.radius, hits);
            foreach (var e in hits)
            {
                var push = e.transform.position - r.to;
                push.y = 0f;
                enemies.Damage(e, r.damage, push.sqrMagnitude > 0.001f ? push.normalized * 3f : Vector3.zero, SkillId.Meteor);
            }
            var fx = Effects.Instance;
            if (fx)
            {
                fx.Ring(r.to + Vector3.up * 0.12f, r.radius * 1.15f, Hot, 0.35f, r.radius * 0.3f);
                fx.Burst(r.to + Vector3.up * 0.3f, new Color(0.35f, 0.25f, 0.2f), 10);
                fx.Sparks(r.to + Vector3.up * 0.3f, Hot, 12);
                fx.LightFlash(r.to + Vector3.up * 1.5f, Ember, 5f, r.radius * 3f, 0.25f);
                fx.Glow(r.to + Vector3.up * 0.8f, new Color(1f, 0.45f, 0.1f), r.radius * 1.5f, 0.22f);
                fx.Scorch(r.to, r.radius * 1.15f, new Color(0.07f, 0.045f, 0.035f, 0.8f), new Color(1f, 0.28f, 0.03f) * 2.2f, 5f);
                fx.Smoke(r.to + Vector3.up * 0.4f, new Color(0.42f, 0.38f, 0.35f, 0.45f), 4, r.radius * 0.6f, r.radius * 0.4f);
                fx.Embers(r.to + Vector3.up * 0.3f, Ember, 10, r.radius * 0.5f);
            }
            FollowCamera.Shake(0.08f);
            GameAudio.Play("boss_slam", 0.28f, 0.1f, 0.08f, 1.6f);
        }

        LineRenderer Streak()
        {
            var go = new GameObject("Goktasi");
            go.transform.SetParent(root);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = EfektKiti.Iz(Hot, 2.5f, 0.7f, 6f, 3f, 0f);
            line.textureMode = LineTextureMode.Stretch;
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.numCapVertices = 6;
            line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.05f), new Keyframe(1f, 1f));
            line.widthMultiplier = 1.1f;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Ember * 0.2f, 0f), new GradientColorKey(Hot, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            line.colorGradient = g;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }
    }
}
