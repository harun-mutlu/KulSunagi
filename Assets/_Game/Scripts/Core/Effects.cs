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
            f.light.enabled = true;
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
