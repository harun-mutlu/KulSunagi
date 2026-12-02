using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Hançer Yağmuru: en yakın düşmanlara ayrı ayrı kilitlenen, peşlerinden kıvrılan hançerler. Menzilde düşman yoksa atmaz.</summary>
    public sealed class DaggerSkill : MonoBehaviour
    {
        static readonly Color Spark = new Color(0.8f, 1f, 0.75f);
        const float HitRadius = 0.5f;

        sealed class Dagger
        {
            public Transform t;
            public Vector3 velocity;
            public float life, damage, h;
            public int pierce;
            public Enemy target;
            public TrailRenderer trail;
            public readonly HashSet<Enemy> hits = new HashSet<Enemy>();
        }

        readonly List<Dagger> live = new List<Dagger>();
        readonly Stack<Dagger> pool = new Stack<Dagger>();
        readonly List<Enemy> targets = new List<Enemy>(16);
        readonly List<Enemy> nearby = new List<Enemy>(32);
        float cooldown = 0.3f;
        int yenileme;
        Transform root;

        void Awake() => root = new GameObject("Hancerler").transform;

        void Update()
        {
            float dt = Time.deltaTime;
            var run = RunManager.Instance;
            var enemies = EnemyManager.Instance;
            if (dt <= 0f || run == null || enemies == null || run.IsOver) return;
            int level = run.LevelOf(SkillId.Hancer);

            if (level > 0)
            {
                cooldown -= dt;
                if (ZamanBukucu.Yeni(ref yenileme)) cooldown = Mathf.Min(cooldown, 0f);
                if (cooldown <= 0f)
                {
                    var pt = run.Player.transform;
                    var origin = run.Player.CastOrigin;
                    int count = DaggerStats.Count(level) + run.Stats.ExtraProjectiles + run.Stats.EvoCount(SkillId.Hancer);
                    // Her hançer ayrı bir düşmana kilitlenir; menzilde düşman yoksa atmaz, bekler (boşa atış yok)
                    enemies.FindNearest(origin, count, DaggerStats.Range, targets);
                    if (targets.Count > 0)
                    {
                        cooldown = DaggerStats.Cooldown(level, run.Stats.CooldownMul);
                        for (int i = 0; i < count; i++)
                        {
                            var target = targets[i % targets.Count];
                            var dir = target.transform.position - origin;
                            dir.y = 0f;
                            if (dir.sqrMagnitude < 0.001f) dir = pt.forward;
                            // Aynı hedefe giden fazla hançerler biraz açılarak çıkar, sonra hedefe kıvrılır
                            int repeat = i / targets.Count;
                            float spread = repeat == 0 ? 0f : (repeat % 2 == 1 ? 1f : -1f) * (10f + 8f * ((repeat - 1) / 2));
                            Fire(run, origin, Quaternion.Euler(0f, spread, 0f) * dir.normalized, level, target);
                        }
                        run.Player.PlayCast();
                    }
                    else cooldown = 0f;
                }
            }

            float hitR = HitRadius * run.Stats.AreaMul;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var d = live[i];
                Steer(d, dt, enemies);
                var dp = d.t.position + d.velocity * dt;
                d.h = Mathf.Lerp(d.h, 1.2f, 1f - Mathf.Exp(-8f * dt));
                dp.y = Tirmanma.MermiYuksekligi(d.t.position.y, Zemin.Yukseklik(dp.x, dp.z), d.h, DaggerStats.Speed * dt, out bool carpti);
                d.t.position = dp;
                d.life -= dt;
                bool dead = d.life <= 0f || carpti;
                if (!dead)
                {
                    var p = d.t.position;
                    nearby.Clear();
                    enemies.Grid.Query(p, hitR + 1.6f, nearby);
                    foreach (var e in nearby)
                    {
                        if (e.index < 0 || d.hits.Contains(e)) continue;
                        var ep = e.transform.position;
                        float dx = ep.x - p.x, dz = ep.z - p.z, r = hitR + e.radius;
                        if (dx * dx + dz * dz > r * r || !Tirmanma.Vurur(p.y, ep.y)) continue;
                        d.hits.Add(e);
                        enemies.Damage(e, d.damage, d.velocity.normalized * 2.5f, SkillId.Hancer);
                        if (Effects.Instance) { Effects.Instance.Sparks(p, Spark, 4); Effects.Instance.Glow(p, Spark, 0.8f, 0.1f); }
                        if (--d.pierce <= 0) { dead = true; break; }
                    }
                }
                if (dead)
                {
                    d.t.gameObject.SetActive(false);
                    live.RemoveAt(i);
                    pool.Push(d);
                }
            }
        }

        /// <summary>Hedefe doğru kıvrılır; hedef öldüyse ya da vurulduysa yakındaki vurulmamış düşmana geçer.</summary>
        void Steer(Dagger d, float dt, EnemyManager enemies)
        {
            var p = d.t.position;
            if (d.target == null || d.target.index < 0 || d.hits.Contains(d.target))
            {
                d.target = null;
                nearby.Clear();
                enemies.Grid.Query(p, DaggerStats.RetargetRange, nearby);
                float best = float.MaxValue;
                foreach (var e in nearby)
                {
                    if (e.index < 0 || d.hits.Contains(e)) continue;
                    var to = e.transform.position - p;
                    float dy = to.y;
                    to.y = 0f;
                    if (!Tirmanma.Hedeflenir(p.y - d.h, p.y + dy, to.magnitude)) continue;
                    // Önündekileri tercih et: arkada kalanlar için geri dönmek zaman kaybı
                    float score = to.sqrMagnitude * (Vector3.Dot(to, d.velocity) < 0f ? 4f : 1f);
                    if (score < best) { best = score; d.target = e; }
                }
                if (d.target == null) return;
            }
            var want = d.target.transform.position - p;
            want.y = 0f;
            if (want.sqrMagnitude < 0.0001f) return;
            d.velocity = Vector3.RotateTowards(d.velocity, want.normalized * DaggerStats.Speed, DaggerStats.TurnRate * dt, 0f);
            d.t.rotation = Quaternion.LookRotation(d.velocity, Vector3.up) * Quaternion.Euler(90f, 0f, 0f);
        }

        void Fire(RunManager run, Vector3 origin, Vector3 dir, int level, Enemy target)
        {
            GameAudio.Play("dagger", 0.35f, 0.12f, 0.06f, 1.1f);
            var d = pool.Count > 0 ? pool.Pop() : Create(run.Config);
            d.t.SetPositionAndRotation(origin, Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(90f, 0f, 0f));
            d.t.localScale = Vector3.one * 1.6f * Mathf.Sqrt(run.Stats.AreaMul);
            if (d.trail) d.trail.Clear();
            d.velocity = dir * DaggerStats.Speed;
            d.life = DaggerStats.Lifetime;
            d.h = origin.y - Zemin.Yukseklik(origin.x, origin.z);
            d.damage = DaggerStats.Damage(level) * RunManager.Instance.Stats.SkillDamageMul(SkillId.Hancer);
            d.pierce = DaggerStats.Pierce(level) + RunManager.Instance.Stats.EvoPierce(SkillId.Hancer);
            d.hits.Clear();
            d.target = target;
            d.t.gameObject.SetActive(true);
            live.Add(d);
        }

        Dagger Create(RunConfig config)
        {
            var go = new GameObject("Hancer", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root);
            go.GetComponent<MeshFilter>().sharedMesh = config.daggerMesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterials = config.daggerMaterials;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = EfektKiti.Iz(new Color(0.9f, 1f, 0.9f), 2f, 0.6f, 5f, 5f);
            trail.textureMode = LineTextureMode.Stretch;
            trail.time = 0.18f;
            trail.minVertexDistance = 0.08f;
            trail.widthCurve = AnimationCurve.EaseInOut(0f, 0.35f, 1f, 0f);
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(0.9f, 1f, 0.9f), 0f), new GradientColorKey(new Color(0.4f, 0.9f, 0.5f), 1f) },
                      new[] { new GradientAlphaKey(0.7f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = g;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return new Dagger { t = go.transform, trail = trail };
        }
    }
}
