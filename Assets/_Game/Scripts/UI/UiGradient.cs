using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>
    /// UI öğesine (yazı ya da görsel) iki renkli geçiş verir. Dikeyde üst→alt, yatayda sol→sağ.
    /// Yazıda geçiş tek tek harflere değil tüm satıra yayılır.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public sealed class UiGradient : BaseMeshEffect
    {
        public Color from = Color.white, to = Color.white;
        public bool horizontal;

        static readonly List<UIVertex> verts = new List<UIVertex>();

        public void Set(Color a, Color b, bool horiz = false)
        {
            from = a; to = b; horizontal = horiz;
            if (graphic) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            verts.Clear();
            vh.GetUIVertexStream(verts);
            float min = float.MaxValue, max = float.MinValue;
            foreach (var v in verts)
            {
                float p = horizontal ? v.position.x : v.position.y;
                if (p < min) min = p;
                if (p > max) max = p;
            }
            float span = Mathf.Max(max - min, 0.0001f);
            for (int i = 0; i < verts.Count; i++)
            {
                var v = verts[i];
                float k = ((horizontal ? v.position.x : v.position.y) - min) / span;
                // Dikeyde k=1 üst: üst "from", alt "to"
                var c = horizontal ? Color.Lerp(from, to, k) : Color.Lerp(to, from, k);
                v.color = (Color)v.color * c;
                verts[i] = v;
            }
            vh.Clear();
            vh.AddUIVertexTriangleStream(verts);
        }
    }
}
