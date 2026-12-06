using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Kıvılcım Oku: bekleme süresi dolunca en yakın düşmanlara ateş okları atar ve okları yönetir.</summary>
    public sealed class SparkBoltSkill : MonoBehaviour
    {
        const float HitRadius = 0.35f;

        sealed class Bolt
        {
            public Transform t;
            public Vector3 velocity;
            public float life, damage, h;
            public int pierce;
            public bool evo;
            public TrailRenderer trail;
            public Light light;
            public MeshRenderer renderer;
            public readonly HashSet<Enemy> hits = new HashSet<Enemy>();
        }

        readonly List<Bolt> live = new List<Bolt>();
        readonly Stack<Bolt> pool = new Stack<Bolt>();
        readonly List<Enemy> targets = new List<Enemy>(8);
        readonly List<Enemy> nearby = new List<Enemy>(32);
        float cooldown;
        int yenileme;
        MaterialPropertyBlock blok;
        static readonly int EmisyonId = Shader.PropertyToID("_EmissionColor");
        Transform root;

        void Awake() => root = new GameObject("KivilcimOklari").transform;

        void Update()
        {
            float dt = Time.deltaTime;
            var run = RunManager.Instance;
            var enemies = EnemyManager.Instance;
            if (dt <= 0f || run == null || enemies == null || run.IsOver) return;

            int level = run.LevelOf(SkillId.Kivilcim);
            if (level > 0) cooldown -= dt;
            if (ZamanBukucu.Yeni(ref yenileme)) cooldown = Mathf.Min(cooldown, 0f);
            if (level > 0 && cooldown <= 0f)
            {
                var origin = run.Player.CastOrigin;
                enemies.FindNearest(origin, SparkBoltStats.Count(level) + run.Stats.ExtraProjectiles + run.Stats.EvoCount(SkillId.Kivilcim), SparkBoltStats.Range, targets);
                if (targets.Count > 0)
                {
                    cooldown = SparkBoltStats.Cooldown(level, run.Stats.CooldownMul);
                    foreach (var target in targets) Fire(run, origin, target.transform.position + Vector3.up * 0.8f, level);
                    run.Player.PlayCast();
                }
            }

            float hitR = HitRadius * run.Stats.AreaMul + EnemyManager.Radius;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var b = live[i];
                var bp = b.t.position + b.velocity * dt;
                b.h = Mathf.Lerp(b.h, 1.5f, 1f - Mathf.Exp(-8f * dt));
                // Yükseklik tutar: yokuşu çıkar, uçurumdan süzülür, duvara çarpınca söner
                bp.y = Tirmanma.MermiYuksekligi(b.t.position.y, Zemin.Yukseklik(bp.x, bp.z), b.h, SparkBoltStats.Speed * dt, out bool carpti);
                b.t.position = bp;
                b.life -= dt;
                bool dead = b.life <= 0f || carpti;
                if (!dead)
                {
                    var p = b.t.position;
                    nearby.Clear();
                    enemies.Grid.Query(p, hitR, nearby);
                    foreach (var e in nearby)
                    {
                        if (e.index < 0 || b.hits.Contains(e)) continue;
                        var ep = e.transform.position;
                        float dx = ep.x - p.x, dz = ep.z - p.z;
                        if (dx * dx + dz * dz > hitR * hitR || !Tirmanma.Vurur(p.y, ep.y)) continue;
                        b.hits.Add(e);
                        enemies.Damage(e, b.damage, b.velocity * 0.15f, SkillId.Kivilcim);
                        if (Effects.Instance) { Effects.Instance.Sparks(p, new Color(1f, 0.6f, 0.2f), 6); if (!b.evo) Effects.Instance.Glow(p, new Color(1f, 0.55f, 0.15f), 1.5f, 0.14f); }
                        if (--b.pierce <= 0) { dead = true; break; }
                    }
                }
                if (dead)
                {
                    b.t.gameObject.SetActive(false);
                    live.RemoveAt(i);
                    pool.Push(b);
                }
            }
        }

        void Fire(RunManager run, Vector3 origin, Vector3 target, int level)
        {
            GameAudio.Play("zap", 0.35f, 0.12f, 0.06f);
            var b = pool.Count > 0 ? pool.Pop() : CreateBolt(run.Config);
            var dir = target - origin;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) dir = run.Player.transform.forward;
            dir.Normalize();
            b.t.SetPositionAndRotation(origin, Quaternion.LookRotation(dir, Vector3.up));
            bool evo = b.evo = run.Stats.IsEvolved(SkillId.Kivilcim);
            b.t.localScale = Vector3.one * SparkBoltStats.Olcek(evo) * run.Stats.AreaMul;
            if (b.trail) { b.trail.Clear(); b.trail.widthMultiplier = evo ? 0.75f : 1f; }
            if (b.light) b.light.intensity = SparkBoltStats.IsikGucu(evo);
            Sonukle(b.renderer, SparkBoltStats.Parlaklik(evo));
            b.velocity = dir * SparkBoltStats.Speed;
            b.life = SparkBoltStats.Lifetime;
            b.h = origin.y - Zemin.Yukseklik(origin.x, origin.z);
            b.damage = SparkBoltStats.Damage(level) * RunManager.Instance.Stats.SkillDamageMul(SkillId.Kivilcim);
            b.pierce = SparkBoltStats.Pierce(level) + RunManager.Instance.Stats.EvoPierce(SkillId.Kivilcim);
            b.hits.Clear();
            b.t.gameObject.SetActive(true);
            live.Add(b);
        }

        /// <summary>Okun ışıma rengini malzemeyi değiştirmeden kısar.</summary>
        void Sonukle(MeshRenderer r, float carpan)
        {
            if (r == null) return;
            blok ??= new MaterialPropertyBlock();
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null || !mats[i].HasProperty(EmisyonId)) continue;
                r.GetPropertyBlock(blok, i);
                blok.SetColor(EmisyonId, mats[i].GetColor(EmisyonId) * carpan);
                r.SetPropertyBlock(blok, i);
            }
        }

        Bolt CreateBolt(RunConfig config)
        {
            var go = new GameObject("KivilcimOku", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root);
            go.GetComponent<MeshFilter>().sharedMesh = config.projectileMesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterials = config.projectileMaterials;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = EfektKiti.Iz(new Color(1f, 0.9f, 0.6f), 2.5f, 0.7f, 5f, 5f);
            trail.textureMode = LineTextureMode.Stretch;
            trail.time = 0.28f;
            trail.minVertexDistance = 0.08f;
            trail.widthCurve = AnimationCurve.EaseInOut(0f, 0.55f, 1f, 0f);
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.85f, 0.4f), 0f), new GradientColorKey(new Color(1f, 0.3f, 0.05f), 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = g;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.55f, 0.2f);
            light.range = 4f;
            light.intensity = 2f;
            light.shadows = LightShadows.None;
            go.AddComponent<KucukIsik>();
            return new Bolt { t = go.transform, trail = trail, light = light, renderer = r };
        }
    }
}
