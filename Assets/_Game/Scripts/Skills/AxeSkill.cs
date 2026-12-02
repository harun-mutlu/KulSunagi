using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Savrulan Balta: en yakın düşmanlara doğru dönerek fırlar, menzilin sonunda oyuncuya geri döner; iki yönde de keser.</summary>
    public sealed class AxeSkill : MonoBehaviour
    {
        static readonly Color Spark = new Color(1f, 0.75f, 0.45f);

        sealed class Axe
        {
            public Transform t;
            public Vector3 dir;
            public float travelled, range, damage, spin;
            public bool returning;
            public TrailRenderer trail;
            public readonly HashSet<Enemy> hits = new HashSet<Enemy>();
        }

        readonly List<Axe> live = new List<Axe>();
        readonly Stack<Axe> pool = new Stack<Axe>();
        readonly List<Enemy> targets = new List<Enemy>(8);
        readonly List<Enemy> nearby = new List<Enemy>(32);
        float cooldown = 0.4f;
        int yenileme;
        Transform root;

        void Awake() => root = new GameObject("Baltalar").transform;

        void Update()
        {
            float dt = Time.deltaTime;
            var run = RunManager.Instance;
            var enemies = EnemyManager.Instance;
            if (dt <= 0f || run == null || enemies == null || run.IsOver) return;
            int level = run.LevelOf(SkillId.Balta);
            var player = run.Player.transform.position + Vector3.up * 1.2f;

            if (level > 0)
            {
                cooldown -= dt;
                if (ZamanBukucu.Yeni(ref yenileme)) cooldown = Mathf.Min(cooldown, 0f);
                if (cooldown <= 0f)
                {
                    int count = AxeStats.Count(level) + run.Stats.ExtraProjectiles + run.Stats.EvoCount(SkillId.Balta);
                    enemies.FindNearest(player, count, AxeStats.Range(level) + 3f, targets);
                    // Menzilde düşman yoksa atmaz; fazla baltalar aynı hedefe hafif açıyla gider
                    if (targets.Count == 0) cooldown = 0f;
                    else cooldown = AxeStats.Cooldown(level, run.Stats.CooldownMul);
                    for (int i = 0; i < count && targets.Count > 0; i++)
                    {
                        var dir = targets[i % targets.Count].transform.position - player;
                        dir.y = 0f;
                        if (dir.sqrMagnitude < 0.001f) dir = run.Player.transform.forward;
                        int repeat = i / targets.Count;
                        float spread = repeat == 0 ? 0f : (repeat % 2 == 1 ? 1f : -1f) * 14f * ((repeat + 1) / 2);
                        Throw(run, player, Quaternion.Euler(0f, spread, 0f) * dir.normalized, level);
                    }
                    if (targets.Count > 0) run.Player.PlayCast();
                }
            }

            float hitR = AxeStats.HitRadius(run.Stats.AreaMul);
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var a = live[i];
                var p = a.t.position;
                float oncekiY = p.y;
                float step = AxeStats.Speed * dt;
                if (!a.returning)
                {
                    // Menzile yaklaştıkça yavaşlar, sonra döner
                    float k = Mathf.Clamp01(1f - a.travelled / a.range);
                    p += a.dir * step * Mathf.Lerp(0.35f, 1f, k);
                    a.travelled += step * Mathf.Lerp(0.35f, 1f, k);
                    if (a.travelled >= a.range * 0.98f) { a.returning = true; a.hits.Clear(); }
                }
                else
                {
                    var to = player - p;
                    to.y = 0f;
                    float d = to.magnitude;
                    if (d < 1.0f) { Recycle(i, a); continue; }
                    p += to / d * step * 1.25f;
                }
                // Yükseklik tutar; gidişte uçurum duvarına çarparsa geri döner, dönüşte duvarın üstüne çıkar
                float zemin = Zemin.Yukseklik(p.x, p.z);
                p.y = Tirmanma.MermiYuksekligi(oncekiY, zemin, 1.2f, step * 1.25f, out bool carpti);
                if (carpti)
                {
                    if (!a.returning) { a.returning = true; a.hits.Clear(); }
                    else p.y = zemin + 1.2f;
                }
                a.spin += 900f * dt;
                a.t.SetPositionAndRotation(p, Quaternion.Euler(0f, a.spin, 0f) * Quaternion.Euler(90f, 0f, 0f));

                nearby.Clear();
                enemies.Grid.Query(p, hitR + 1.6f, nearby);
                foreach (var e in nearby)
                {
                    if (e.index < 0 || a.hits.Contains(e)) continue;
                    var ep = e.transform.position;
                    float dx = ep.x - p.x, dz = ep.z - p.z, r = hitR + e.radius;
                    if (dx * dx + dz * dz > r * r || !Tirmanma.Vurur(p.y, ep.y)) continue;
                    a.hits.Add(e);
                    var knock = a.returning ? (p - player).normalized * -3f : a.dir * 5f;
                    enemies.Damage(e, a.damage, knock, SkillId.Balta);
                    if (Effects.Instance) { Effects.Instance.Sparks(p, Spark, 6); Effects.Instance.Glow(p, Spark, 1.1f, 0.12f); }
                }
            }
        }

        void Throw(RunManager run, Vector3 origin, Vector3 dir, int level)
        {
            GameAudio.Play("axe", 0.45f, 0.1f, 0.07f, 0.85f);
            var a = pool.Count > 0 ? pool.Pop() : Create(run.Config);
            a.dir = dir;
            a.travelled = 0f;
            a.range = AxeStats.Range(level) * Mathf.Sqrt(run.Stats.AreaMul);
            a.damage = AxeStats.Damage(level) * RunManager.Instance.Stats.SkillDamageMul(SkillId.Balta);
            a.returning = false;
            a.spin = Random.Range(0f, 360f);
            a.hits.Clear();
            a.t.position = origin;
            a.t.localScale = Vector3.one * 1.9f * run.Stats.AreaMul;
            if (a.trail) a.trail.Clear();
            a.t.gameObject.SetActive(true);
            live.Add(a);
        }

        void Recycle(int i, Axe a)
        {
            a.t.gameObject.SetActive(false);
            live.RemoveAt(i);
            pool.Push(a);
        }

        Axe Create(RunConfig config)
        {
            var go = new GameObject("Balta", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root);
            go.GetComponent<MeshFilter>().sharedMesh = config.axeMesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterials = config.axeMaterials;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            var trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = EfektKiti.Iz(new Color(1f, 0.92f, 0.8f), 2.2f, 0.7f, 4f, 5f);
            trail.textureMode = LineTextureMode.Stretch;
            trail.time = 0.24f;
            trail.minVertexDistance = 0.08f;
            trail.widthCurve = AnimationCurve.EaseInOut(0f, 0.9f, 1f, 0f);
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.9f, 0.75f), 0f), new GradientColorKey(new Color(1f, 0.45f, 0.2f), 1f) },
                      new[] { new GradientAlphaKey(0.6f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = g;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return new Axe { t = go.transform, trail = trail };
        }
    }
}
