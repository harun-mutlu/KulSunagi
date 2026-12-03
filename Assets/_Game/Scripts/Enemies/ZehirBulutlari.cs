using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Mantar Devi'nin zehir bulutları: yerde süreli daireler. Saf liste mantığı (çizim ve hasarı EnemyManager yapar).
    /// En fazla <see cref="EnemyRules.MushroomCloud.MaxClouds"/> bulut; dolunca en eskisi silinir.
    /// </summary>
    public sealed class ZehirBulutlari
    {
        public struct Bulut
        {
            public Vector3 pos;
            public float radius, life, maxLife, damage;
        }

        readonly List<Bulut> list = new List<Bulut>();

        public int Count => list.Count;
        public Bulut this[int i] => list[i];

        public void Add(Vector3 pos, float radius, float life, float damage)
        {
            if (list.Count >= EnemyRules.MushroomCloud.MaxClouds) list.RemoveAt(0);
            list.Add(new Bulut { pos = pos, radius = radius, life = life, maxLife = life, damage = damage });
        }

        public void Tick(float dt)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var b = list[i];
                b.life -= dt;
                if (b.life <= 0f) list.RemoveAt(i);
                else list[i] = b;
            }
        }

        /// <summary>Nokta bir bulutun içinde mi; içindeyse en yüksek bulut hasarı.</summary>
        public bool Inside(Vector3 p, out float damage)
        {
            damage = 0f;
            bool hit = false;
            foreach (var b in list)
            {
                float dx = p.x - b.pos.x, dz = p.z - b.pos.z;
                if (dx * dx + dz * dz > b.radius * b.radius) continue;
                hit = true;
                if (b.damage > damage) damage = b.damage;
            }
            return hit;
        }

        public void Clear() => list.Clear();
    }
}
