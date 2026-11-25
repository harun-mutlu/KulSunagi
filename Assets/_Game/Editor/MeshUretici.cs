using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>Düz gölgeli (flat shaded) basit low-poly mesh'ler üretir.</summary>
    public static class MeshUretici
    {
        /// <summary>Tabanı y=0'da yarıçapı 1, tepesi y=1'de olan koni.</summary>
        public static Mesh Koni(int segments)
        {
            var tris = new List<Vector3>();
            var apex = Vector3.up;
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                var p0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                var p1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                tris.Add(p0); tris.Add(apex); tris.Add(p1);
                tris.Add(p1); tris.Add(Vector3.zero); tris.Add(p0);
            }
            return Build("Koni", tris);
        }

        /// <summary>Köşeleri rastgele oynatılmış ikosahedron: kaya.</summary>
        public static Mesh Kaya(int seed)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            var rng = new System.Random(seed);
            for (int i = 0; i < v.Count; i++)
            {
                float j = 0.8f + (float)rng.NextDouble() * 0.4f;
                v[i] = v[i].normalized * j;
                v[i] = new Vector3(v[i].x, v[i].y * 0.7f, v[i].z);
            }
            int[] f =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
            };
            var tris = new List<Vector3>();
            foreach (int i in f) tris.Add(v[i]);
            return Build("Kaya", tris);
        }

        static Mesh Build(string name, List<Vector3> tris)
        {
            var m = new Mesh { name = name };
            m.SetVertices(tris);
            var idx = new int[tris.Count];
            for (int i = 0; i < idx.Length; i++) idx[i] = i;
            m.SetTriangles(idx, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
