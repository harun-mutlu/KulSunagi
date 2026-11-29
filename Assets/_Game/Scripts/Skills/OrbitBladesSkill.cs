using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Dönen Bıçaklar: oyuncunun çevresinde dönen hançerler, değdikleri düşmanı keser.</summary>
    public sealed class OrbitBladesSkill : MonoBehaviour
    {
        [SerializeField] Vector3 bladeRotationOffset = Vector3.zero;
        [SerializeField] float bladeScale = 1.7f;

        readonly List<Transform> blades = new List<Transform>();
        readonly Dictionary<long, float> lastHit = new Dictionary<long, float>();
        readonly List<Enemy> nearby = new List<Enemy>(32);
        float angle;
        Transform root;

        void Awake() => root = new GameObject("DonenBicaklar").transform;

        void Update()
        {
            float dt = Time.deltaTime;
            var run = RunManager.Instance;
            var enemies = EnemyManager.Instance;
            if (run == null || enemies == null) return;

            int level = run.LevelOf(SkillId.Bicak);
            int want = level > 0 ? BladeStats.Count(level) + run.Stats.EvoCount(SkillId.Bicak) : 0;
            while (blades.Count < want) blades.Add(CreateBlade(run.Config));
            while (blades.Count > want) { Destroy(blades[blades.Count - 1].gameObject); blades.RemoveAt(blades.Count - 1); }
            if (want == 0 || dt <= 0f || run.IsOver) return;

            angle += BladeStats.AngularSpeed(level) * dt;
            float radius = BladeStats.Radius(level, run.Stats.AreaMul);
            float damage = BladeStats.Damage(level) * RunManager.Instance.Stats.SkillDamageMul(SkillId.Bicak);
            var center = run.Player.transform.position + Vector3.up * 1.1f;
            float now = run.Elapsed;

            for (int i = 0; i < blades.Count; i++)
            {
                float a = angle + i * Mathf.PI * 2f / blades.Count;
                var outward = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var tangent = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                var pos = center + outward * radius;
                blades[i].SetPositionAndRotation(pos, Quaternion.LookRotation(tangent, outward) * Quaternion.Euler(bladeRotationOffset));
                blades[i].localScale = Vector3.one * bladeScale * run.Stats.AreaMul;

                nearby.Clear();
                enemies.Grid.Query(pos, 1.0f + 1.6f, nearby);
                foreach (var e in nearby)
                {
                    if (e.index < 0) continue;
                    var ep = e.transform.position;
                    float dx = ep.x - pos.x, dz = ep.z - pos.z, r = 0.8f + e.radius;
                    if (dx * dx + dz * dz > r * r || !Tirmanma.Vurur(pos.y, ep.y)) continue;
                    long key = ((long)e.GetInstanceID() << 4) | (long)i;
                    if (lastHit.TryGetValue(key, out var t) && now - t < BladeStats.HitInterval) continue;
                    lastHit[key] = now;
                    enemies.Damage(e, damage, outward * 4f, SkillId.Bicak);
                    if (Effects.Instance) { Effects.Instance.Sparks(pos, new Color(0.75f, 0.9f, 1f), 5); Effects.Instance.Glow(pos, new Color(0.4f, 0.7f, 1f), 1f, 0.12f); }
                }
            }
            if (lastHit.Count > 6000) lastHit.Clear();
        }

        Transform CreateBlade(RunConfig config)
        {
            var go = new GameObject("Hancer", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root);
            go.GetComponent<MeshFilter>().sharedMesh = config.bladeMesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterials = config.bladeMaterials;
            var glow = go.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(0.45f, 0.8f, 1f);
            glow.range = 3.5f;
            glow.intensity = 1.6f;
            glow.shadows = LightShadows.None;
            go.AddComponent<KucukIsik>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            var trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = EfektKiti.Iz(new Color(0.85f, 0.97f, 1f), 2.2f, 0.7f, 4f, 5f);
            trail.textureMode = LineTextureMode.Stretch;
            trail.time = 0.28f;
            trail.minVertexDistance = 0.06f;
            trail.widthCurve = new AnimationCurve(new Keyframe(0f, 0.75f), new Keyframe(0.35f, 0.55f), new Keyframe(1f, 0f));
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(0.35f, 0.75f, 1f), 0f), new GradientColorKey(new Color(0.15f, 0.25f, 0.9f), 1f) },
                      new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = g;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }
    }
}
