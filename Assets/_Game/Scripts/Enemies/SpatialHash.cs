using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Düşmanları XZ düzleminde hücrelere ayırır; yakındakileri hızlı bulmak için.</summary>
    public sealed class SpatialHash
    {
        readonly float cellSize;
        readonly Dictionary<int, List<Enemy>> cells = new Dictionary<int, List<Enemy>>();
        readonly List<List<Enemy>> used = new List<List<Enemy>>();

        public SpatialHash(float cellSize) => this.cellSize = cellSize;

        int Key(int cx, int cz) => (cx + 4096) * 8192 + (cz + 4096);

        public void Clear()
        {
            foreach (var l in used) l.Clear();
            used.Clear();
        }

        public void Insert(Enemy e)
        {
            var p = e.transform.position;
            e.pos = p;
            int key = Key(Mathf.FloorToInt(p.x / cellSize), Mathf.FloorToInt(p.z / cellSize));
            if (!cells.TryGetValue(key, out var list)) { list = new List<Enemy>(8); cells[key] = list; }
            if (list.Count == 0) used.Add(list);
            list.Add(e);
        }

        /// <summary>Merkezden yarıçap içindeki hücrelerdeki düşmanları ekler (kaba eleme; mesafeyi çağıran kontrol eder).</summary>
        public void Query(Vector3 center, float radius, List<Enemy> results)
        {
            int x0 = Mathf.FloorToInt((center.x - radius) / cellSize), x1 = Mathf.FloorToInt((center.x + radius) / cellSize);
            int z0 = Mathf.FloorToInt((center.z - radius) / cellSize), z1 = Mathf.FloorToInt((center.z + radius) / cellSize);
            for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                    if (cells.TryGetValue(Key(x, z), out var list)) results.AddRange(list);
        }
    }
}
