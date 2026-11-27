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

        readonly List<(Kind kind, Matrix4x4[] matrices, int count)> batches = new List<(Kind, Matrix4x4[], int)>();
        readonly List<RenderParams[]> renderParams = new List<RenderParams[]>();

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

                int left = k.count;
                while (left > 0)
                {
                    int n = Mathf.Min(BatchSize, left);
                    var m = new Matrix4x4[n];
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 p;
                        do p = new Vector2((float)(rng.NextDouble() * 2 - 1) * radius, (float)(rng.NextDouble() * 2 - 1) * radius);
                        while (p.sqrMagnitude < clearRadius * clearRadius);
                        float s = Mathf.Lerp(k.minScale, k.maxScale, (float)rng.NextDouble());
                        m[i] = Matrix4x4.TRS(new Vector3(p.x, Zemin.Yukseklik(p.x, p.y) - 0.03f, p.y), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one * s);
                    }
                    batches.Add((k, m, n));
                    renderParams.Add(rps);
                    left -= n;
                }
            }
        }

        void Update()
        {
            for (int b = 0; b < batches.Count; b++)
            {
                var (kind, matrices, count) = batches[b];
                var rps = renderParams[b];
                for (int sub = 0; sub < kind.mesh.subMeshCount && sub < rps.Length; sub++)
                    Graphics.RenderMeshInstanced(rps[sub], kind.mesh, sub, matrices, count);
            }
        }
    }
}
