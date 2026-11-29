using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace KulSunagi
{
    /// <summary>Ucuz görsel efektler: kemik parçaları, parlayan kıvılcımlar, genişleyen halkalar, ışık çakmaları.</summary>
    public sealed class Effects : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public static Effects Instance { get; private set; }

        sealed class RingFx
        {
            public Transform t;
            public MeshRenderer r;
            public float time, life, from, to;
            public Color color;
            public bool unscaled;
        }

        sealed class Flash
        {
            public Light light;
            public float time, life, intensity;
        }

        ParticleSystem chunks, sparks;
        ParticleSystem glows, embers, smoke;
        sealed class ScorchFx { public Transform t; public MeshRenderer r; public float time, life; public Color baseColor, glow; public float seed; public bool ring; }
        readonly List<ScorchFx> scorches = new List<ScorchFx>();
        readonly Stack<ScorchFx> scorchPool = new Stack<ScorchFx>();
        Material scorchMat;
        Mesh quadMesh;
        const int MaxScorch = 48;
        sealed class WarnFx { public Transform t; public MeshRenderer r; public float time, life; public Color color; public float seed; }
        readonly List<WarnFx> warns = new List<WarnFx>();
        readonly Stack<WarnFx> warnPool = new Stack<WarnFx>();
        Material warnMat;
        static readonly int ProgressId = Shader.PropertyToID("_Progress");
        static readonly int GlowColorId = Shader.PropertyToID("_GlowColor"), SeedId = Shader.PropertyToID("_Seed"), RingId = Shader.PropertyToID("_Ring");
        Mesh ringMesh;
        Material additive;
        MaterialPropertyBlock mpb;
        readonly List<RingFx> rings = new List<RingFx>();
        readonly Stack<RingFx> ringPool = new Stack<RingFx>();
        readonly List<Flash> flashes = new List<Flash>();
        readonly Stack<Flash> flashPool = new Stack<Flash>();
        Transform root;

        void Awake()
        {
            Instance = this;
            root = new GameObject("Efektler").transform;
            var config = RunManager.Instance.Config;
            additive = config.trailMaterial;
            mpb = new MaterialPropertyBlock();
            ringMesh = BuildRing(72, 0.84f);

            chunks = MakeSystem("KemikParcalari", config.effectMaterial, 1.6f, new ParticleSystem.MinMaxCurve(0.4f, 0.9f),
                new ParticleSystem.MinMaxCurve(2.5f, 7f), new ParticleSystem.MinMaxCurve(0.1f, 0.26f), false);
            sparks = MakeSystem("Kivilcimlar", additive, 0.4f, new ParticleSystem.MinMaxCurve(0.15f, 0.4f),
                new ParticleSystem.MinMaxCurve(4f, 11f), new ParticleSystem.MinMaxCurve(0.06f, 0.16f), true);
            BuildSoft();
        }

        // ---- Yumuşak parçacıklar ve zemin izleri (Aşama 4) ----

        void BuildSoft()
        {
            var ps = Resources.Load<Shader>("EfektParcacik");
            var zs = Resources.Load<Shader>("EfektZemin");
            if (ps == null || zs == null) return;
            var add = new Material(ps) { name = "EfektParilti" };
            add.SetFloat("_Src", (float)BlendMode.One); add.SetFloat("_Dst", (float)BlendMode.One);
            add.SetFloat("_Intensity", 2f); add.SetFloat("_Falloff", 2.2f);
            var smk = new Material(ps) { name = "EfektDuman" };
            smk.SetFloat("_Src", (float)BlendMode.SrcAlpha); smk.SetFloat("_Dst", (float)BlendMode.OneMinusSrcAlpha);
            smk.SetFloat("_Intensity", 1f); smk.SetFloat("_Noise", 0.8f); smk.SetFloat("_Falloff", 1.3f);
            // Parıltı: anlık büyüyüp sönen ışık topu
            glows = MakeSoft("Parilti", add, 0f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0.8f)),
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.6f, 0.3f), new GradientAlphaKey(0f, 1f) }, 600);
            // Kor: yavaşça yükselen küçük ışıklar
            embers = MakeSoft("Korlar", add, -0.15f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.2f),
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) }, 2000);
            var noise = embers.noise; noise.enabled = true; noise.strength = 0.8f; noise.frequency = 0.6f; noise.quality = ParticleSystemNoiseQuality.Low;
            // Duman: yükselip genişleyen, sönen bulut
            smoke = MakeSoft("Duman", smk, -0.05f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(1f, 1.6f)),
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.7f, 0.12f), new GradientAlphaKey(0f, 1f) }, 1500);
            var rot = smoke.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            var vel = smoke.limitVelocityOverLifetime; vel.enabled = true; vel.dampen = 0.08f; vel.limit = 0.5f;

            scorchMat = new Material(zs) { name = "EfektZemin" };
            var us = Resources.Load<Shader>("EfektUyari");
            if (us != null) warnMat = new Material(us) { name = "EfektUyari" };
            quadMesh = new Mesh { name = "ZeminIzi" };
            quadMesh.vertices = new[] { new Vector3(-1, 0, -1), new Vector3(1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1) };
            quadMesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            quadMesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            quadMesh.RecalculateNormals();
            quadMesh.RecalculateBounds();
        }

        ParticleSystem MakeSoft(string name, Material mat, float gravity, AnimationCurve size, GradientAlphaKey[] alpha, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false; main.playOnAwake = false;
            main.gravityModifier = gravity;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission; emission.enabled = false;
            var shape = ps.shape; shape.enabled = false;
            var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, size);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, alpha);
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        /// <summary>Anlık parıltı topu (vuruş, patlama çekirdeği).</summary>
        public void Glow(Vector3 pos, Color color, float size, float life)
        {
            if (glows == null) return;
            glows.Emit(new ParticleSystem.EmitParams { position = Zemin.EfektNoktasi(pos), startColor = color, startSize = size, startLifetime = life, velocity = Vector3.zero }, 1);
        }

        /// <summary>Yükselen korlar.</summary>
        public void Embers(Vector3 pos, Color color, int count, float spread = 0.6f)
        {
            if (embers == null) return;
            pos = Zemin.EfektNoktasi(pos);
            for (int i = 0; i < count; i++)
            {
                var o = Random.insideUnitSphere * spread; o.y = Mathf.Abs(o.y) * 0.5f;
                embers.Emit(new ParticleSystem.EmitParams
                {
                    position = pos + o, startColor = color, startSize = Random.Range(0.08f, 0.2f), startLifetime = Random.Range(0.8f, 1.8f),
                    velocity = new Vector3(o.x * 1.5f, Random.Range(0.8f, 2.2f), o.z * 1.5f)
                }, 1);
            }
        }

        /// <summary>Yükselip dağılan duman bulutları.</summary>
        public void Smoke(Vector3 pos, Color color, int count, float size, float spread = 0.5f)
        {
            if (smoke == null) return;
            pos = Zemin.EfektNoktasi(pos);
            for (int i = 0; i < count; i++)
            {
                var o = Random.insideUnitSphere * spread; o.y = Mathf.Abs(o.y) * 0.3f;
                smoke.Emit(new ParticleSystem.EmitParams
                {
                    position = pos + o, startColor = color, startSize = size * Random.Range(0.7f, 1.2f), startLifetime = Random.Range(1.2f, 2.2f),
                    velocity = new Vector3(o.x * 2f, Random.Range(0.4f, 1.1f), o.z * 2f), rotation = Random.Range(0f, 360f)
                }, 1);
            }
        }

        /// <summary>Zemine yaslanan iz: yanık (koyu + kor), buz (açık halka), kül. Kor ilk çeyrekte söner, iz ömür boyunca solar.</summary>
        public void Scorch(Vector3 pos, float radius, Color baseColor, Color glow, float life, bool ring = false)
        {
            if (scorchMat == null) return;
            ScorchFx s;
            if (scorchPool.Count > 0) s = scorchPool.Pop();
            else if (scorches.Count >= MaxScorch) { s = scorches[0]; scorches.RemoveAt(0); }
            else
            {
                var go = new GameObject("ZeminIzi", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root);
                go.GetComponent<MeshFilter>().sharedMesh = quadMesh;
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = scorchMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                s = new ScorchFx { t = go.transform, r = mr };
            }
            float g = Zemin.Yukseklik(pos.x, pos.z);
            var n = Zemin.Normal(pos.x, pos.z, Mathf.Clamp(radius * 0.6f, 0.5f, 6f));
            float lift = 0.04f + radius * Mathf.Sqrt(Mathf.Max(0f, 1f - n.y * n.y)) * 0.25f;
            s.t.SetPositionAndRotation(new Vector3(pos.x, g + lift, pos.z), Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            s.t.localScale = Vector3.one * radius;
            s.time = 0f; s.life = life; s.baseColor = baseColor; s.glow = glow; s.seed = Random.Range(0f, 50f); s.ring = ring;
            s.t.gameObject.SetActive(true);
            scorches.Add(s);
        }

        /// <summary>Saldırı uyarısı: zemine yaslanan daire, süre boyunca merkezden kenara dolar, sonunda kaybolur.</summary>
        public void Warn(Vector3 pos, float radius, Color color, float windup)
        {
            if (warnMat == null || quadMesh == null) { Ring(pos, radius, color, windup, 0.4f); return; }
            var w = warnPool.Count > 0 ? warnPool.Pop() : null;
            if (w == null)
            {
                var go = new GameObject("Uyari", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root);
                go.GetComponent<MeshFilter>().sharedMesh = quadMesh;
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = warnMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                w = new WarnFx { t = go.transform, r = mr };
            }
            float g = Zemin.Yukseklik(pos.x, pos.z);
            var n = Zemin.Normal(pos.x, pos.z, Mathf.Clamp(radius * 0.6f, 0.5f, 8f));
            float lift = 0.06f + radius * Mathf.Sqrt(Mathf.Max(0f, 1f - n.y * n.y)) * 0.25f;
            w.t.SetPositionAndRotation(new Vector3(pos.x, g + lift, pos.z), Quaternion.FromToRotation(Vector3.up, n));
            w.t.localScale = Vector3.one * radius;
            w.time = 0f; w.life = Mathf.Max(0.05f, windup); w.color = color; w.seed = Random.Range(0f, 50f);
            w.t.gameObject.SetActive(true);
            warns.Add(w);
        }

        void TickWarns(float dt)
        {
            for (int i = warns.Count - 1; i >= 0; i--)
            {
                var w = warns[i];
                w.time += dt;
                float k = Mathf.Clamp01(w.time / w.life);
                var c = w.color;
                c.a = Mathf.Clamp01(w.time / 0.08f);   // kısa belirme
                mpb.Clear();
                mpb.SetColor(BaseColorId, c);
                mpb.SetFloat(ProgressId, k);
                mpb.SetFloat(SeedId, w.seed);
                w.r.SetPropertyBlock(mpb);
                if (k >= 1f)
                {
                    w.t.gameObject.SetActive(false);
                    warns.RemoveAt(i);
                    warnPool.Push(w);
                }
            }
            mpb.Clear();
        }

        void TickScorches(float dt)
        {
            for (int i = scorches.Count - 1; i >= 0; i--)
            {
                var s = scorches[i];
                s.time += dt;
                float k = Mathf.Clamp01(s.time / s.life);
                var b = s.baseColor; b.a *= 1f - k * k;
                float hk = Mathf.Clamp01(s.time / (s.life * 0.25f));
                mpb.Clear();
                mpb.SetColor(BaseColorId, b);
                mpb.SetColor(GlowColorId, s.glow * (1f - hk) * (1f - hk));
                mpb.SetFloat(SeedId, s.seed);
                mpb.SetFloat(RingId, s.ring ? 1f : 0f);
                s.r.SetPropertyBlock(mpb);
                if (k >= 1f)
                {
                    s.t.gameObject.SetActive(false);
                    scorches.RemoveAt(i);
                    scorchPool.Push(s);
                }
            }
            mpb.Clear();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        ParticleSystem MakeSystem(string name, Material mat, float gravity, ParticleSystem.MinMaxCurve life, ParticleSystem.MinMaxCurve speed, ParticleSystem.MinMaxCurve size, bool stretch)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = life;
            main.startSpeed = speed;
            main.startSize = size;
            main.gravityModifier = gravity;
            main.maxParticles = 6000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.3f;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var rot = ps.rotationOverLifetime;
            rot.enabled = !stretch;
            rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            if (stretch)
            {
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.04f;
                r.lengthScale = 1.5f;
            }
            ps.Play();
            return ps;
        }

        static Mesh BuildRing(int segments, float inner)
        {
            var verts = new Vector3[segments * 2];
            var tris = new int[segments * 6];
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                verts[i * 2] = dir * inner;
                verts[i * 2 + 1] = dir;
                int n = (i + 1) % segments;
                int t = i * 6;
                tris[t] = i * 2; tris[t + 1] = n * 2; tris[t + 2] = i * 2 + 1;
                tris[t + 3] = i * 2 + 1; tris[t + 4] = n * 2; tris[t + 5] = n * 2 + 1;
            }
            var m = new Mesh { name = "Halka", vertices = verts, triangles = tris };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        public void Burst(Vector3 pos, Color color, int count)
        {
            pos = Zemin.EfektNoktasi(pos);
            chunks.Emit(new ParticleSystem.EmitParams { position = pos, startColor = color, applyShapeToPosition = true }, count);
        }

        public void Sparks(Vector3 pos, Color color, int count)
        {
            pos = Zemin.EfektNoktasi(pos);
            sparks.Emit(new ParticleSystem.EmitParams { position = pos, startColor = color, applyShapeToPosition = true }, count);
        }

        /// <summary>Çember çevresine kıvılcım dizer (dalga kenarı hissi).</summary>
        public void SparkCircle(Vector3 center, float radius, Color color, int count)
        {
            center = Zemin.EfektNoktasi(center);
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2f / count;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                sparks.Emit(new ParticleSystem.EmitParams { position = center + dir * radius, velocity = dir * 6f + Vector3.up * 2f, startColor = color }, 1);
            }
        }

        /// <summary>Yerde genişleyip sönen halka.</summary>
        public void Ring(Vector3 pos, float radius, Color color, float life, float startRadius = 0.4f, bool unscaled = false)
        {
            var ring = ringPool.Count > 0 ? ringPool.Pop() : CreateRing();
            // Yer halkası: araziye oturur, halka çapındaki ortalama eğime yaslanır
            float g = Zemin.Yukseklik(pos.x, pos.z);
            float ofs = Mathf.Clamp(pos.y >= g - 0.01f ? pos.y - g : pos.y, 0.05f, 1.5f);
            var n = Zemin.Normal(pos.x, pos.z, Mathf.Clamp(radius * 0.6f, 0.5f, 8f));
            float lift = ofs + radius * Mathf.Sqrt(Mathf.Max(0f, 1f - n.y * n.y)) * 0.25f;
            ring.t.SetPositionAndRotation(new Vector3(pos.x, g + lift, pos.z), Quaternion.FromToRotation(Vector3.up, n));
            ring.time = 0f;
            ring.life = life;
            ring.from = startRadius;
            ring.to = radius;
            ring.color = color;
            ring.unscaled = unscaled;
            ring.t.localScale = Vector3.one * startRadius;
            ring.t.gameObject.SetActive(true);
            rings.Add(ring);
        }

        public void LightFlash(Vector3 pos, Color color, float intensity, float range, float life)
        {
            var f = flashPool.Count > 0 ? flashPool.Pop() : CreateFlash();
            f.light.transform.position = Zemin.EfektNoktasi(pos);
            f.light.color = color;
            f.light.range = range;
            f.light.intensity = intensity;
            f.intensity = intensity;
            f.time = 0f;
            f.life = life;
            f.light.enabled = GorselAyarlar.SmallLights;
            flashes.Add(f);
        }

        RingFx CreateRing()
        {
            var go = new GameObject("Halka", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root);
            go.GetComponent<MeshFilter>().sharedMesh = ringMesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = additive;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return new RingFx { t = go.transform, r = r };
        }

        Flash CreateFlash()
        {
            var go = new GameObject("IsikCakmasi");
            go.transform.SetParent(root);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.shadows = LightShadows.None;
            return new Flash { light = l };
        }

        void Update()
        {
            float dt = Time.deltaTime, udt = Time.unscaledDeltaTime;
            TickScorches(dt);
            TickWarns(dt);
            for (int i = rings.Count - 1; i >= 0; i--)
            {
                var r = rings[i];
                r.time += r.unscaled ? udt : dt;
                float k = Mathf.Clamp01(r.time / r.life);
                float ease = 1f - (1f - k) * (1f - k);
                r.t.localScale = Vector3.one * Mathf.Lerp(r.from, r.to, ease);
                var c = r.color;
                c.a = 1f - k;
                mpb.SetColor(BaseColorId, c);
                r.r.SetPropertyBlock(mpb);
                if (k >= 1f)
                {
                    r.t.gameObject.SetActive(false);
                    rings.RemoveAt(i);
                    ringPool.Push(r);
                }
            }
            for (int i = flashes.Count - 1; i >= 0; i--)
            {
                var f = flashes[i];
                f.time += dt;
                float k = Mathf.Clamp01(f.time / f.life);
                f.light.intensity = f.intensity * (1f - k);
                if (k >= 1f)
                {
                    f.light.enabled = false;
                    flashes.RemoveAt(i);
                    flashPool.Push(f);
                }
            }
        }
    }
}
