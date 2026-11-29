using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace KulSunagi
{
    /// <summary>Çimen ve çiçek gibi binlerce küçük nesneyi GPU instancing ile tek seferde çizer (GameObject yok).</summary>
    public sealed class InstancedScatter : MonoBehaviour
    {
        [Serializable]
        public struct Kind
        {
            public Mesh mesh;
            public Material[] materials;
            public int count;
            public float minScale, maxScale;
        }

        const int BatchSize = 1023;

        [SerializeField] Kind[] kinds = Array.Empty<Kind>();
        [SerializeField] float radius = 86f;
        [SerializeField] float clearRadius = 4f;
        [SerializeField] int seed = 11;

        const float Karo = 16f;

        readonly List<(Kind kind, Matrix4x4[] matrices, int count, Bounds bounds)> batches = new List<(Kind, Matrix4x4[], int, Bounds)>();
        readonly List<RenderParams[]> renderParams = new List<RenderParams[]>();
        readonly Plane[] planes = new Plane[6];

        public void Configure(Kind[] newKinds, float newRadius) { kinds = newKinds; radius = newRadius; }

        /// <summary>Çizimde kullanılan malzemeleri değiştirir (bölge renkleri için kopya malzemeler).</summary>
        public void ReplaceMaterials(Func<Material, Material> map)
        {
            var done = new HashSet<RenderParams[]>();
            foreach (var rps in renderParams)
            {
                if (!done.Add(rps)) continue;
                for (int i = 0; i < rps.Length; i++) rps[i].material = map(rps[i].material) ?? rps[i].material;
            }
        }

        void OnEnable()
        {
            batches.Clear();
            renderParams.Clear();
            var rng = new System.Random(seed);
            foreach (var k in kinds)
            {
                if (k.mesh == null || k.materials == null || k.materials.Length == 0) continue;
                var rps = new RenderParams[k.materials.Length];
                for (int i = 0; i < rps.Length; i++)
                    rps[i] = new RenderParams(k.materials[i]) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, worldBounds = new Bounds(Vector3.zero, Vector3.one * radius * 2.2f) };

                // Örnekleri 16 m'lik karolara ayır: ekranda görünmeyen karolar hiç gönderilmez
                var karolar = new Dictionary<Vector2Int, List<Matrix4x4>>();
                for (int i = 0; i < k.count; i++)
                {
                    Vector2 p;
                    int deneme = 0;
                    // Uçurum yüzüne ve tepe yollarına ot konmaz
                    do p = new Vector2((float)(rng.NextDouble() * 2 - 1) * radius, (float)(rng.NextDouble() * 2 - 1) * radius);
                    while ((p.sqrMagnitude < clearRadius * clearRadius || Zemin.Egim(p.x, p.y) > 32f) && ++deneme < 12);
                    float s = Mathf.Lerp(k.minScale, k.maxScale, (float)rng.NextDouble());
                    var m = Matrix4x4.TRS(new Vector3(p.x, Zemin.Yukseklik(p.x, p.y) - 0.03f, p.y), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one * s);
                    var key = new Vector2Int(Mathf.FloorToInt(p.x / Karo), Mathf.FloorToInt(p.y / Karo));
                    if (!karolar.TryGetValue(key, out var list)) karolar[key] = list = new List<Matrix4x4>();
                    list.Add(m);
                }
                var mb = k.mesh.bounds;
                float pay = mb.extents.magnitude * k.maxScale + Mathf.Abs(mb.center.magnitude) * k.maxScale + 0.5f;
                foreach (var list in karolar.Values)
                {
                    for (int bas = 0; bas < list.Count; bas += BatchSize)
                    {
                        int n = Mathf.Min(BatchSize, list.Count - bas);
                        var m = new Matrix4x4[n];
                        var bounds = new Bounds(list[bas].GetColumn(3), Vector3.zero);
                        for (int i = 0; i < n; i++)
                        {
                            m[i] = list[bas + i];
                            bounds.Encapsulate((Vector3)m[i].GetColumn(3));
                        }
                        bounds.Expand(pay * 2f);
                        batches.Add((k, m, n, bounds));
                        renderParams.Add(rps);
                    }
                }
            }
        }

        void Update()
        {
            var cam = Camera.main;
            if (cam != null) GeometryUtility.CalculateFrustumPlanes(cam, planes);
            for (int b = 0; b < batches.Count; b++)
            {
                var (kind, matrices, count, bounds) = batches[b];
                if (cam != null && !GeometryUtility.TestPlanesAABB(planes, bounds)) continue;
                var rps = renderParams[b];
                for (int sub = 0; sub < kind.mesh.subMeshCount && sub < rps.Length; sub++)
                {
                    var rp = rps[sub];
                    rp.worldBounds = bounds;
                    Graphics.RenderMeshInstanced(rp, kind.mesh, sub, matrices, count);
                }
            }
        }
    }
}
