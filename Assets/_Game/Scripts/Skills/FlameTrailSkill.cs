using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Alev İzi: oyuncu yürüdükçe yere yanan kor lekeleri bırakır; lekelerin üstündeki düşmanlar yarım saniyede bir yanar.</summary>
    public sealed class FlameTrailSkill : MonoBehaviour
    {
        static readonly Color Fire = new Color(1f, 0.3f, 0.02f);
        static readonly Color Core = new Color(1f, 0.55f, 0.1f);
        const int Segments = 24;

        sealed class Patch
        {
            public LineRenderer disc, rim;
            public Vector3 pos;
            public float radius, life, maxLife, damage, phase;
        }

        readonly List<Patch> live = new List<Patch>();
        readonly Stack<Patch> pool = new Stack<Patch>();
        readonly List<Enemy> hits = new List<Enemy>(64);
        readonly HashSet<Enemy> burned = new HashSet<Enemy>();
        Vector3 lastDrop;
        float sinceDrop = 99f, tick;
        Transform root;

        void Awake() => root = new GameObject("AlevIzleri").transform;

        void Update()
        {
            float dt = Time.deltaTime;
            var run = RunManager.Instance;
            var enemies = EnemyManager.Instance;
            if (run == null || enemies == null) return;

            for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i];
                p.life -= dt;
                if (p.life <= 0f)
                {
                    p.disc.enabled = p.rim.enabled = false;
                    live.RemoveAt(i);
                    pool.Push(p);
                    continue;
                }
                float k = p.life / p.maxLife;
                float fade = Mathf.Clamp01(k * 3f) * Mathf.Clamp01((p.maxLife - p.life) * 6f);
                float flick = 0.75f + 0.25f * Mathf.Sin(Time.time * 11f + p.phase);
                var c = Fire * (0.6f * fade * flick);
                c.a = 1f;
                p.disc.startColor = p.disc.endColor = c;
                var r = Core * (0.9f * fade * flick);
                r.a = 1f;
                p.rim.startColor = p.rim.endColor = r;
            }

            if (dt <= 0f || run.IsOver) return;
            int level = run.LevelOf(SkillId.Alev);
            if (level == 0) return;
            var s = run.Stats;

            var pos = run.Player.transform.position;
            pos.y = 0f;
            float radius = FlameStats.Radius(level, s.AreaMul) * s.EvoArea(SkillId.Alev);
            sinceDrop += dt;
            if (FlameStats.ShouldDrop((pos - lastDrop).magnitude, sinceDrop, radius))
            {
                lastDrop = pos;
                sinceDrop = 0f;
                if (live.Count >= FlameStats.MaxPatches) Recycle(live[0], 0);
                Drop(pos, radius, FlameStats.Duration(level) * s.DurationMul, FlameStats.Damage(level) * s.SkillDamageMul(SkillId.Alev));
            }

            tick -= dt;
            if (tick > 0f) return;
            tick = FlameStats.TickInterval;
            burned.Clear();
            var fx = Effects.Instance;
            foreach (var p in live)
            {
                enemies.Within(p.pos, p.radius, hits);
                foreach (var e in hits)
                    if (burned.Add(e)) enemies.Damage(e, p.damage, Vector3.zero, SkillId.Alev);
                if (fx)
                {
                    var o = Random.insideUnitCircle * p.radius * 0.8f;
                    fx.Sparks(p.pos + new Vector3(o.x, 0.15f, o.y), Core, 3);
                }
            }
        }

        void Recycle(Patch p, int index)
        {
            p.disc.enabled = p.rim.enabled = false;
            live.RemoveAt(index);
            pool.Push(p);
        }

        void Drop(Vector3 pos, float radius, float duration, float damage)
        {
            var p = pool.Count > 0 ? pool.Pop() : Create();
            p.pos = pos;
            p.radius = radius;
            p.life = p.maxLife = duration;
            p.damage = damage;
            p.phase = Random.value * 10f;
            // Dolu disk: çizgi kalınlığı yarıçap kadar, merkez çizgisi yarıçapın yarısında
            Circle(p.disc, pos, radius * 0.5f, 0.06f);
            p.disc.widthMultiplier = radius;
            Circle(p.rim, pos, radius, 0.08f);
            p.rim.widthMultiplier = 0.14f;
            p.disc.enabled = p.rim.enabled = true;
            live.Add(p);
        }

        static void Circle(LineRenderer line, Vector3 center, float r, float y)
        {
            for (int i = 0; i < Segments; i++)
            {
                float a = i / (float)Segments * Mathf.PI * 2f;
                line.SetPosition(i, center + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r));
            }
        }

        Patch Create() => new Patch { disc = Line("Kor"), rim = Line("KorKenar") };

        LineRenderer Line(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = RunManager.Instance.Config.trailMaterial;
            line.positionCount = Segments;
            line.loop = true;
            line.useWorldSpace = true;
            line.alignment = LineAlignment.TransformZ;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }
    }
}
