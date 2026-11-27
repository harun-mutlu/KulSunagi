using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Çarpıştırıcılı dünya nesnesini <see cref="Engeller"/>'e kaydeder. Daire çarpıştırıcı sınırından çıkar;
    /// uzun kenar kısa kenarın 2 katından fazlaysa uzun eksen boyunca 3 daire.
    /// </summary>
    public sealed class EngelKaydi : MonoBehaviour
    {
        void OnEnable()
        {
            var cols = GetComponentsInChildren<Collider>();
            if (cols.Length == 0) return;
            var b = cols[0].bounds;
            for (int i = 1; i < cols.Length; i++) b.Encapsulate(cols[i].bounds);
            var c = new Vector2(b.center.x, b.center.z);
            float sx = b.extents.x, sz = b.extents.z;
            float uzun = Mathf.Max(sx, sz), kisa = Mathf.Min(sx, sz);
            if (uzun > 2f * kisa)
            {
                var ax = sx >= sz ? Vector2.right : Vector2.up;
                float step = uzun * 2f / 3f;
                for (int k = -1; k <= 1; k++) Engeller.Ekle(c + ax * (k * step), Mathf.Max(kisa, step * 0.5f), this);
            }
            else Engeller.Ekle(c, (sx + sz) * 0.5f, this);
        }

        void OnDisable() => Engeller.Cikar(this);
    }
}
