using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Magma Devi'nin yer vuruşundan kalan lav birikintileri: en fazla <see cref="MagmaDeviKurallari.MaxPools"/>, en eskisi önce söner.</summary>
    public sealed class LavBirikintileri
    {
        public struct Birikinti { public Vector3 pos; public float age; }

        readonly List<Birikinti> list = new List<Birikinti>();
        float tick;

        public IReadOnlyList<Birikinti> Active => list;
        public int Count => list.Count;

        public void Add(Vector3 pos)
        {
            pos.y = 0f;
            if (list.Count >= MagmaDeviKurallari.MaxPools) list.RemoveAt(0);
            list.Add(new Birikinti { pos = pos });
            DangerZones.Mark(pos, MagmaDeviKurallari.PoolRadius, MagmaDeviKurallari.PoolLife);
        }

        public bool Inside(Vector3 p)
        {
            p.y = 0f;
            float r2 = MagmaDeviKurallari.PoolRadius * MagmaDeviKurallari.PoolRadius;
            foreach (var b in list) if ((b.pos - p).sqrMagnitude < r2) return true;
            return false;
        }

        /// <summary>Birikintileri yaşlandırır, süresi dolanı siler.</summary>
        public void Tick(float dt)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var b = list[i];
                b.age += dt;
                if (b.age >= MagmaDeviKurallari.PoolLife) list.RemoveAt(i);
                else list[i] = b;
            }
        }

        /// <summary>Yaşlandırır; oyuncu bir birikintinin içindeyse her <see cref="MagmaDeviKurallari.PoolTick"/> sn'de bir true döner (yanma tiki).</summary>
        public bool Tick(float dt, Vector3 player)
        {
            Tick(dt);
            if (!Inside(player)) { tick = 0f; return false; }
            tick += dt;
            if (tick + 1e-4f < MagmaDeviKurallari.PoolTick) return false;
            tick -= MagmaDeviKurallari.PoolTick;
            return true;
        }

        public void Clear() { list.Clear(); tick = 0f; }
    }
}
