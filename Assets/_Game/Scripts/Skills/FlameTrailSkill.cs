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
        static readonly Color Core = new Color(1f, 0.62f, 0.15f);
        /// <summary>Şeridin son lekesi, ömrünün bu son kesrinde bir sonrakine doğru kısalarak söner.</summary>
        const float TailShrink = 0.3f;

        sealed class Patch
        {
            public Vector3 pos;
            public float radius, life, maxLife, damage;
        }

        /// <summary>Saniyede leke başına alev dili / duman sayısı (taze leke tam, sönen leke azalır).</summary>
        const float FlameRate = 11f, SmokeRate = 2f;

        readonly List<Patch> live = new List<Patch>();
        readonly Stack<Patch> pool = new Stack<Patch>();
        readonly List<LineRenderer> strips = new List<LineRenderer>();
        ParticleSystem flames, smoke;
        Material groundMat;
        float flameAcc, smokeAcc;
        readonly List<Enemy> hits = new List<Enemy>(64);
        readonly HashSet<Enemy> burned = new HashSet<Enemy>();
        readonly List<Vector3> points = new List<Vector3>(64);
        Vector3 lastDrop;
        float sinceDrop = 99f, tick, lastRadius = 1.4f;
        Transform root;

        void Awake()
        {
            root = new GameObject("AlevIzi").transform;
            groundMat = new Material(Resources.Load<Shader>("AlevZemin"));
            var tongue = new Material(Resources.Load<Shader>("AlevDili"));
            var smokeMat = new Material(tongue);
            smokeMat.SetFloat("_Mode", 1f);
            smokeMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            smokeMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            smokeMat.renderQueue = 2990; // dumandan sonra alev çizilir, alev üstte kalır
            flames = Particles("AlevDilleri", tongue, 1600,
                AnimationCurve.EaseInOut(0f, 0.55f, 1f, 0.35f), new Gradient
                {
                    colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    alphaKeys = new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.85f, 0.6f), new GradientAlphaKey(0f, 1f) },
                });
            smoke = Particles("AlevDumani", smokeMat, 500,
                AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.6f), new Gradient
                {
                    colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    alphaKeys = new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.35f, 0.25f), new GradientAlphaKey(0f, 1f) },
                });
        }

        ParticleSystem Particles(string name, Material mat, int max, AnimationCurve size, Gradient fade)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startSpeed = 0f;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.enabled = false;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, size);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = fade;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.pivot = new Vector3(0f, 0.5f, 0f); // parçacığın tabanı konumunda: alev zeminden yükselir
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color,
                ParticleSystemVertexStream.UV, ParticleSystemVertexStream.StableRandomX, ParticleSystemVertexStream.AgePercent,
            });
            ps.Play();
            return ps;
        }

        /// <summary>Lekelerden alev dili ve duman çıkarır; taze lekeler daha sık ve büyük yanar.</summary>
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        void EmitFire(float dt, Vector3 feet)
        {
            if (live.Count == 0 || dt <= 0f) return;
            flameAcc += dt * FlameRate * live.Count;
            smokeAcc += dt * SmokeRate * live.Count;
            int guard = 0;
            while (flameAcc >= 1f && guard++ < 200)
            {
                flameAcc -= 1f;
                var p = live[Random.Range(0, live.Count)];
                float k = p.life / p.maxLife;
                if (Random.value > 0.25f + k) continue; // sönen leke seyrek alev verir
                var o = Random.insideUnitCircle * p.radius * 0.75f;
                var ground = p.pos + new Vector3(o.x, 0f, o.y);
                // Ayakların çevresinde ve önünde alev çıkmaz: iz oyuncunun arkasında başlar
                if (Flat(ground - feet).sqrMagnitude < p.radius * p.radius) continue;
                float size = p.radius * Random.Range(1.1f, 1.9f) * (0.55f + 0.45f * k);
                var at = Zemin.Yere(ground) + Vector3.up * 0.02f;
                flames.Emit(new ParticleSystem.EmitParams
                {
                    position = at,
                    velocity = new Vector3(Random.Range(-0.12f, 0.12f), Random.Range(0.15f, 0.45f), Random.Range(-0.12f, 0.12f)),
                    startSize = size,
                    startLifetime = Random.Range(0.45f, 0.8f),
                    startColor = Color.white,
                }, 1);
            }
            guard = 0;
            while (smokeAcc >= 1f && guard++ < 50)
            {
                smokeAcc -= 1f;
                var p = live[Random.Range(0, live.Count)];
                var o = Random.insideUnitCircle * p.radius * 0.6f;
                if (Flat(p.pos + new Vector3(o.x, 0f, o.y) - feet).sqrMagnitude < p.radius * p.radius) continue;
                float size = p.radius * Random.Range(1.1f, 1.8f);
                smoke.Emit(new ParticleSystem.EmitParams
                {
                    position = Zemin.Yere(p.pos + new Vector3(o.x, 0f, o.y)) + Vector3.up * (0.9f + size * 0.3f),
                    velocity = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.7f, 1.3f), Random.Range(-0.3f, 0.3f)),
                    startSize = size,
                    startLifetime = Random.Range(1.3f, 2.1f),
                    startColor = new Color(0.16f, 0.13f, 0.12f, 1f),

                }, 1);
            }
            flameAcc = Mathf.Min(flameAcc, 2f);
            smokeAcc = Mathf.Min(smokeAcc, 2f);
        }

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

            Draw(active ? Zemin.Yere(pos) : (Vector3?)null);
            EmitFire(dt, pos);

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
                at = Zemin.Yere(at);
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
            for (int i = used; i < strips.Count; i++) strips[i].enabled = false;
        }

        static Gradient tailFade;

        void Emit(int index)
        {
            if (points.Count < 2) return;
            while (strips.Count <= index) strips.Add(Line("AlevIziZemin"));
            var line = strips[index];
            line.positionCount = points.Count;
            for (int i = 0; i < points.Count; i++) line.SetPosition(i, points[i] + Vector3.up * 0.05f);
            line.widthMultiplier = lastRadius * 2f;
            // Alfa = shader için tazelik: kuyrukta söner, delikler açılır
            tailFade ??= new Gradient
            {
                colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                alphaKeys = new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.55f, 0.25f), new GradientAlphaKey(1f, 0.65f), new GradientAlphaKey(1f, 1f) },
            };
            line.colorGradient = tailFade;
            line.enabled = true;
        }

        LineRenderer Line(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = groundMat;
            line.textureMode = LineTextureMode.Stretch;

            line.useWorldSpace = true;
            line.loop = false;
            line.alignment = LineAlignment.TransformZ;
            line.numCapVertices = 0; // yuvarlak uç yok: iz ayaklarda düz başlar, öne taşmaz
            line.numCornerVertices = 4;
            // Kuyruk ucu incelir, gövde tam kalınlıkta
            line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(0.3f, 1f), new Keyframe(0.9f, 1f), new Keyframe(1f, 0.55f));

            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }
    }
}
