using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Alev İzi: oyuncunun arkasında kesintisiz yanan bir kor şeridi. Hasar, şerit boyunca bırakılan
    /// görünmez lekelerle hesaplanır (üstündeki düşmanlar yarım saniyede bir yanar); görüntü, lekelerin
    /// merkezlerinden geçen tek parça şerittir. Yanıp sönme yok: kuyruk yavaşça kısalarak söner.
    /// </summary>
    public sealed class FlameTrailSkill : MonoBehaviour
    {
        static readonly Color Fire = new Color(1f, 0.28f, 0.02f);
        static readonly Color Core = new Color(1f, 0.62f, 0.15f);
        /// <summary>Şeridin son lekesi, ömrünün bu son kesrinde bir sonrakine doğru kısalarak söner.</summary>
        const float TailShrink = 0.3f;

        sealed class Patch
        {
            public Vector3 pos;
            public float radius, life, maxLife, damage;
        }

        sealed class Strip
        {
            public LineRenderer glow, core;
        }

        readonly List<Patch> live = new List<Patch>();
        readonly Stack<Patch> pool = new Stack<Patch>();
        readonly List<Strip> strips = new List<Strip>();
        readonly List<Enemy> hits = new List<Enemy>(64);
        readonly HashSet<Enemy> burned = new HashSet<Enemy>();
        readonly List<Vector3> points = new List<Vector3>(64);
        Vector3 lastDrop;
        float sinceDrop = 99f, tick, lastRadius = 1.4f;
        Transform root;

        void Awake() => root = new GameObject("AlevIzi").transform;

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
                if (p.life <= 0f) { live.RemoveAt(i); pool.Push(p); }
            }

            int level = run.LevelOf(SkillId.Alev);
            bool active = level > 0 && !run.IsOver;
            var pos = run.Player.transform.position;
            pos.y = 0f;

            if (active && dt > 0f)
            {
                var s = run.Stats;
                float radius = FlameStats.Radius(level, s.AreaMul) * s.EvoArea(SkillId.Alev);
                lastRadius = radius;
                sinceDrop += dt;
                if (FlameStats.ShouldDrop((pos - lastDrop).magnitude, sinceDrop, radius))
                {
                    lastDrop = pos;
                    sinceDrop = 0f;
                    if (live.Count >= FlameStats.MaxPatches) { pool.Push(live[0]); live.RemoveAt(0); }
                    Drop(pos, radius, FlameStats.Duration(level) * s.DurationMul, FlameStats.Damage(level) * s.SkillDamageMul(SkillId.Alev));
                }
            }

            Draw(active ? pos : (Vector3?)null);

            if (!active || dt <= 0f) return;
            tick -= dt;
            if (tick > 0f) return;
            tick = FlameStats.TickInterval;
            burned.Clear();
            var fx = Effects.Instance;
            for (int i = 0; i < live.Count; i++)
            {
                var p = live[i];
                enemies.Within(p.pos, p.radius, hits);
                foreach (var e in hits)
                    if (burned.Add(e)) enemies.Damage(e, p.damage, Vector3.zero, SkillId.Alev);
                // Kıvılcımlar seyrek: her tikte lekelerin üçte birinden
                if (fx && (i % 3) == (Time.frameCount % 3))
                {
                    var o = Random.insideUnitCircle * p.radius * 0.6f;
                    fx.Sparks(p.pos + new Vector3(o.x, 0.15f, o.y), Core, 2);
                }
            }
        }

        void Drop(Vector3 pos, float radius, float duration, float damage)
        {
            var p = pool.Count > 0 ? pool.Pop() : new Patch();
            p.pos = pos;
            p.radius = radius;
            p.life = p.maxLife = duration;
            p.damage = damage;
            live.Add(p);
        }

        /// <summary>Lekeleri eskiden yeniye bağlayıp şerit(ler) çizer; arada büyük boşluk varsa (ışınlanma) şeridi böler.</summary>
        void Draw(Vector3? head)
        {
            int used = 0;
            points.Clear();
            float gap = Mathf.Max(4f, lastRadius * 3f);
            for (int i = 0; i < live.Count; i++)
            {
                var p = live[i];
                var at = p.pos;
                // En eski lekenin noktası, ömrü biterken bir sonrakine doğru kayar: kuyruk düzgünce kısalır
                if (points.Count == 0 && i + 1 < live.Count)
                {
                    float k = p.life / (p.maxLife * TailShrink);
                    if (k < 1f) at = Vector3.Lerp(live[i + 1].pos, p.pos, Mathf.Clamp01(k));
                }
                if (points.Count > 0 && (at - points[points.Count - 1]).sqrMagnitude > gap * gap)
                {
                    Emit(used++);
                    points.Clear();
                }
                points.Add(at);
            }
            if (head.HasValue && points.Count > 0 && (head.Value - points[points.Count - 1]).sqrMagnitude <= gap * gap)
                points.Add(head.Value);
            if (points.Count >= 2) Emit(used++);
            for (int i = used; i < strips.Count; i++) strips[i].glow.enabled = strips[i].core.enabled = false;
        }

        void Emit(int index)
        {
            if (points.Count < 2) return;
            while (strips.Count <= index) strips.Add(new Strip { glow = Line("AlevIziKor"), core = Line("AlevIziOz") });
            var st = strips[index];
            Fill(st.glow, 0.05f, lastRadius * 2f, Fire, 0.55f);
            Fill(st.core, 0.07f, lastRadius * 0.9f, Core, 0.5f);
        }

        void Fill(LineRenderer line, float y, float width, Color color, float strength)
        {
            line.positionCount = points.Count;
            for (int i = 0; i < points.Count; i++) line.SetPosition(i, points[i] + Vector3.up * y);
            line.widthMultiplier = width;
            // Sabit renk: kuyrukta (eski uç) koyulaşıp sönüyor, gövde ve baş eşit yanıyor
            var g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(color * 0.05f, 0f),
                    new GradientColorKey(color * (strength * 0.7f), 0.25f),
                    new GradientColorKey(color * strength, 0.6f),
                    new GradientColorKey(color * strength, 1f),
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            line.colorGradient = g;
            line.enabled = true;
        }

        LineRenderer Line(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = RunManager.Instance.Config.trailMaterial;
            line.useWorldSpace = true;
            line.loop = false;
            line.alignment = LineAlignment.TransformZ;
            line.numCapVertices = 6;
            line.numCornerVertices = 4;
            // Kuyruk ucu incelir, gövde tam kalınlıkta
            line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(0.3f, 1f), new Keyframe(1f, 1f));
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }
    }
}
