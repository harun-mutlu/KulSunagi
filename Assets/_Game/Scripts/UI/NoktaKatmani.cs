using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>Haritadaki tüm noktaları tek bir mesh olarak çizer.</summary>
    public sealed class NoktaKatmani : MaskableGraphic
    {
        public enum Sekil : byte { Daire, Kare, Elmas }
        public struct Nokta { public Vector2 p; public float boy; public Color32 renk; public Sekil sekil; }

        public Sprite sprite;
        readonly List<Nokta> noktalar = new List<Nokta>();
        readonly List<Nokta> onceki = new List<Nokta>();

        public override Texture mainTexture => sprite != null ? sprite.texture : s_WhiteTexture;

        public void Basla() { onceki.Clear(); onceki.AddRange(noktalar); noktalar.Clear(); }
        public void Ekle(Vector2 p, float boy, Color c, Sekil sekil = Sekil.Daire) => noktalar.Add(new Nokta { p = p, boy = boy, renk = c, sekil = sekil });

        /// <summary>Liste değiştiyse mesh'i yeniler.</summary>
        public void Bitir()
        {
            bool ayni = onceki.Count == noktalar.Count;
            for (int i = 0; ayni && i < noktalar.Count; i++)
            {
                var a = onceki[i]; var b = noktalar[i];
                ayni = a.p == b.p && a.boy == b.boy && a.sekil == b.sekil && a.renk.r == b.renk.r && a.renk.g == b.renk.g && a.renk.b == b.renk.b && a.renk.a == b.renk.a;
            }
            if (!ayni) SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var uv = sprite != null ? UnityEngine.Sprites.DataUtility.GetOuterUV(sprite) : new Vector4(0, 0, 1, 1);
            var v = UIVertex.simpleVert;
            for (int i = 0; i < noktalar.Count; i++)
            {
                var n = noktalar[i];
                float h = n.boy * 0.5f;
                int b = vh.currentVertCount;
                v.color = n.renk;
                if (n.sekil == Sekil.Daire)
                {
                    v.position = new Vector3(n.p.x - h, n.p.y - h); v.uv0 = new Vector4(uv.x, uv.y); vh.AddVert(v);
                    v.position = new Vector3(n.p.x - h, n.p.y + h); v.uv0 = new Vector4(uv.x, uv.w); vh.AddVert(v);
                    v.position = new Vector3(n.p.x + h, n.p.y + h); v.uv0 = new Vector4(uv.z, uv.w); vh.AddVert(v);
                    v.position = new Vector3(n.p.x + h, n.p.y - h); v.uv0 = new Vector4(uv.z, uv.y); vh.AddVert(v);
                }
                else
                {
                    // Dolu şekil: dokunun ortasındaki dolu piksel; kare düz, elmas 45° döner
                    v.uv0 = new Vector4((uv.x + uv.z) * 0.5f, (uv.y + uv.w) * 0.5f);
                    float k = n.sekil == Sekil.Elmas ? h * 1.25f : h * 0.85f;
                    if (n.sekil == Sekil.Elmas)
                    {
                        v.position = new Vector3(n.p.x, n.p.y - k); vh.AddVert(v);
                        v.position = new Vector3(n.p.x - k, n.p.y); vh.AddVert(v);
                        v.position = new Vector3(n.p.x, n.p.y + k); vh.AddVert(v);
                        v.position = new Vector3(n.p.x + k, n.p.y); vh.AddVert(v);
                    }
                    else
                    {
                        v.position = new Vector3(n.p.x - k, n.p.y - k); vh.AddVert(v);
                        v.position = new Vector3(n.p.x - k, n.p.y + k); vh.AddVert(v);
                        v.position = new Vector3(n.p.x + k, n.p.y + k); vh.AddVert(v);
                        v.position = new Vector3(n.p.x + k, n.p.y - k); vh.AddVert(v);
                    }
                }
                vh.AddTriangle(b, b + 1, b + 2);
                vh.AddTriangle(b + 2, b + 3, b);
            }
        }
    }
}
