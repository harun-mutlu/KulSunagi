using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Skill efektleri için ortak malzemeler (önbellekli). Shader yoksa (test ortamı) eski iz malzemesine düşer.</summary>
    public static class EfektKiti
    {
        static readonly Dictionary<int, Material> izler = new Dictionary<int, Material>();

        /// <summary>Gürültülü, kenarı yumuşak eklemeli iz. Renk TrailRenderer/LineRenderer gradyanından gelir.</summary>
        public static Material Iz(Color cekirdek, float parlaklik = 2f, float cizgi = 0.6f, float kayma = 3f, float siklik = 6f, float kuyruk = 1f)
        {
            int key = (cekirdek.GetHashCode() * 31 + parlaklik.GetHashCode()) * 31 + (cizgi + kayma * 7f + siklik * 131f + kuyruk * 1777f).GetHashCode();
            if (izler.TryGetValue(key, out var m) && m != null) return m;
            var sh = Resources.Load<Shader>("EfektIz");
            if (sh == null) return RunManager.Instance != null ? RunManager.Instance.Config.trailMaterial : null;
            m = new Material(sh) { name = "EfektIz" };
            m.SetColor("_Core", cekirdek);
            m.SetFloat("_Intensity", parlaklik);
            m.SetFloat("_Streak", cizgi);
            m.SetFloat("_Scroll", kayma);
            m.SetFloat("_Tile", siklik);
            m.SetFloat("_TailFade", kuyruk);
            izler[key] = m;
            return m;
        }
    }
}
